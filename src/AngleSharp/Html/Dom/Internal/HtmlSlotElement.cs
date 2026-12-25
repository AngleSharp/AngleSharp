namespace AngleSharp.Html.Dom
{
    using AngleSharp.Dom;
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Represents an HTML slot element.
    /// </summary>
    sealed class HtmlSlotElement : HtmlElement, IHtmlSlotElement
    {
        #region ctor

        public HtmlSlotElement(Document owner, String? prefix = null)
            : base(owner, TagNames.Slot, prefix)
        {
        }

        #endregion

        #region Properties

        public String? Name
        {
            get => this.GetOwnAttribute(AttributeNames.Name) ?? String.Empty;
            set => this.SetOwnAttribute(AttributeNames.Name, value);
        }

        #endregion

        #region Methods

        public IEnumerable<INode> GetDistributedNodes()
        {
            var list = new List<INode>();
            // Slots may be assigned to one another any number of levels deep
            var pending = new Stack<INode>();
            pending.Push(this);

            while (pending.Count > 0)
            {
                var node = pending.Pop();

                if (node is HtmlSlotElement slot)
                {
                    PushAssigned(slot, pending);
                }
                else
                {
                    list.Add(node);
                }
            }

            return list;
        }

        #endregion

        #region Helpers

        private static void PushAssigned(HtmlSlotElement slot, Stack<INode> pending)
        {
            var nodes = slot.GetAncestor<IShadowRoot>()?.Host.ChildNodes;

            if (nodes is not null)
            {
                for (var i = nodes.Length - 1; i >= 0; i--)
                {
                    if (Object.ReferenceEquals(GetAssignedSlot(nodes[i]), slot))
                    {
                        pending.Push(nodes[i]);
                    }
                }
            }
        }

        private static IElement? GetAssignedSlot(INode node)
        {
            return node.NodeType switch
            {
                NodeType.Text    => ((IText)node).AssignedSlot,
                NodeType.Element => ((IElement)node).AssignedSlot,
                _                => default(IElement)
            };
        }

        #endregion
    }
}
