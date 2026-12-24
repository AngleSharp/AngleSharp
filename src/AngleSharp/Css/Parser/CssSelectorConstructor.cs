namespace AngleSharp.Css.Parser
{
    using AngleSharp.Css;
    using AngleSharp.Common;
    using AngleSharp.Css.Dom;
    using AngleSharp.Dom;
    using AngleSharp.Html.Dom;
    using AngleSharp.Text;
    using System;
    using System.Collections.Generic;
#if NET8_0_OR_GREATER
    using System.Collections.Frozen;
#endif
    using System.Globalization;
    using System.Linq;

    /// <summary>
    /// Class for construction for CSS selectors as specified in
    /// http://www.w3.org/html/wg/drafts/html/master/selectors.html.
    /// </summary>
    sealed class CssSelectorConstructor(CssTokenizer tokenizer, IAttributeSelectorFactory attributeSelector, IPseudoClassSelectorFactory pseudoClassSelector, IPseudoElementSelectorFactory pseudoElementSelector, Boolean invoked = false, Boolean forgiving = false, Byte depth = 0)
    {
        #region Fields

        /// <summary>
        /// The deepest nesting of functions (:is(), :not(), :has(), ...) a selector may have.
        /// Parsing forwards every token down the chain of open functions and matching calls down
        /// the produced one, so untrusted input nesting them a few thousand deep overflows the
        /// stack, which ends the process. A deeper selector is invalid as a whole. The value is
        /// Firefox's: rust-cssparser's REASONABLE_NESTED_BLOCK_LIMIT (Mozilla bug 1973126).
        /// </summary>
        internal const Int32 MaxNestingDepth = 75;

        /// <summary>
        /// The largest magnitude allowed for the A and B integers in an An+B selector
        /// (:nth-child(), :nth-last-child(), :nth-of-type(), :nth-last-of-type(),
        /// :nth-column(), :nth-last-column()). Values outside [-MaxNthValue, MaxNthValue]
        /// are rejected as invalid so matching arithmetic (k - offset) and serialization
        /// (-offset) cannot overflow 32-bit signed integers.
        /// </summary>
        internal const Int32 MaxNthValue = 1_000_000;

        private static readonly Dictionary<String, Func<CssSelectorConstructor, FunctionState>> _pseudoClassFunctionsDict = new(StringComparer.OrdinalIgnoreCase)
        {
            { PseudoClassNames.NthChild, ctx => new ChildFunctionState((step, offset, kind) => new FirstChildSelector(step, offset, kind), ctx, withOptionalSelector: true) },
            { PseudoClassNames.NthLastChild, ctx => new ChildFunctionState((step, offset, kind) => new LastChildSelector(step, offset, kind), ctx, withOptionalSelector: true) },
            { PseudoClassNames.NthOfType, ctx => new ChildFunctionState((step, offset, kind) => new FirstTypeSelector(step, offset, kind), ctx, withOptionalSelector: false) },
            { PseudoClassNames.NthLastOfType, ctx => new ChildFunctionState((step, offset, kind) => new LastTypeSelector(step, offset, kind), ctx, withOptionalSelector: false) },
            { PseudoClassNames.NthColumn, ctx => new ChildFunctionState((step, offset, kind) => new FirstColumnSelector(step, offset, kind), ctx, withOptionalSelector: false) },
            { PseudoClassNames.NthLastColumn, ctx => new ChildFunctionState((step, offset, kind) => new LastColumnSelector(step, offset, kind), ctx, withOptionalSelector: false) },
            { PseudoClassNames.Not, ctx => new NotFunctionState(ctx) },
            { PseudoClassNames.Dir, _ => new DirFunctionState() },
            { PseudoClassNames.State, _ => new StateFunctionState() },
            { PseudoClassNames.Lang, _ => new LangFunctionState() },
            { PseudoClassNames.Contains, _ => new ContainsFunctionState() },
            { PseudoClassNames.Has, ctx => new HasFunctionState(ctx) },
            { PseudoClassNames.Is, ctx => new IsFunctionState(ctx) },
            { PseudoClassNames.Matches, ctx => new MatchesFunctionState(ctx) },
            { PseudoClassNames.Where, ctx => new WhereFunctionState(ctx) },
            { PseudoClassNames.HostContext, ctx => new HostContextFunctionState(ctx) },
            { PseudoClassNames.Host, ctx => new HostFunctionState(ctx) },
        };

        private static readonly Dictionary<String, Func<CssSelectorConstructor, FunctionState>> _pseudoElementFunctionsDict = new(StringComparer.OrdinalIgnoreCase)
        {
            { PseudoElementNames.Picker, _ => new PickerFunctionState() },
            { PseudoElementNames.Part, _ => new PartFunctionState() },
        };

#if NET8_0_OR_GREATER
        private static readonly FrozenDictionary<String, Func<CssSelectorConstructor, FunctionState>> pseudoClassFunctions = _pseudoClassFunctionsDict.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
        private static readonly FrozenDictionary<String, Func<CssSelectorConstructor, FunctionState>> pseudoElementFunctions = _pseudoElementFunctionsDict.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
#else
        private static readonly Dictionary<String, Func<CssSelectorConstructor, FunctionState>> pseudoClassFunctions = _pseudoClassFunctionsDict;
        private static readonly Dictionary<String, Func<CssSelectorConstructor, FunctionState>> pseudoElementFunctions = _pseudoElementFunctionsDict;
#endif

        // Every name either dictionary knows, so the tokenizer can hand out these strings for a
        // function token instead of allocating a name that is only looked up and dropped.
        private static readonly String[] _functionNames = [.. _pseudoClassFunctionsDict.Keys, .. _pseudoElementFunctionsDict.Keys];

        private readonly CssTokenizer _tokenizer = tokenizer;
        // The combinators seen since the last compound. Only what GetCombinator needs is kept
        // rather than a stack of them, which cost two allocations per constructor - and every
        // nested function has its own constructor. Null when none is pending.
        private CssCombinator? _combinator;
        private CssCombinator? _lastCombinator;
        private Boolean _combinatorConflict;
        private readonly IAttributeSelectorFactory _attributeSelector = attributeSelector;
        private readonly IPseudoElementSelectorFactory _pseudoElementSelector = pseudoElementSelector;
        private readonly IPseudoClassSelectorFactory _pseudoClassSelector = pseudoClassSelector;

        private State _state = State.Data;
        // The first simple selector of the compound being read; the rest are in _compound
        private ISelector? _temp;
        // The parts of the selector being read, collected here and copied into an exactly sized
        // array once complete: the simple selectors after _temp, the compounds before it with
        // their combinators, and the complete selectors before a comma. The buffers stay with
        // the constructor, which CssSelectorParser and CreateChild reuse.
        private ISelector[] _compound = [];
        private Int32 _compoundCount;
        private ComplexSelector.CombinatorSelector[] _chain = [];
        private Int32 _chainCount;
        private ISelector[] _list = [];
        private Int32 _listCount;
        // The constructor for the function open at this level, kept for the next one
        private CssSelectorConstructor? _child;
        private String? _attrName;
        private String? _attrValue;
        private AttributeSelectorCaseSensitivity _attrCaseSensitivity = AttributeSelectorCaseSensitivity.Auto;
        private String _attrOp = String.Empty;
        private String? _attrNs;
        private Boolean _valid = true;
        // If the compound being read has its namespace prefix already; it takes only one
        private Boolean _hasNamespace;
        // Set once a function nests past MaxNestingDepth here or below: a forgiving list drops an
        // invalid branch, but not this one, so the whole selector stays invalid
        private Boolean _tooDeep;
        private Boolean _nested;
        private Boolean _ready = true;
        private FunctionState? _function;
        private Boolean _invoked = invoked;
        private Boolean _forgiving = forgiving;
        // A Byte fills padding the other small fields leave, so the limit costs no allocation
        private readonly Byte _depth = depth;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the known function name spelled exactly as given, if any.
        /// </summary>
        internal static String? FindFunctionName(ReadOnlySpan<Char> name)
        {
            var names = _functionNames;

            for (var i = 0; i < names.Length; i++)
            {
                if (names[i].Length == name.Length && name.SequenceEqual(names[i].AsSpan()))
                {
                    return names[i];
                }
            }

            return null;
        }

        public Boolean IsValid => _invoked && _valid && _ready;

        public Boolean IsNested => _nested;

        #endregion

        #region Methods

        /// <summary>
        /// Parses the given selector text, leaving the constructor ready for the next one.
        /// </summary>
        public ISelector? Parse(String selectorText)
        {
            _tokenizer.Reset(selectorText);
            var selector = Parse();
            Release();
            _tokenizer.Reset(String.Empty);
            return selector;
        }

        public ISelector? Parse()
        {
            var token = _tokenizer.Get();

            while (token.Type != CssTokenType.EndOfFile)
            {
                Apply(token);
                token = _tokenizer.Get();
            }

            return GetResult();
        }

        private ISelector? GetResult()
        {
            if (IsValid)
            {
                var current = _temp is not null ? TakeComplex() : null;

                if (_listCount == 0)
                {
                    return current ?? (_forgiving ? new ListSelector([]) : AllSelector.Instance);
                }
                else if (current is null && _listCount == 1)
                {
                    var single = _list[0];
                    _list[0] = null!;
                    _listCount = 0;
                    return single;
                }

                if (current is not null)
                {
                    Push(ref _list, ref _listCount, current);
                }

                return new ListSelector(Take(_list, ref _listCount));
            }

            return null;
        }

        private void Apply(CssSelectorToken token)
        {
            _invoked = true;

            switch (_state)
            {
                case State.Data:
                    OnData(token);
                    break;
                case State.Attribute:
                    OnAttribute(token);
                    break;
                case State.AttributeOperator:
                    OnAttributeOperator(token);
                    break;
                case State.AttributeValue:
                    OnAttributeValue(token);
                    break;
                case State.AttributeEnd:
                    OnAttributeEnd(token);
                    break;
                case State.PseudoClass:
                    OnPseudoClass(token);
                    break;
                case State.PseudoElement:
                    OnPseudoElement(token);
                    break;
                case State.Function:
                    OnFunctionState(token);
                    break;
                default:
                    _valid = false;
                    break;
            }
        }

        #endregion

        #region States

        private void OnData(CssSelectorToken token)
        {
            switch (token.Type)
            {
                //Begin of attribute [A]
                case CssTokenType.SquareBracketOpen:
                    _attrName = null;
                    _attrValue = null;
                    _attrOp = String.Empty;
                    _attrNs = null;
                    _attrCaseSensitivity = AttributeSelectorCaseSensitivity.Auto;
                    _state = State.Attribute;
                    _ready = false;
                    break;

                //Begin of Pseudo :P
                case CssTokenType.Colon:
                    _state = State.PseudoClass;
                    _ready = false;
                    break;

                //Begin of ID #I
                case CssTokenType.Hash:
                    Insert(new IdSelector(token.Data));
                    _ready = true;
                    break;

                //Begin of Class .c
                case CssTokenType.Class:
                    Insert(new ClassSelector(token.Data));
                    _ready = true;
                    break;

                //Begin of Type E
                case CssTokenType.Ident:
                    Insert(new TypeSelector(token.Data));
                    _ready = true;
                    break;

                //Whitespace could be significant
                case CssTokenType.Whitespace:
                    Insert(CssCombinator.Descendant);
                    break;

                //Various
                case CssTokenType.Delim:
                    OnDelim(token);
                    break;

                case CssTokenType.Comma:
                    InsertOr();
                    _ready = false;
                    break;

                case CssTokenType.Column:
                    Insert(CssCombinator.Column);
                    _ready = false;
                    break;

                case CssTokenType.Descendant:
                    Insert(CssCombinator.Descendant);
                    _ready = false;
                    break;

                case CssTokenType.Deep:
                    Insert(CssCombinator.Deep);
                    _ready = false;
                    break;

                default:
                    _valid = false;
                    break;
            }
        }

        private void OnAttribute(CssSelectorToken token)
        {
            if (token.Type != CssTokenType.Whitespace)
            {
                if (token.Type == CssTokenType.Ident || token.Type == CssTokenType.String)
                {
                    _state = State.AttributeOperator;
                    _attrName = token.Data;
                }
                else if (token.Type == CssTokenType.Delim && token.Data.Is(CombinatorSymbols.Pipe))
                {
                    _state = State.Attribute;
                    _attrNs = String.Empty;
                }
                else if (token.Type == CssTokenType.Delim && token.Data is "*")
                {
                    _state = State.AttributeOperator;
                    _attrName = "*";
                }
                else
                {
                    _state = State.Data;
                    _valid = false;
                }
            }
        }

        private void OnAttributeOperator(CssSelectorToken token)
        {
            if (token.Type != CssTokenType.Whitespace)
            {
                if (token.Type == CssTokenType.SquareBracketClose)
                {
                    _state = State.AttributeValue;
                    OnAttributeEnd(token);
                }
                else if (token.Type == CssTokenType.Match || token.Type == CssTokenType.Delim)
                {
                    _state = State.AttributeValue;
                    _attrOp = token.Data;

                    if (_attrOp == CombinatorSymbols.Pipe)
                    {
                        _attrNs = _attrName;
                        _attrName = null;
                        _attrOp = String.Empty;
                        _state = State.Attribute;
                    }
                }
                else
                {
                    _state = State.AttributeEnd;
                    _valid = false;
                }
            }
        }

        private void OnAttributeValue(CssSelectorToken token)
        {
            if (token.Type != CssTokenType.Whitespace)
            {
                if (token.Type is CssTokenType.Ident or CssTokenType.String or CssTokenType.Number)
                {
                    _state = State.AttributeEnd;
                    _attrValue = token.Data;
                }
                else
                {
                    _state = State.Data;
                    _valid = false;
                }
            }
        }

        private void OnAttributeEnd(CssSelectorToken token)
        {
            if (_attrCaseSensitivity == AttributeSelectorCaseSensitivity.Auto && token.Type == CssTokenType.Ident)
            {
                if (token.Data.Isi("i"))
                {
                    _attrCaseSensitivity = AttributeSelectorCaseSensitivity.CaseInsensitive;
                    return;
                }

                if (token.Data.Isi("s"))
                {
                    _attrCaseSensitivity = AttributeSelectorCaseSensitivity.CaseSensitive;
                    return;
                }
            }

            if (token.Type != CssTokenType.Whitespace)
            {
                _state = State.Data;
                _ready = true;

                if (token.Type == CssTokenType.SquareBracketClose)
                {
                    var selector = _attributeSelector is IAttributeSelectorFactory2 selectorFactory
                        ? selectorFactory.Create(_attrOp, _attrName!, _attrValue!, _attrNs, _attrCaseSensitivity)
                        : _attributeSelector.Create(_attrOp, _attrName!, _attrValue!, _attrNs, _attrCaseSensitivity == AttributeSelectorCaseSensitivity.CaseInsensitive);

                    _attrCaseSensitivity = AttributeSelectorCaseSensitivity.Auto;
                    Insert(selector);
                }
                else
                {
                    _valid = false;
                }
            }
        }

        private void OnPseudoClass(CssSelectorToken token)
        {
            _state = State.Data;
            _ready = true;

            if (token.Type == CssTokenType.Colon)
            {
                _state = State.PseudoElement;
                return;
            }
            else if (token.Type == CssTokenType.Function)
            {
                if (pseudoClassFunctions.TryGetValue(token.Data, out var creator))
                {
                    if (ExceedsNestingLimit())
                    {
                        _valid = false;
                        return;
                    }

                    _state = State.Function;
                    _function = creator.Invoke(this);
                    _ready = false;
                    return;
                }
                else if (_forgiving)
                {
                    return;
                }
            }
            else if (token.Type == CssTokenType.Ident)
            {
                var sel = _pseudoClassSelector.Create(token.Data);

                if (sel is not null)
                {
                    Insert(sel);
                    return;
                }
                else if (_forgiving)
                {
                    return;
                }
            }

            _valid = false;
        }

        private void OnPseudoElement(CssSelectorToken token)
        {
            _state = State.Data;
            _ready = true;

            if (token.Type == CssTokenType.Ident)
            {
                var sel = _pseudoElementSelector.Create(token.Data);

                if (sel is not null)
                {
                    _valid = _valid && !_nested;
                    Insert(sel);
                    return;
                }
            }
            else if (token.Type == CssTokenType.Function)
            {
                if (pseudoElementFunctions.TryGetValue(token.Data, out var creator))
                {
                    if (ExceedsNestingLimit())
                    {
                        _valid = false;
                        return;
                    }

                    _state = State.Function;
                    _function = creator.Invoke(this);
                    _ready = false;
                    return;
                }
                else if (_forgiving)
                {
                    return;
                }
            }

            _valid = false;
        }

        #endregion

        #region Insertations

        private void InsertOr()
        {
            _hasNamespace = false;

            if (_temp is not null)
            {
                Push(ref _list, ref _listCount, TakeComplex());
            }
        }

        private void Insert(ISelector selector)
        {
            if (_temp is not null)
            {
                if (_combinator is null)
                {
                    Push(ref _compound, ref _compoundCount, selector);
                }
                else
                {
                    var combinator = GetCombinator();
                    Push(ref _chain, ref _chainCount, ComplexSelector.CombinatorSelector.Create(TakeCompound(), combinator));
                    _temp = selector;
                }
            }
            else
            {
                ClearCombinators();
                _temp = selector;
            }
        }

        /// <summary>
        /// Takes the compound being read, a lone simple selector as it is.
        /// </summary>
        private ISelector TakeCompound()
        {
            var first = _temp!;
            _temp = null;

            if (_compoundCount == 0)
            {
                return first;
            }

            var selectors = new ISelector[_compoundCount + 1];
            selectors[0] = first;
            Array.Copy(_compound, 0, selectors, 1, _compoundCount);
            Array.Clear(_compound, 0, _compoundCount);
            _compoundCount = 0;
            return new CompoundSelector(selectors);
        }

        /// <summary>
        /// Takes the complex selector being read, a lone compound as it is.
        /// </summary>
        private ISelector TakeComplex()
        {
            var last = TakeCompound();

            if (_chainCount == 0)
            {
                return last;
            }

            Push(ref _chain, ref _chainCount, ComplexSelector.CombinatorSelector.CreateLast(last));
            return new ComplexSelector(Take(_chain, ref _chainCount));
        }

        private static void Push<T>(ref T[] buffer, ref Int32 count, T item)
        {
            if (count == buffer.Length)
            {
                Array.Resize(ref buffer, Math.Max(4, 2 * count));
            }

            buffer[count++] = item;
        }

        // Copies out the buffered items and clears the buffer, which must not keep them alive
        private static T[] Take<T>(T[] buffer, ref Int32 count)
        {
            var items = new T[count];
            Array.Copy(buffer, items, count);
            Array.Clear(buffer, 0, count);
            count = 0;
            return items;
        }

        private CssCombinator GetCombinator()
        {
            // Whitespace around a combinator is insignificant, so the pending ones mean the one
            // that is not a descendant (whitespace) combinator, or a descendant combinator if
            // all are; more than one other kind, e.g. "a > + b", is invalid.
            var combinator = _combinator!;
            _valid = _valid && !_combinatorConflict;
            ClearCombinators();
            return combinator;
        }

        private void Insert(CssCombinator cssCombinator)
        {
            if (cssCombinator != CssCombinator.Namespace)
            {
                _hasNamespace = false;
            }

            if (cssCombinator != CssCombinator.Descendant)
            {
                _combinatorConflict = _combinatorConflict || (_combinator is not null && _combinator != CssCombinator.Descendant);
                _combinator = cssCombinator;
            }
            else
            {
                _combinator ??= cssCombinator;
            }

            _lastCombinator = cssCombinator;
        }

        private void ClearCombinators()
        {
            _combinator = null;
            _lastCombinator = null;
            _combinatorConflict = false;
        }

        #endregion

        #region Substates

        private void OnDelim(CssSelectorToken token)
        {
            switch (token.Data[0])
            {
                case Symbols.Comma:
                    InsertOr();
                    _ready = false;
                    break;

                case Symbols.GreaterThan:
                    Insert(CssCombinator.Child);
                    _ready = false;
                    break;

                case Symbols.Plus:
                    Insert(CssCombinator.AdjacentSibling);
                    _ready = false;
                    break;

                case Symbols.Tilde:
                    Insert(CssCombinator.Sibling);
                    _ready = false;
                    break;

                case Symbols.Asterisk:
                    Insert(AllSelector.Instance);
                    _ready = true;
                    break;

                case Symbols.Pipe:
                    // One prefix per compound, and only in front of its type or universal selector:
                    // a|b|c or *|*|* is no selector. As the prefix is matched as a combinator that
                    // leads back to the same element, repeating it also built chains of any length.
                    if (_hasNamespace || (_temp is not null && (_compoundCount > 0 || _temp is not (TypeSelector or AllSelector)) && _lastCombinator != CssCombinator.Descendant))
                    {
                        _valid = false;
                    }

                    if (_lastCombinator == CssCombinator.Descendant)
                    {
                        Insert(new TypeSelector(String.Empty));
                    }

                    Insert(CssCombinator.Namespace);
                    _hasNamespace = true;
                    _ready = false;
                    break;

                case Symbols.Ampersand:
                    // The basic idea here is to also progressively support
                    // AngleSharp.Css without requiring AngleSharp.Css to use 1.1.0
                    // of AngleSharp; instead this architecture also works (without
                    // nested support) for AngleSharp.Css with AngleSharp 1.0.0.
                    Insert(_attributeSelector.Create("&", String.Empty, String.Empty, null, true));
                    _ready = true;
                    break;

                default:
                    _valid = false;
                    break;
            }
        }

        private void OnFunctionState(CssSelectorToken token)
        {
            if (_function!.Finished(token))
            {
                // Selectors 4 takes a complex selector list in :not(), a :not() included; the
                // Selectors 3 rule against nesting it was the only one barring it here.
                var function = _function;
                var sel = function.Produce();

                if (sel is null && (function.IsTooDeep || _child is { _tooDeep: true }))
                {
                    _tooDeep = true;
                }

                _function = null;
                _state = State.Data;
                _ready = true;

                if (sel is not null)
                {
                    Insert(sel);
                    return;
                }

                _valid = false;
            }
        }

        // A level has one function open at a time, and its constructor is done with once the
        // function has produced its selector, so the one for the level below is reused.
        private CssSelectorConstructor CreateChild(Boolean forgiving)
        {
            var child = _child ??= new CssSelectorConstructor(_tokenizer, _attributeSelector, _pseudoClassSelector, _pseudoElementSelector, depth: (Byte)(_depth + 1));
            child.Reset(invoked: true, forgiving);
            return child;
        }

        /// <summary>
        /// Puts this constructor and the ones below it back into their initial state, which
        /// also lets go of the selectors an invalid input left behind.
        /// </summary>
        private void Release()
        {
            for (var constructor = this; constructor is not null; constructor = constructor._child)
            {
                constructor.Reset(invoked: false, forgiving: false);
            }
        }

        private void Reset(Boolean invoked, Boolean forgiving)
        {
            ClearCombinators();
            _state = State.Data;
            _temp = null;
            Array.Clear(_compound, 0, _compoundCount);
            _compoundCount = 0;
            Array.Clear(_chain, 0, _chainCount);
            _chainCount = 0;
            Array.Clear(_list, 0, _listCount);
            _listCount = 0;
            _attrName = null;
            _attrValue = null;
            _attrCaseSensitivity = AttributeSelectorCaseSensitivity.Auto;
            _attrOp = String.Empty;
            _attrNs = null;
            _valid = true;
            _hasNamespace = false;
            _tooDeep = false;
            _nested = false;
            _ready = true;
            _function = null;
            _invoked = invoked;
            _forgiving = forgiving;
        }

        // Invalid here makes the whole selector invalid: every function state, the forgiving
        // ones included, produces nothing for an invalid argument, which invalidates its parent.
        // The tokens that follow stay at this level, so the chain never grows past the limit.
        private Boolean ExceedsNestingLimit()
        {
            if (_depth >= MaxNestingDepth)
            {
                _tooDeep = true;
                return true;
            }

            return false;
        }

        #endregion

        #region State-Machine

        /// <summary>
        /// The various parsing states.
        /// </summary>
        private enum State : Byte
        {
            Data,
            Function,
            Attribute,
            AttributeOperator,
            AttributeValue,
            AttributeEnd,
            PseudoClass,
            PseudoElement
        }

        #endregion

        #region Function States

        private abstract class FunctionState
        {
            public Boolean Finished(CssSelectorToken token)
            {
                return OnToken(token);
            }

            public abstract ISelector? Produce();

            /// <summary>
            /// Gets if the argument nested functions past the limit, which no forgiving list
            /// above may drop as just an invalid branch.
            /// </summary>
            public virtual Boolean IsTooDeep => false;

            protected abstract Boolean OnToken(CssSelectorToken token);

            protected Priority ResolveMostSpecificParameter(ISelector parameter)
            {
                if (parameter is ListSelector list)
                {
                    // Not LINQ's Max: that boxes the list's enumerator for every function parsed.
                    // Callers rule out an empty list, on which Max threw.
                    var max = list.Length > 0 ? list[0].Specificity : Priority.Zero;

                    for (var i = 1; i < list.Length; i++)
                    {
                        var specificity = list[i].Specificity;

                        if (specificity > max)
                        {
                            max = specificity;
                        }
                    }

                    return max;
                }

                return parameter.Specificity;
            }
        }

        private sealed class NotFunctionState : FunctionState
        {
            private readonly CssSelectorConstructor _selector;

            public NotFunctionState(CssSelectorConstructor parent)
            {
                _selector = parent.CreateChild(false);
                _selector._nested = true;
            }

            protected override Boolean OnToken(CssSelectorToken token)
            {
                if (token.Type != CssTokenType.RoundBracketClose || _selector._state != State.Data)
                {
                    _selector.Apply(token);
                    return false;
                }

                return true;
            }

            public override ISelector? Produce()
            {
                var valid = _selector.IsValid;
                // Only null for an invalid argument
                var sel = _selector.GetResult()!;

                if (valid)
                {
                    var specificity = ResolveMostSpecificParameter(sel);
                    return new ArgumentPseudoClassSelector(PseudoClassNames.Not, sel, specificity, negate: true);
                }

                return null;
            }
        }

        /// <summary>
        /// Reads a comma separated argument a branch at a time, each with a constructor of its
        /// own that is strict about what it reads, so that a branch is valid or invalid as a
        /// whole. Brackets are balanced here rather than by the branch: an invalid branch may
        /// stop following them, e.g. at a function it does not know, whose closing bracket must
        /// not end the whole argument (Selectors 4, 3.1.1).
        /// </summary>
        private abstract class BranchingFunctionState : FunctionState
        {
            private readonly CssSelectorConstructor _parent;
            private CssSelectorConstructor _branch;
            private Int32 _brackets;
            private Boolean _started;
            private Boolean _tooDeep;

            protected BranchingFunctionState(CssSelectorConstructor parent)
            {
                _parent = parent;
                _branch = StartBranch();
            }

            public override Boolean IsTooDeep => _tooDeep;

            protected override Boolean OnToken(CssSelectorToken token)
            {
                var type = token.Type;

                if (_brackets == 0 && type == CssTokenType.RoundBracketClose)
                {
                    EndBranch();
                    return true;
                }

                if (_brackets == 0 && type == CssTokenType.Comma)
                {
                    EndBranch();
                    return false;
                }

                if (!_started)
                {
                    if (type == CssTokenType.Whitespace)
                    {
                        return false;
                    }

                    _started = true;
                    OnBranchStart(_branch, token);
                }

                if (type == CssTokenType.Function || type == CssTokenType.SquareBracketOpen || (type == CssTokenType.Invalid && token.Data == "("))
                {
                    _brackets++;
                }
                else if ((type == CssTokenType.RoundBracketClose || type == CssTokenType.SquareBracketClose) && _brackets > 0)
                {
                    _brackets--;
                }

                _branch.Apply(token);
                return false;
            }

            /// <summary>
            /// Called with the first token of a branch that is not whitespace.
            /// </summary>
            protected virtual void OnBranchStart(CssSelectorConstructor branch, CssSelectorToken token)
            {
            }

            /// <summary>
            /// Called with the selector of a valid branch, or with null for an empty or invalid one.
            /// </summary>
            protected abstract void OnBranch(ISelector? selector, Boolean empty);

            private void EndBranch()
            {
                var selector = _started && _branch.IsValid ? _branch.GetResult() : null;
                _tooDeep = _tooDeep || _branch._tooDeep;
                OnBranch(selector, !_started);
                _branch = StartBranch();
            }

            private CssSelectorConstructor StartBranch()
            {
                var branch = _parent.CreateChild(false);
                // no pseudo-element in a branch, as in :not()
                branch._nested = true;
                _started = false;
                _brackets = 0;
                return branch;
            }

            protected static ISelector Combine(List<ISelector> selectors) =>
                selectors.Count == 1 ? selectors[0] : new ListSelector(selectors.ToArray());
        }

        /// <summary>
        /// :has() takes a list of relative selectors, a branch starting with a combinator being
        /// relative to :scope. Like the forgiving lists it drops a branch that is invalid, but an
        /// argument without any branch is invalid.
        /// </summary>
        private sealed class HasFunctionState(CssSelectorConstructor parent) : BranchingFunctionState(parent)
        {
            private readonly List<ISelector> _branches = [];
            private Boolean _valid = true;
            private Boolean _any;

            protected override void OnBranchStart(CssSelectorConstructor branch, CssSelectorToken token)
            {
                if (token.Type == CssTokenType.Delim && token.Data[0] is Symbols.GreaterThan or Symbols.Plus or Symbols.Tilde)
                {
                    // Roughly equivalent to inserting an implicit :scope
                    branch.Insert(ScopePseudoClassSelector.Instance);
                    branch.Apply(CssSelectorToken.Whitespace);
                }
            }

            protected override void OnBranch(ISelector? selector, Boolean empty)
            {
                if (empty)
                {
                    // ":has()" and ":has(a,)" alike
                    _valid = false;
                }
                else if (selector is not null)
                {
                    _branches.Add(selector);
                }

                _any = true;
            }

            public override ISelector? Produce()
            {
                if (!_valid || !_any || IsTooDeep)
                {
                    return null;
                }

                if (_branches.Count == 0)
                {
                    return HasSelector.Create(new ListSelector([]), _branches, Priority.Zero);
                }

                var sel = Combine(_branches);
                var specificity = ResolveMostSpecificParameter(sel);
                return HasSelector.Create(sel, _branches, specificity);
            }
        }

        /// <summary>
        /// Base implementation for :matches(), :is(), :where(): a forgiving list, which drops the
        /// branches that are invalid and keeps the others.
        /// </summary>
        private abstract class BaseMatchingFunctionState(CssSelectorConstructor parent) : BranchingFunctionState(parent)
        {
            private readonly List<ISelector> _branches = [];

            protected abstract String Name { get; }

            protected abstract Priority DecideSpecificity(ISelector innerSelector);

            protected override void OnBranch(ISelector? selector, Boolean empty)
            {
                if (selector is not null)
                {
                    _branches.Add(selector);
                }
            }

            public override ISelector? Produce()
            {
                if (IsTooDeep)
                {
                    return null;
                }

                if (_branches.Count == 0)
                {
                    return new ArgumentPseudoClassSelector(Name, new ListSelector([]), Priority.Zero, negate: false);
                }

                var sel = Combine(_branches);
                return new ArgumentPseudoClassSelector(Name, sel, DecideSpecificity(sel), negate: false);
            }
        }

        private sealed class MatchesFunctionState(CssSelectorConstructor parent) : BaseMatchingFunctionState(parent)
        {
            protected override String Name => PseudoClassNames.Matches;

            protected override Priority DecideSpecificity(ISelector innerSelector) => ResolveMostSpecificParameter(innerSelector);
        }

        private sealed class IsFunctionState(CssSelectorConstructor parent) : BaseMatchingFunctionState(parent)
        {
            protected override String Name => PseudoClassNames.Is;

            protected override Priority DecideSpecificity(ISelector innerSelector) => ResolveMostSpecificParameter(innerSelector);
        }

        private sealed class WhereFunctionState(CssSelectorConstructor parent) : BaseMatchingFunctionState(parent)
        {
            protected override String Name => PseudoClassNames.Where;

            protected override Priority DecideSpecificity(ISelector innerSelector) => Priority.Zero;
        }

        private sealed class StateFunctionState : FunctionState
        {
            private Boolean _valid = true;
            private String? _value;

            protected override Boolean OnToken(CssSelectorToken token)
            {
                if (token.Type == CssTokenType.Ident && _value is null)
                {
                    _value = token.Data;
                }
                else if (token.Type == CssTokenType.RoundBracketClose)
                {
                    return true;
                }
                else if (token.Type != CssTokenType.Whitespace)
                {
                    _valid = false;
                }

                return false;
            }

            public override ISelector? Produce()
            {
                if (_valid && _value is not null)
                {
                    var name = _value;
                    var code = PseudoClassNames.State.CssFunction(name);
                    return new PseudoClassSelector(el => ElementInternals.Of(el)?.States.Has(name) == true, code);
                }

                return null;
            }
        }

        private sealed class DirFunctionState : FunctionState
        {
            private Boolean _valid;
            private String ?_value;

            public DirFunctionState()
            {
                _valid = true;
                _value = null;
            }

            protected override Boolean OnToken(CssSelectorToken token)
            {
                if (token.Type == CssTokenType.Ident)
                {
                    _value = token.Data;
                }
                else if (token.Type == CssTokenType.RoundBracketClose)
                {
                    return true;
                }
                else if (token.Type != CssTokenType.Whitespace)
                {
                    _valid = false;
                }

                return false;
            }

            public override ISelector? Produce()
            {
                if (_valid && _value is not null)
                {
                    var code = PseudoClassNames.Dir.CssFunction(_value);
                    return new PseudoClassSelector(el => el is IHtmlElement htmlEl && _value.Isi(htmlEl.Direction), code);
                }

                return null;
            }
        }

        private sealed class LangFunctionState : FunctionState
        {
            private Boolean valid;
            private String? value;

            public LangFunctionState()
            {
                valid = true;
                value = null;
            }

            protected override Boolean OnToken(CssSelectorToken token)
            {
                if (token.Type == CssTokenType.Ident)
                {
                    value = token.Data;
                }
                else if (token.Type == CssTokenType.RoundBracketClose)
                {
                    return true;
                }
                else if (token.Type != CssTokenType.Whitespace)
                {
                    valid = false;
                }

                return false;
            }

            public override ISelector? Produce()
            {
                if (valid && value is not null)
                {
                    var code = PseudoClassNames.Lang.CssFunction(value);
                    return new PseudoClassSelector(el =>
                    {
                        var language = GetLanguage(el);
                        return language is not null && (
                            language.Equals(value, StringComparison.OrdinalIgnoreCase) ||
                            language.Length > value.Length && language[value.Length] == '-'
                                && language.StartsWith(value, StringComparison.OrdinalIgnoreCase));
                    }, code);
                }

                return null;
            }

            private static String? GetLanguage(IElement element)
            {
                for (var current = element; current is not null; current = current.ParentElement)
                {
                    var language = current.GetAttribute(NamespaceNames.XmlUri, AttributeNames.Lang);

                    if (language is null && (current.NamespaceUri == NamespaceNames.HtmlUri || current.NamespaceUri == NamespaceNames.SvgUri))
                    {
                        language = current.GetAttribute(null, AttributeNames.Lang);
                    }

                    if (language is not null)
                    {
                        return language;
                    }
                }

                return element.Owner?.Context.GetLanguage();
            }
        }

        private sealed class PickerFunctionState : FunctionState
        {
            private Boolean valid;
            private String? value;

            public PickerFunctionState()
            {
                valid = true;
                value = null;
            }

            protected override Boolean OnToken(CssSelectorToken token)
            {
                if (token.Type == CssTokenType.Ident)
                {
                    value = token.Data;
                }
                else if (token.Type == CssTokenType.RoundBracketClose)
                {
                    return true;
                }
                else if (token.Type != CssTokenType.Whitespace)
                {
                    valid = false;
                }

                return false;
            }

            public override ISelector? Produce()
            {
                if (valid && value is not null)
                {
                    var code = PseudoElementNames.Picker.CssFunction(value);
                    return new PseudoElementSelector(el => el.IsPseudo(code), code);
                }

                return null;
            }
        }

        private sealed class PartFunctionState : FunctionState
        {
            private readonly List<String> _names = new();
            private Boolean _valid = true;

            protected override Boolean OnToken(CssSelectorToken token)
            {
                if (token.Type == CssTokenType.Ident)
                {
                    _names.Add(token.Data);
                }
                else if (token.Type == CssTokenType.RoundBracketClose)
                {
                    return true;
                }
                else if (token.Type != CssTokenType.Whitespace)
                {
                    _valid = false;
                }

                return false;
            }

            public override ISelector? Produce() =>
                _valid && _names.Count > 0 ? new PartPseudoElementSelector(_names.ToArray()) : null;
        }

        private sealed class ContainsFunctionState : FunctionState
        {
            private Boolean _valid;
            private String? _value;

            public ContainsFunctionState()
            {
                _valid = true;
                _value = null;
            }

            protected override Boolean OnToken(CssSelectorToken token)
            {
                if (token.Type == CssTokenType.Ident || token.Type == CssTokenType.String)
                {
                    _value = token.Data;
                }
                else if (token.Type == CssTokenType.RoundBracketClose)
                {
                    return true;
                }
                else if (token.Type != CssTokenType.Whitespace)
                {
                    _valid = false;
                }

                return false;
            }

            public override ISelector? Produce()
            {
                if (_valid && _value is not null)
                {
                    var code = PseudoClassNames.Contains.CssFunction(_value);
                    var matcher = new TextContainsMatcher(_value);
                    return new PseudoClassSelector(matcher.Matches, code);
                }

                return null;
            }
        }

        private sealed class HostContextFunctionState(CssSelectorConstructor parent) : FunctionState
        {
            private readonly CssSelectorConstructor _selector = parent.CreateChild(false);

            protected override Boolean OnToken(CssSelectorToken token)
            {
                if (token.Type != CssTokenType.RoundBracketClose || _selector._state != State.Data)
                {
                    _selector.Apply(token);
                    return false;
                }

                return true;
            }

            public override ISelector? Produce()
            {
                var valid = _selector.IsValid;
                // Only null for an invalid argument
                var sel = _selector.GetResult()!;

                if (valid)
                {
                    return new PseudoClassSelector(el =>
                    {
                        var shadowRoot = el.Parent as IShadowRoot;
                        var host = shadowRoot?.Host;

                        while (host is not null)
                        {
                            if (sel.Match(host))
                            {
                                return true;
                            }

                            host = host.ParentElement;
                        }

                        return false;
                    }, PseudoClassNames.HostContext, sel);
                }

                return null;
            }
        }

        /// <summary>
        /// :host(compound) - the shadow host (the scope of a shadow tree's style sheets), if the
        /// compound matches it.
        /// </summary>
        private sealed class HostFunctionState(CssSelectorConstructor parent) : FunctionState
        {
            private readonly CssSelectorConstructor _selector = parent.CreateChild(false);

            protected override Boolean OnToken(CssSelectorToken token)
            {
                if (token.Type != CssTokenType.RoundBracketClose || _selector._state != State.Data)
                {
                    _selector.Apply(token);
                    return false;
                }

                return true;
            }

            public override ISelector? Produce()
            {
                var valid = _selector.IsValid;
                // Only null for an invalid argument
                var sel = _selector.GetResult()!;

                if (valid)
                {
                    return new PseudoClassSelector((el, scope) => Object.ReferenceEquals(el, scope) && el.ShadowRoot is not null && sel.Match(el, scope), PseudoClassNames.Host, sel);
                }

                return null;
            }
        }

        private sealed class ChildFunctionState(Func<Int32, Int32, ISelector, ISelector> creator, CssSelectorConstructor parent, Boolean withOptionalSelector = true) : FunctionState
        {
            private readonly CssSelectorConstructor _parent = parent;

            private Boolean _valid = true;
            private Int32 _step;
            private Int32 _offset;
            private Int32 _sign = 1;
            private ParseState _state = ParseState.Initial;
            private CssSelectorConstructor? _nested;
            private readonly Boolean _allowOf = withOptionalSelector;
            private readonly Func<Int32, Int32, ISelector, ISelector> _creator = creator;

            public override ISelector? Produce()
            {
                var invalid = !_valid || (_nested is not null && !_nested.IsValid);

                if (!invalid)
                {
                    var sel = _nested?.GetResult() ?? AllSelector.Instance;
                    return _creator.Invoke(_step, _offset, sel);
                }

                return null;
            }

            protected override Boolean OnToken(CssSelectorToken token)
            {
                return _state switch
                {
                    ParseState.Initial          => OnInitial(token),
                    ParseState.AfterInitialSign => OnAfterInitialSign(token),
                    ParseState.Offset           => OnOffset(token),
                    ParseState.AfterOffsetWhitespace => OnAfterOffsetWhitespace(token),
                    ParseState.AfterOffsetSign  => OnAfterOffsetSign(token),
                    ParseState.BeforeOf         => OnBeforeOf(token),
                    _                           => OnAfter(token)
                };
            }

            private Boolean OnAfterInitialSign(CssSelectorToken token)
            {
                if (token.Type == CssTokenType.Number)
                {
                    return OnOffset(token);
                }

                if (token.Type == CssTokenType.Dimension)
                {
                    var integral = token.Data.Remove(token.Data.Length - 1);
                    _valid = _valid && token.Data.EndsWith("n", StringComparison.OrdinalIgnoreCase) && TryParseNthValue(integral, _sign, out _step);
                    _sign = 1;
                    _state = ParseState.Offset;
                    return false;
                }
                else if (token.Type == CssTokenType.Ident && token.Data.Isi("n"))
                {
                    _step = _sign;
                    _sign = 1;
                    _state = ParseState.Offset;
                    return false;
                }
                else if (_state == ParseState.Initial && token.Type == CssTokenType.Ident && token.Data.Isi("-n"))
                {
                    _step = -1;
                    _state = ParseState.Offset;
                    return false;
                }
                else if (token.Type == CssTokenType.Ident && OnDashedN(token.Data))
                {
                    return false;
                }

                _valid = false;
                return token.Type == CssTokenType.RoundBracketClose;
            }

            // Handles the idents "n-", "-n-", "n-<digits>" and "-n-<digits>",
            // which the tokenizer produces for e.g. "n- 1" and "n-1".
            private Boolean OnDashedN(String data)
            {
                var negative = data.Length > 0 && data[0] == '-';

                if (negative && _state != ParseState.Initial)
                {
                    return false;
                }

                var start = negative ? 1 : 0;

                if (data.Length < start + 2 || (data[start] != 'n' && data[start] != 'N') || data[start + 1] != '-')
                {
                    return false;
                }

                var digits = data.Substring(start + 2);

                if (digits.Length == 0)
                {
                    _step = negative ? -1 : _sign;
                    _sign = -1;
                    _state = ParseState.AfterOffsetSign;
                    return true;
                }

                foreach (var c in digits)
                {
                    if (c < '0' || c > '9')
                    {
                        return false;
                    }
                }

                if (!Int32.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var offset) || offset > MaxNthValue)
                {
                    return false;
                }

                _step = negative ? -1 : _sign;
                _sign = 1;
                _offset = -offset;
                _state = ParseState.BeforeOf;
                return true;
            }

            private Boolean OnAfter(CssSelectorToken token)
            {
                if (token.Type != CssTokenType.RoundBracketClose || _nested!._state != State.Data)
                {
                    _nested!.Apply(token);
                    return false;
                }

                return true;
            }

            private Boolean OnBeforeOf(CssSelectorToken token)
            {
                if (token.Type == CssTokenType.Whitespace)
                {
                    return false;
                }

                if (token.Data.Isi(Keywords.Of))
                {
                    _valid = _valid && _allowOf;
                    _state = ParseState.AfterOf;
                    _nested = _parent.CreateChild(false);
                    return false;
                }
                else if (token.Type == CssTokenType.RoundBracketClose)
                {
                    return true;
                }

                _valid = false;
                return false;
            }

            private Boolean OnOffset(CssSelectorToken token)
            {
                if (token.Type == CssTokenType.Whitespace)
                {
                    _state = ParseState.AfterOffsetWhitespace;
                    return false;
                }

                if (token.Type == CssTokenType.Delim && token.Data.IsOneOf("+", "-"))
                {
                    _sign = token.Data is "-" ? -1 : +1;
                    _state = ParseState.AfterOffsetSign;
                    return false;
                }

                if (token.Type == CssTokenType.Number)
                {
                    _valid = _valid && TryParseNthValue(token.Data, _sign, out _offset);
                    _state = ParseState.BeforeOf;
                    return false;
                }

                return OnBeforeOf(token);
            }

            private Boolean OnAfterOffsetWhitespace(CssSelectorToken token)
            {
                if (token.Type == CssTokenType.Whitespace)
                {
                    return false;
                }

                if (token.Type == CssTokenType.Delim && token.Data.IsOneOf("+", "-"))
                {
                    _sign = token.Data is "-" ? -1 : +1;
                    _state = ParseState.AfterOffsetSign;
                    return false;
                }

                _state = ParseState.Offset;
                return OnOffset(token);
            }

            private Boolean OnAfterOffsetSign(CssSelectorToken token)
            {
                if (token.Type == CssTokenType.Whitespace)
                {
                    return false;
                }

                if (token.Type == CssTokenType.Number && !token.Data.StartsWith("+", StringComparison.Ordinal) && !token.Data.StartsWith("-", StringComparison.Ordinal))
                {
                    return OnOffset(token);
                }

                _valid = false;
                return OnBeforeOf(token);
            }

            private Boolean OnInitial(CssSelectorToken token)
            {
                if (token.Type == CssTokenType.Whitespace)
                {
                    return false;
                }

                if (token.Data.Isi(Keywords.Odd))
                {
                    _state = ParseState.BeforeOf;
                    _step = 2;
                    _offset = 1;
                    return false;
                }
                else if (token.Data.Isi(Keywords.Even))
                {
                    _state = ParseState.BeforeOf;
                    _step = 2;
                    _offset = 0;
                    return false;
                }
                else if (token.Type == CssTokenType.Delim && token.Data.IsOneOf("+", "-"))
                {
                    _sign = token.Data is "-" ? -1 : +1;
                    _state = ParseState.AfterInitialSign;
                    return false;
                }

                return OnAfterInitialSign(token);
            }

            private static Boolean TryParseNthValue(String text, Int32 sign, out Int32 value)
            {
                if (Int32.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) &&
                    parsed >= -MaxNthValue &&
                    parsed <= MaxNthValue)
                {
                    value = parsed * sign;
                    return true;
                }

                value = 0;
                return false;
            }

            private enum ParseState : Byte
            {
                Initial,
                AfterInitialSign,
                Offset,
                AfterOffsetWhitespace,
                AfterOffsetSign,
                BeforeOf,
                AfterOf
            }
        }

        #endregion
    }
}
