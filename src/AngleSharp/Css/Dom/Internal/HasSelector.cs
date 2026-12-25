namespace AngleSharp.Css.Dom
{
    using AngleSharp.Css.Parser;
    using AngleSharp.Dom;
    using AngleSharp.Text;
    using System;
    using System.Buffers;
    using System.Collections.Generic;

    /// <summary>
    /// Represents the :has() pseudo-class, which matches an element if its
    /// argument matches an element relative to it.
    /// </summary>
    /// <remarks>
    /// Matching walks the part of the tree the argument can reach rather than
    /// a fixed region: a relative selector anchored at :scope only reaches
    /// rightwards from the anchor, so <c>:has(&gt; a)</c> only needs the
    /// children and <c>:has(+ a)</c> only the following siblings, instead of
    /// the whole subtree of the parent.
    /// </remarks>
    sealed class HasSelector : ISelector
    {
        #region Fields

        private const Int32 Unbounded = Int32.MaxValue;
        private const Int32 InitialDepth = 16;

        private static readonly String HasPrefix = PseudoClassNames.Has + "(";
        private static readonly String HasNeedle = PseudoClassNames.Separator + HasPrefix;
        private static readonly String ScopeNeedle = PseudoClassNames.Separator + PseudoClassNames.Scope;

        private readonly ISelector _selector;
        // What is matched, which is the argument with each branch that is not relative to :scope
        // made so where that matters; the argument itself is what serializes and counts
        private readonly ISelector _matcher;
        // Built on first read, as for PseudoClassSelector
        private String? _code;
        private readonly HasReach _reach;
        private readonly Int32 _maxDepth;
        private readonly Boolean _nextSiblingOnly;

        #endregion

        #region ctor

        private HasSelector(ISelector selector, ISelector matcher, Priority specificity, Boolean anchored)
        {
            _selector = selector;
            _matcher = matcher;
            Specificity = specificity;
            _maxDepth = Unbounded;

            if (!anchored)
            {
                _reach = HasReach.Descendants;
            }
            else if (!TryGetRelativeReach(matcher, out _reach, out _maxDepth, out _nextSiblingOnly))
            {
                _reach = HasReach.ParentSubtree;
                _maxDepth = Unbounded;
            }
        }

        /// <summary>
        /// Creates the :has() of the given argument, made of the given branches.
        /// </summary>
        internal static HasSelector Create(ISelector selector, List<ISelector> branches, Priority specificity)
        {
            var anchored = false;

            for (var i = 0; i < branches.Count && !anchored; i++)
            {
                anchored = branches[i] is ComplexSelector || ContainsScope(branches[i]);
            }

            // A compound alone is matched against the descendants as it is, the cheapest way.
            if (!anchored)
            {
                return new HasSelector(selector, selector, specificity, anchored: false);
            }

            // Every other branch is relative to the anchor: "span p" means ":scope span p", whose
            // span must not be found above the anchor, and in a list next to a sibling branch a
            // compound must still only be found below it.
            var matchers = new ISelector[branches.Count];

            for (var i = 0; i < matchers.Length; i++)
            {
                matchers[i] = Anchor(branches[i]);
            }

            var matcher = matchers.Length == 1 ? matchers[0] : new ListSelector(matchers);
            return new HasSelector(selector, matcher, specificity, anchored: true);
        }

        private static ISelector Anchor(ISelector branch)
        {
            if (ContainsScope(branch))
            {
                return branch;
            }

            return branch is ComplexSelector complex
                ? complex.WithLeadingScope()
                : new ComplexSelector(
                [
                    ComplexSelector.CombinatorSelector.Create(ScopePseudoClassSelector.Instance, CssCombinator.Descendant),
                    ComplexSelector.CombinatorSelector.CreateLast(branch),
                ]);
        }

        #endregion

        #region Properties

        public Priority Specificity { get; }

        public String Text => PseudoClassNames.Separator + Code;

        private String Code => _code ??= PseudoClassNames.Has.CssFunction(_selector.Text);

        #endregion

        #region Methods

        public void Accept(ISelectorVisitor visitor) => visitor.PseudoClass(Code);

        public Boolean Match(IElement element, IElement? scope)
        {
            if (element is not Element el)
            {
                return MatchFallback(element);
            }

            switch (_reach)
            {
                case HasReach.Descendants:
                    return el.HasChildNodes && MatchSubtree(el, el, _maxDepth, includeRoot: false);
                case HasReach.FollowingSiblings:
                    return MatchFollowingSiblings(el);
                default:
                    return MatchParentSubtree(el);
            }
        }

        /// <summary>
        /// Checks if the given selector contains a :has() anywhere, which makes
        /// matching it potentially as costly as walking a subtree.
        /// </summary>
        internal static Boolean IsContainedIn(ISelector selector) => Contains(selector, Probe.Has);

        /// <summary>
        /// Checks if the given selector mentions :scope anywhere.
        /// </summary>
        internal static Boolean ContainsScope(ISelector selector) => Contains(selector, Probe.Scope);

        #endregion

        #region Helpers

        // Both questions used to be answered by searching the serialization, which built the text
        // of every pseudo-class (and of the whole argument of an :is() or :not()) while the
        // selector was still being parsed. The selectors core knows are walked instead; only a
        // type a plugin brings is still asked for its text.
        private static Boolean Contains(ISelector selector, Probe probe) => selector switch
        {
            HasSelector has => probe == Probe.Has || Contains(has._selector, probe),
            ScopePseudoClassSelector => probe == Probe.Scope,
            ComplexSelector complex => probe == Probe.Has ? complex.ContainsHas : AnyContains(complex, probe),
            ArgumentPseudoClassSelector argument => probe == Probe.Has ? argument.ContainsHas : Contains(argument.Argument, probe),
            Selectors selectors => AnyContains(selectors, probe),
            ChildSelector child => Contains(child.Kind, probe),
            PseudoClassSelector pseudoClass => pseudoClass.Argument is { } argument
                ? Contains(argument, probe)
                : CodeContains(pseudoClass.Code, probe),
            TypeSelector or ClassSelector or IdSelector or AllSelector or BaseAttrSelector or NamespaceSelector or
                NestedSelector or PseudoElementSelector or PartPseudoElementSelector => false,
            _ => selector.Text.IndexOf(probe == Probe.Has ? HasNeedle : ScopeNeedle, StringComparison.OrdinalIgnoreCase) >= 0,
        };

        private static Boolean AnyContains(Selectors selectors, Probe probe)
        {
            for (var i = 0; i < selectors.Length; i++)
            {
                if (Contains(selectors[i], probe))
                {
                    return true;
                }
            }

            return false;
        }

        private static Boolean AnyContains(ComplexSelector complex, Probe probe)
        {
            for (var i = 0; i < complex.Length; i++)
            {
                if (Contains(complex.GetSelector(i), probe))
                {
                    return true;
                }
            }

            return false;
        }

        // The code of a pseudo-class is its text without the leading colon
        private static Boolean CodeContains(String code, Probe probe)
        {
            var prefix = probe == Probe.Has ? HasPrefix : PseudoClassNames.Scope;
            var needle = probe == Probe.Has ? HasNeedle : ScopeNeedle;
            return code.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || code.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // A relative selector (":scope" followed by combinators that only go down or
        // forward) cannot reach anything outside the anchor's subtree or the subtrees of
        // its following siblings. Every other shape keeps the full parent subtree walk.
        private static Boolean TryGetRelativeReach(ISelector selector, out HasReach reach, out Int32 maxDepth, out Boolean nextSiblingOnly)
        {
            reach = HasReach.ParentSubtree;
            maxDepth = Unbounded;
            nextSiblingOnly = false;

            if (selector is not ComplexSelector complex || complex.Length < 2 || !IsScope(complex.GetSelector(0)))
            {
                return false;
            }

            var depth = 0;
            var unbounded = false;
            var last = complex.Length - 1;

            for (var i = 1; i <= last; i++)
            {
                if (ContainsScope(complex.GetSelector(i)))
                {
                    return false;
                }
            }

            for (var i = 0; i < last; i++)
            {
                switch (complex.GetKind(i))
                {
                    case CssCombinatorKind.Child:
                        depth++;
                        break;
                    case CssCombinatorKind.Descendant:
                        unbounded = true;
                        break;
                    case CssCombinatorKind.AdjacentSibling:
                    case CssCombinatorKind.Sibling:
                        break;
                    default:
                        return false;
                }
            }

            var first = complex.GetKind(0);

            if (first == CssCombinatorKind.Child || first == CssCombinatorKind.Descendant)
            {
                reach = HasReach.Descendants;
                maxDepth = unbounded ? Unbounded : depth;
            }
            else
            {
                reach = HasReach.FollowingSiblings;
                maxDepth = unbounded ? Unbounded : depth;
                nextSiblingOnly = last == 1 && first == CssCombinatorKind.AdjacentSibling;
            }

            return true;
        }

        private static Boolean IsScope(ISelector selector) => selector switch
        {
            ScopePseudoClassSelector => true,
            PseudoClassSelector pseudoClass => pseudoClass.Argument is null && pseudoClass.Code.Equals(PseudoClassNames.Scope, StringComparison.OrdinalIgnoreCase),
            // Only a lone pseudo-class serializes to ":scope"
            HasSelector or ComplexSelector or ArgumentPseudoClassSelector or Selectors or ChildSelector or TypeSelector or
                ClassSelector or IdSelector or AllSelector or BaseAttrSelector or NamespaceSelector or NestedSelector or
                PseudoElementSelector or PartPseudoElementSelector => false,
            _ => selector.Text.Equals(ScopeNeedle, StringComparison.OrdinalIgnoreCase),
        };

        private Boolean MatchSubtree(Element root, Element anchor, Int32 maxDepth, Boolean includeRoot)
        {
            var indices = maxDepth > 0 ? ArrayPool<Int32>.Shared.Rent(InitialDepth) : null;

            try
            {
                var walker = new ElementTreeEnumerator(root, maxDepth, indices);

                if (!includeRoot)
                {
                    walker.MoveNext();
                }

                while (walker.MoveNext())
                {
                    if (_matcher.Match(walker.Current, anchor))
                    {
                        return true;
                    }
                }

                return false;
            }
            finally
            {
                // Growing the stack replaces the array; the rented one is ours to return either way.
                if (indices is not null)
                {
                    ArrayPool<Int32>.Shared.Return(indices);
                }
            }
        }

        private Boolean MatchFollowingSiblings(Element element)
        {
            if (element.Parent is not Node parent)
            {
                return false;
            }

            var children = parent.ChildNodes;
            var n = children.Length;
            var i = 0;

            while (i < n && !Object.ReferenceEquals(children[i], element))
            {
                i++;
            }

            for (i++; i < n; i++)
            {
                if (children[i] is Element sibling)
                {
                    if (MatchSubtree(sibling, element, _maxDepth, includeRoot: true))
                    {
                        return true;
                    }

                    if (_nextSiblingOnly)
                    {
                        break;
                    }
                }
            }

            return false;
        }

        private Boolean MatchParentSubtree(Element element)
        {
            if (element.Parent is not Element parent)
            {
                return false;
            }

            var children = parent.ChildNodes;

            for (var i = 0; i < children.Length; i++)
            {
                if (children[i] is Element child && MatchSubtree(child, element, Unbounded, includeRoot: true))
                {
                    return true;
                }
            }

            return false;
        }

        private Boolean MatchFallback(IElement element)
        {
            var elements = _reach == HasReach.Descendants ? element.Children : element.ParentElement?.Children;
            return elements is not null && _matcher.MatchAny(elements, element) is not null;
        }

        #endregion

        #region Nested

        private enum Probe : Byte
        {
            Has,
            Scope,
        }

        private enum HasReach : Byte
        {
            /// <summary>
            /// The descendants of the anchor.
            /// </summary>
            Descendants,
            /// <summary>
            /// The following siblings of the anchor and their descendants.
            /// </summary>
            FollowingSiblings,
            /// <summary>
            /// The anchor's siblings (including itself) and all their descendants.
            /// </summary>
            ParentSubtree,
        }

        #endregion
    }
}
