namespace AngleSharp.Css.Dom
{
    using AngleSharp.Dom;
    using AngleSharp.Text;
    using System;

    /// <summary>
    /// Represents a pseudo-class taking a selector argument that it matches, or with negate
    /// does not match: :not(), :is(), :where() and :matches().
    /// </summary>
    /// <remarks>
    /// A PseudoClassSelector with a predicate did the same, at the cost of a closure and a
    /// delegate per function parsed and a delegate invocation per element matched.
    /// </remarks>
    sealed class ArgumentPseudoClassSelector : ISelector
    {
        private readonly String _name;
        private readonly ISelector _argument;
        private readonly Boolean _negate;
        // Built on first read, as for PseudoClassSelector
        private String? _code;

        public ArgumentPseudoClassSelector(String name, ISelector argument, Priority specificity, Boolean negate)
        {
            _name = name;
            _argument = argument;
            _negate = negate;
            Specificity = specificity;
            ContainsHas = HasSelector.IsContainedIn(argument);
        }

        public Priority Specificity { get; }

        internal ISelector Argument => _argument;

        /// <summary>
        /// Gets if the argument contains a :has(), decided once here so that the functions
        /// enclosing this one do not walk the argument again.
        /// </summary>
        internal Boolean ContainsHas { get; }

        public String Text => PseudoClassNames.Separator + Code;

        private String Code => _code ??= _name.CssFunction(_argument.Text);

        public void Accept(ISelectorVisitor visitor) => visitor.PseudoClass(Code);

        // The argument shares the scoping root of the selector around it (Selectors 4, 3.6.1), so
        // :scope inside :is(), :not() and :where() is the element a query or :has() anchors at.
        public Boolean Match(IElement element, IElement? scope) => _argument.Match(element, scope) != _negate;
    }
}
