namespace AngleSharp.Css.Dom
{
    using AngleSharp.Css.Parser;
    using AngleSharp.Dom;
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// Represents a complex selector, i.e. one or more compound selectors
    /// separated by combinators.
    /// </summary>
    sealed class ComplexSelector : ISelector
    {
        #region Fields

        // Exactly one part per compound, the last with no combinator. CssSelectorConstructor
        // collects them in a buffer of its own and hands over the finished array, where a List
        // cost an object and spare capacity per selector.
        private readonly CombinatorSelector[] _combinators;

        private Priority? _specificity;

        #endregion

        #region ctor

        /// <summary>
        /// Creates a complex selector of the given parts, taking over the array.
        /// </summary>
        public ComplexSelector(CombinatorSelector[] combinators)
        {
            _combinators = combinators;

            for (var i = 0; i < combinators.Length; i++)
            {
                if (combinators[i].ContainsHas)
                {
                    ContainsHas = true;
                    break;
                }
            }
        }

        #endregion

        #region Properties

        // Cached on first read: the chain is complete from construction on.
        public Priority Specificity
        {
            get
            {
                if (_specificity is null)
                {
                    var sum = new Priority();
                    var n = _combinators.Length;

                    for (var i = 0; i < n; i++)
                    {
                        sum += _combinators[i].Selector.Specificity;
                    }

                    _specificity = sum;
                }

                return _specificity.Value;
            }
        }

        public String Text
        {
            get
            {
                var parts = new String[2 * _combinators.Length + 1];

                if (_combinators.Length > 0)
                {
                    var l = 0;
                    var n = _combinators.Length - 1;

                    for (var i = 0; i < n; i++)
                    {
                        parts[l++] = _combinators[i].Selector.Text;
                        parts[l++] = _combinators[i].Delimiter!;
                    }

                    parts[l] = _combinators[n].Selector.Text;
                }

                return String.Concat(parts);
            }
        }

        public Int32 Length => _combinators.Length;

        /// <summary>
        /// Gets if any part of the selector contains a :has().
        /// </summary>
        public Boolean ContainsHas { get; }

        #endregion

        #region Methods

        public void Accept(ISelectorVisitor visitor)
        {
            var selectors = _combinators.Select(m => m.Selector);
            var symbols = _combinators.Take(_combinators.Length - 1).Select(m => m.Delimiter!);
            visitor.Combinator(selectors, symbols);
        }

        public Boolean Match(IElement element, IElement? scope)
        {
            var last = _combinators.Length - 1;
            var part = _combinators[last];

            if (last == 0)
            {
                return part.Selector.Match(element, scope);
            }

            // A :has() costs a subtree walk, while the rest of the chain usually rejects the
            // element after a few ancestors - so for "a :has(b)" ask about the a first.
            if (part.ContainsHas)
            {
                return MatchCascade(last - 1, element, scope) && part.Selector.Match(element, scope);
            }

            return part.Selector.Match(element, scope) && MatchCascade(last - 1, element, scope);
        }

        public ISelector GetSelector(Int32 index) => _combinators[index].Selector;

        public CssCombinatorKind GetKind(Int32 index) => _combinators[index].Kind;

        #endregion

        #region Helpers

        private Boolean MatchCascade(Int32 pos, IElement element, IElement? scope)
        {
            var combinatorSelector = _combinators[pos];
            var cursor = new CombinatorCursor(combinatorSelector.Kind, element);

            while (cursor.MoveNext())
            {
                var newElement = cursor.Current;

                // the shadow host is featureless within its shadow tree: only :host selectors match it,
                // and nothing beyond it can be reached (except by :host-context)
                if (cursor.IsShadowHost && (pos != 0 || !combinatorSelector.Selector.Text.StartsWith(":host", StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                var matched = combinatorSelector.ContainsHas
                    ? (pos == 0 || MatchCascade(pos - 1, newElement, scope)) && combinatorSelector.Selector.Match(newElement, scope)
                    : combinatorSelector.Selector.Match(newElement, scope) && (pos == 0 || MatchCascade(pos - 1, newElement, scope));

                if (matched)
                {
                    return true;
                }
            }

            return false;
        }

        #endregion

        #region Nested Structure

        internal struct CombinatorSelector
        {
            public String? Delimiter;
            public CssCombinatorKind Kind;
            public ISelector Selector;
            public Boolean ContainsHas;

            /// <summary>
            /// Creates the part for a compound followed by the given combinator.
            /// </summary>
            public static CombinatorSelector Create(ISelector selector, CssCombinator combinator)
            {
                var changed = combinator.Change(selector);
                return new CombinatorSelector
                {
                    Selector = changed,
                    Kind = combinator.Kind,
                    Delimiter = combinator.Delimiter,
                    ContainsHas = HasSelector.IsContainedIn(changed),
                };
            }

            /// <summary>
            /// Creates the last part, which no combinator follows.
            /// </summary>
            public static CombinatorSelector CreateLast(ISelector selector) => new()
            {
                Selector = selector,
                Kind = CssCombinatorKind.None,
                Delimiter = null,
                ContainsHas = HasSelector.IsContainedIn(selector),
            };
        }

        #endregion
    }
}
