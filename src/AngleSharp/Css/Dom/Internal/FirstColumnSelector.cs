namespace AngleSharp.Css.Dom
{
    using AngleSharp.Dom;
    using AngleSharp.Html.Dom;
    using System;

    /// <summary>
    /// The nth-column selector.
    /// </summary>
    sealed class FirstColumnSelector : ChildSelector, ISelector
    {
        public FirstColumnSelector(Int32 step, Int32 offset, ISelector kind)
            : base(PseudoClassNames.NthColumn, step, offset, kind)
        {
        }

        public Boolean Match(IElement element, IElement? scope)
        {
            var parent = element.ParentElement;

            if (parent != null)
            {
                // remove interface dispatch overhead
                if (parent.ChildNodes is NodeList nodeList)
                {
                    return DoMatch(new ConcreteNodeListAccessor(nodeList), element);
                }

                return DoMatch(new InterfaceNodeListAccessor(parent.ChildNodes), element);
            }

            return false;
        }

        private Boolean DoMatch<T>(T nodes, IElement element) where T : INodeListAccessor
        {
            var k = 0;
            var length = nodes.Length;

            for (var i = 0; i < length; i++)
            {
                if (nodes[i] is IHtmlTableCellElement child)
                {
                    var span = child.ColumnSpan;
                    k += span;

                    if (child == element)
                    {
                        for (var index = 0; index < span; index++)
                        {
                            if (IsPosition(k - index))
                            {
                                return true;
                            }
                        }

                        return false;
                    }
                }
            }

            return false;
        }
    }
}