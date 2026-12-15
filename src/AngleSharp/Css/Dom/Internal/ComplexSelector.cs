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

        private readonly List<CombinatorSelector> _combinators;

        private Priority? _specificity;

        #endregion

        #region ctor

        public ComplexSelector()
        {
            _combinators = [];
        }

        #endregion

        #region Properties

        // Cached once assembled: AppendSelector/ConcludeSelector are the only mutators, both stop
        // taking effect once IsReady is set, and both clear this so a read can never be taken
        // before the combinator chain is complete.
        public Priority Specificity
        {
            get
            {
                if (_specificity is null)
                {
                    var sum = new Priority();
                    var n = _combinators.Count;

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
                var parts = new String[2 * _combinators.Count + 1];

                if (_combinators.Count > 0)
                {
                    var l = 0;
                    var n = _combinators.Count - 1;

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

        public Int32 Length => _combinators.Count;

        /// <summary>
        /// Gets if any part of the selector contains a :has().
        /// </summary>
        public Boolean ContainsHas
        {
            get;
            private set;
        }

        public Boolean IsReady
        {
            get;
            private set;
        }

        #endregion

        #region Methods

        public void Accept(ISelectorVisitor visitor)
        {
            var selectors = _combinators.Select(m => m.Selector);
            var symbols = _combinators.Take(_combinators.Count - 1).Select(m => m.Delimiter!);
            visitor.Combinator(selectors, symbols);
        }

        public Boolean Match(IElement element, IElement? scope)
        {
            var last = _combinators.Count - 1;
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

        public void ConcludeSelector(ISelector selector)
        {
            if (!IsReady)
            {
                _combinators.Add(new CombinatorSelector
                {
                    Selector = selector,
                    Kind = CssCombinatorKind.None,
                    Delimiter = null,
                    ContainsHas = HasSelector.IsContainedIn(selector),
                });
                IsReady = true;
                _specificity = null;

                for (var i = 0; i < _combinators.Count; i++)
                {
                    if (_combinators[i].ContainsHas)
                    {
                        ContainsHas = true;
                        break;
                    }
                }
            }
        }

        public void AppendSelector(ISelector selector, CssCombinator combinator)
        {
            if (!IsReady)
            {
                var changed = combinator.Change(selector);
                _combinators.Add(new CombinatorSelector
                {
                    Selector = changed,
                    Kind = combinator.Kind,
                    Delimiter = combinator.Delimiter,
                    ContainsHas = HasSelector.IsContainedIn(changed),
                });
                _specificity = null;
            }
        }

        #endregion

        #region Helpers

        private Boolean MatchCascade(Int32 startPos, IElement element, IElement? scope)
        {
            if (startPos == 0)
            {
                return MatchSingleCascade(element, scope);
            }

            var cursors = ArrayPool<CombinatorCursor>.Shared.Rent(startPos + 1);
            var minPos = startPos;

            try
            {
                cursors[startPos] = new CombinatorCursor(_combinators[startPos].Kind, element);
                var pos = startPos;
                var returning = false;

                while (true)
                {
                    var combinatorSelector = _combinators[pos];

                    if (returning)
                    {
                        if (!combinatorSelector.ContainsHas || combinatorSelector.Selector.Match(cursors[pos].Current, scope))
                        {
                            if (pos == startPos)
                            {
                                return true;
                            }

                            pos++;
                            continue;
                        }

                        returning = false;
                    }

                    if (!cursors[pos].MoveNext())
                    {
                        if (pos == startPos)
                        {
                            return false;
                        }

                        pos++;
                        continue;
                    }

                    var newElement = cursors[pos].Current;

                    // the shadow host is featureless within its shadow tree: only :host selectors match it,
                    // and nothing beyond it can be reached (except by :host-context)
                    if (cursors[pos].IsShadowHost && (pos != 0 || !combinatorSelector.Selector.Text.StartsWith(":host", StringComparison.OrdinalIgnoreCase)))
                    {
                        continue;
                    }

                    if (combinatorSelector.ContainsHas)
                    {
                        if (pos == 0)
                        {
                            if (combinatorSelector.Selector.Match(newElement, scope))
                            {
                                returning = true;
                                pos++;
                            }
                        }
                        else
                        {
                            pos--;

                            if (pos < minPos)
                            {
                                minPos = pos;
                            }

                            cursors[pos] = new CombinatorCursor(_combinators[pos].Kind, newElement);
                        }
                    }
                    else if (combinatorSelector.Selector.Match(newElement, scope))
                    {
                        if (pos == 0)
                        {
                            if (!ContainsHas)
                            {
                                return true;
                            }

                            returning = true;
                            pos++;
                        }
                        else
                        {
                            pos--;

                            if (pos < minPos)
                            {
                                minPos = pos;
                            }

                            cursors[pos] = new CombinatorCursor(_combinators[pos].Kind, newElement);
                        }
                    }
                }
            }
            finally
            {
                Array.Clear(cursors, minPos, startPos - minPos + 1);
                ArrayPool<CombinatorCursor>.Shared.Return(cursors, clearArray: false);
            }
        }

        private Boolean MatchSingleCascade(IElement element, IElement? scope)
        {
            var combinatorSelector = _combinators[0];
            var cursor = new CombinatorCursor(combinatorSelector.Kind, element);

            while (cursor.MoveNext())
            {
                // the shadow host is featureless within its shadow tree: only :host selectors match it,
                // and nothing beyond it can be reached (except by :host-context)
                if (cursor.IsShadowHost && !combinatorSelector.Selector.Text.StartsWith(":host", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (combinatorSelector.Selector.Match(cursor.Current, scope))
                {
                    return true;
                }
            }

            return false;
        }

        #endregion

        #region Nested Structure

        private struct CombinatorSelector
        {
            public String? Delimiter;
            public CssCombinatorKind Kind;
            public ISelector Selector;
            public Boolean ContainsHas;
        }

        #endregion
    }
}
