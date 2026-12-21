namespace AngleSharp.Css.Dom
{
    using System;
    using System.Collections;
    using System.Collections.Generic;

    /// <summary>
    /// A list of selectors, which is the basis for CompoundSelector and
    /// SelectorGroup.
    /// </summary>
    abstract class Selectors : IEnumerable<ISelector>
    {
        #region Fields

        // Immutable and exactly as long as the list: CssSelectorConstructor collects the parts
        // in a buffer of its own and hands over the finished array, where a List cost an object
        // and spare capacity for each of the many compound selectors of a style sheet.
        protected readonly ISelector[] _selectors;

        private Priority? _specificity;

        #endregion

        #region ctor

        protected Selectors(ISelector[] selectors)
        {
            _selectors = selectors;
        }

        #endregion

        #region Properties

        // A selector is immutable once parsing has assembled it, so the specificity can be
        // computed once and reused. CssStyleRule.TryMatch reads Specificity on every successful
        // match, once per matched rule per element, which made this the same recomputation
        // repeated across an entire cascade.
        public Priority Specificity => _specificity ??= ComputeSpecificity();

        public String Text => Stringify();

        public Int32 Length => _selectors.Length;

        public ISelector this[Int32 index] => _selectors[index];

        #endregion

        #region Methods

        protected abstract Priority ComputeSpecificity();

        protected abstract String Stringify();

        #endregion

        #region IEnumerable implementation

        public IEnumerator<ISelector> GetEnumerator() => ((IEnumerable<ISelector>)_selectors).GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        #endregion
    }
}
