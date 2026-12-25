namespace AngleSharp.Css.Dom
{
    using AngleSharp.Css.Parser;
    using AngleSharp.Dom;
    using System;
    using System.Buffers;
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

        // Levels of a chain matched by recursion, each a small frame. Selector functions nest at
        // most CssSelectorConstructor.MaxNestingDepth deep, and every one of them may start a chain
        // of its own, so the worst case is the product of the two (SelectorNestingTests).
        private const Int32 RecursionBudget = 8;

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

        /// <summary>
        /// Gets the same selector as a descendant of :scope, as a branch of :has() is matched.
        /// </summary>
        internal ComplexSelector WithLeadingScope()
        {
            var combinators = new CombinatorSelector[_combinators.Length + 1];
            combinators[0] = CombinatorSelector.Create(ScopePseudoClassSelector.Instance, CssCombinator.Descendant);
            Array.Copy(_combinators, 0, combinators, 1, _combinators.Length);
            return new ComplexSelector(combinators);
        }

        #endregion

        #region Helpers

        // The compounds left of the last one are matched by a search that backtracks: each
        // combinator offers candidates (all ancestors, all preceding siblings, ...) and the search
        // goes left from every one that matches until the first compound matches. The first few
        // levels recurse, which keeps each cursor on the stack; a longer chain goes on with
        // MatchCascadeIteratively, as recursing once per compound overflowed the stack on a long
        // enough one. Measured against 1.11.3, a loop from the first level made selectors
        // of three compounds such as "div p a" about a quarter slower; the recursion is as fast as
        // before.
        private Boolean MatchCascade(Int32 pos, IElement element, IElement? scope, Int32 budget = RecursionBudget)
        {
            if (pos == 0)
            {
                return MatchSingleCascade(element, scope);
            }

            if (budget == 0)
            {
                return MatchCascadeIteratively(pos, element, scope);
            }

            var part = _combinators[pos];
            var cursor = new CombinatorCursor(part.Kind, element);

            while (cursor.MoveNext())
            {
                var candidate = cursor.Current;

                if (cursor.IsShadowHost && IsHiddenShadowHost(pos, part))
                {
                    continue;
                }

                var matched = part.ContainsHas
                    ? MatchCascade(pos - 1, candidate, scope, budget - 1) && part.Selector.Match(candidate, scope)
                    : part.Selector.Match(candidate, scope) && MatchCascade(pos - 1, candidate, scope, budget - 1);

                if (matched)
                {
                    return true;
                }
            }

            return false;
        }

        // The same search with a cursor per compound in an array of its own rather than a call per
        // compound, for what is left of a chain past the levels MatchCascade recurses
        private Boolean MatchCascadeIteratively(Int32 start, IElement element, IElement? scope)
        {
            var cursors = ArrayPool<CombinatorCursor>.Shared.Rent(start + 1);

            try
            {
                var pos = start;
                cursors[pos] = new CombinatorCursor(_combinators[pos].Kind, element);

                while (true)
                {
                    ref var cursor = ref cursors[pos];

                    if (!cursor.MoveNext())
                    {
                        // nothing left here: back to the candidate of the compound to the right
                        if (pos == start)
                        {
                            return false;
                        }

                        pos++;
                        continue;
                    }

                    var part = _combinators[pos];
                    var candidate = cursor.Current;

                    if ((cursor.IsShadowHost && IsHiddenShadowHost(pos, part)) || (!part.ContainsHas && !part.Selector.Match(candidate, scope)))
                    {
                        continue;
                    }

                    if (pos > 0)
                    {
                        pos--;
                        cursors[pos] = new CombinatorCursor(_combinators[pos].Kind, candidate);
                        continue;
                    }

                    if (part.ContainsHas && !part.Selector.Match(candidate, scope))
                    {
                        continue;
                    }

                    // The whole chain matched up to here; on the way back the compounds holding a
                    // :has(), whose check was put off until the rest matched, are checked now. One
                    // that fails goes on with its next candidate.
                    while (true)
                    {
                        if (pos == start)
                        {
                            return true;
                        }

                        pos++;
                        var deferred = _combinators[pos];

                        if (deferred.ContainsHas && !deferred.Selector.Match(cursors[pos].Current, scope))
                        {
                            break;
                        }
                    }
                }
            }
            finally
            {
                // the cursors hold elements and node lists, which the pool must not keep alive
                Array.Clear(cursors, 0, start + 1);
                ArrayPool<CombinatorCursor>.Shared.Return(cursors);
            }
        }

        // The chain of two compounds, the most common one, as a plain loop over the candidates
        private Boolean MatchSingleCascade(IElement element, IElement? scope)
        {
            var part = _combinators[0];
            var cursor = new CombinatorCursor(part.Kind, element);

            while (cursor.MoveNext())
            {
                if (!(cursor.IsShadowHost && IsHiddenShadowHost(0, part)) && part.Selector.Match(cursor.Current, scope))
                {
                    return true;
                }
            }

            return false;
        }

        // The shadow host is featureless within its shadow tree: only :host selectors match it,
        // and nothing beyond it can be reached (except by :host-context). Callers ask the cursor
        // first, so this is only called for a shadow host.
        private static Boolean IsHiddenShadowHost(Int32 pos, in CombinatorSelector part) =>
            pos != 0 || !part.Selector.Text.StartsWith(":host", StringComparison.OrdinalIgnoreCase);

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
