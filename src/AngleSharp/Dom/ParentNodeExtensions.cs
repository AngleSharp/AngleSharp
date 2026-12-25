namespace AngleSharp.Dom
{
    using AngleSharp.Attributes;
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// Useful methods for parent node objects.
    /// </summary>
    [DomExposed("Element")]
    [DomExposed("Document")]
    [DomExposed("DocumentFragment")]
    [DomExposed("ShadowRoot")]
    public static class ParentNodeExtensions
    {
        /// <summary>
        /// Runs the mutation macro as defined in 5.2.2 Mutation methods
        /// of http://www.w3.org/TR/domcore/.
        /// </summary>
        /// <param name="parent">The parent, which invokes the algorithm.</param>
        /// <param name="nodes">The nodes array to add.</param>
        /// <returns>A (single) node.</returns>
        internal static INode MutationMacro(this INode parent, INode[] nodes)
        {
            if (nodes.Length > 1)
            {
                // a document is its own owner here, as its Owner is null
                var document = (parent as IDocument) ?? parent.Owner!;
                var node = document.CreateDocumentFragment();

                for (var i = 0; i < nodes.Length; i++)
                {
                    node.AppendChild(nodes[i]);
                }

                return node;
            }

            return nodes[0];
        }

        /// <summary>
        /// Prepends nodes to the parent node.
        /// </summary>
        /// <param name="parent">The parent, where to prepend to.</param>
        /// <param name="nodes">The nodes to prepend.</param>
        public static void PrependNodes(this INode parent, params INode[] nodes)
        {
            if (nodes.Length > 0)
            {
                var node = parent.MutationMacro(nodes);
                parent.PreInsert(node, parent.FirstChild);
            }
        }

        /// <summary>
        /// Appends nodes to parent node.
        /// </summary>
        /// <param name="parent">The parent, where to append to.</param>
        /// <param name="nodes">The nodes to append.</param>
        public static void AppendNodes(this INode parent, params INode[] nodes)
        {
            if (nodes.Length > 0)
            {
                var node = parent.MutationMacro(nodes);
                parent.PreInsert(node, null);
            }
        }

        /// <summary>
        /// Replaces the children of the parent node with the given nodes.
        /// </summary>
        /// <param name="parent">The parent, whose children are replaced.</param>
        /// <param name="nodes">The nodes to have as children.</param>
        [DomName("replaceChildren")]
        public static void ReplaceChildren(this IParentNode parent, params INode[] nodes) =>
            ((INode)parent).ReplaceNodes(nodes);

        /// <summary>
        /// Replaces the children of the parent node with the given nodes.
        /// </summary>
        /// <param name="parent">The parent, whose children are replaced.</param>
        /// <param name="nodes">The nodes to have as children.</param>
        public static void ReplaceNodes(this INode parent, params INode[] nodes)
        {
            var node = nodes.Length > 0 ? parent.MutationMacro(nodes) : null;

            if (node is not null)
            {
                parent.EnsurePreInsertionValidity(node, null);
            }

            ((Node)parent).ReplaceAll((Node?)node, false);
        }

        /// <summary>
        /// Inserts nodes before the given child.
        /// </summary>
        /// <param name="child">The context object.</param>
        /// <param name="nodes">The nodes to insert before.</param>
        /// <returns>The current element.</returns>
        public static void InsertBefore(this INode child, params INode[] nodes)
        {
            var parent = child.Parent;

            if (parent != null && nodes.Length > 0)
            {
                var node = parent.MutationMacro(nodes);
                parent.PreInsert(node, child);
            }
        }

        /// <summary>
        /// Inserts nodes after the given child.
        /// </summary>
        /// <param name="child">The context object.</param>
        /// <param name="nodes">The nodes to insert after.</param>
        /// <returns>The current element.</returns>
        public static void InsertAfter(this INode child, params INode[] nodes)
        {
            var parent = child.Parent;

            if (parent != null && nodes.Length > 0)
            {
                var node = parent.MutationMacro(nodes);
                parent.PreInsert(node, child.NextSibling);
            }
        }

        /// <summary>
        /// Replaces the given child with the nodes.
        /// </summary>
        /// <param name="child">The context object.</param>
        /// <param name="nodes">The nodes to replace.</param>
        public static void ReplaceWith(this INode child, params INode[] nodes)
        {
            var parent = child.Parent;

            if (parent != null)
            {
                if (nodes.Length != 0)
                {
                    var node = parent.MutationMacro(nodes);
                    parent.ReplaceChild(node, child);
                }
                else
                {
                    parent.RemoveChild(child);
                }
            }
        }

        /// <summary>
        /// Removes the child from its parent.
        /// </summary>
        /// <param name="child">The context object.</param>
        public static void RemoveFromParent(this INode child)
        {
            child.Parent?.PreRemove(child);
        }

        /// <summary>
        /// Inserts a node as the last child node of this element.
        /// </summary>
        /// <typeparam name="TElement">The type of element to add.</typeparam>
        /// <param name="parent">The parent of the node to add.</param>
        /// <param name="element">The element to be appended.</param>
        /// <returns>The appended element.</returns>
        public static TElement AppendElement<TElement>(this INode parent, TElement element)
            where TElement : class, IElement
        {
            if (parent is null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            return (TElement)parent.AppendChild(element);
        }

        /// <summary>
        /// Inserts the newElement immediately before the referenceElement.
        /// </summary>
        /// <typeparam name="TElement">The type of element to add.</typeparam>
        /// <param name="parent">The parent of the node to add.</param>
        /// <param name="newElement">The node to be inserted.</param>
        /// <param name="referenceElement">
        /// The existing child element that will succeed the new element.
        /// </param>
        /// <returns>The inserted element.</returns>
        public static TElement InsertElement<TElement>(this INode parent, TElement newElement, INode referenceElement)
            where TElement : class, IElement
        {
            if (parent is null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            return (TElement)parent.InsertBefore(newElement, referenceElement);
        }

        /// <summary>
        /// Removes a child node from the current element, which must be a
        /// child of the current node.
        /// </summary>
        /// <typeparam name="TElement">The type of element.</typeparam>
        /// <param name="parent">The parent of the node to remove.</param>
        /// <param name="element">The element to be removed.</param>
        /// <returns>The removed element.</returns>
        public static TElement RemoveElement<TElement>(this INode parent, TElement element)
            where TElement : class, IElement
        {
            if (parent is null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            return (TElement)parent.RemoveChild(element);
        }

        /// <summary>
        /// Returns the first element matching the selectors with the provided
        /// type, or null.
        /// </summary>
        /// <typeparam name="TElement">The type to look for.</typeparam>
        /// <param name="parent">The parent of the nodes to gather.</param>
        /// <param name="selectors">The group of selectors to use.</param>
        /// <returns>The element, if there is any.</returns>
        public static TElement? QuerySelector<TElement>(this IParentNode parent, String selectors)
            where TElement : class, IElement
        {
            if (parent is null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            if (selectors is null)
            {
                throw new ArgumentNullException(nameof(selectors));
            }

            return parent.QuerySelector(selectors) as TElement;
        }

        /// <summary>
        /// Returns a list of elements matching the selectors with the
        /// provided type.
        /// </summary>
        /// <typeparam name="TElement">The type to look for.</typeparam>
        /// <param name="parent">The parent of the nodes to gather.</param>
        /// <param name="selectors">The group of selectors to use.</param>
        /// <returns>An enumeration with the elements.</returns>
        public static IEnumerable<TElement> QuerySelectorAll<TElement>(this IParentNode parent, String selectors)
            where TElement : IElement
        {
            if (parent is null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            if (selectors is null)
            {
                throw new ArgumentNullException(nameof(selectors));
            }

            return parent.QuerySelectorAll(selectors).OfType<TElement>();
        }

        /// <summary>
        /// Gets the descendant nodes of the given parent.
        /// </summary>
        /// <typeparam name="TNode">The type of nodes to obtain.</typeparam>
        /// <param name="parent">The parent of the nodes to gather.</param>
        /// <returns>The descendant nodes.</returns>
        [Obsolete("Use Descendants")]
        public static IEnumerable<TNode> Descendents<TNode>(this INode parent)
        {
            return parent.Descendants<TNode>();
        }

        /// <summary>
        /// Gets the descendant nodes of the given parent.
        /// </summary>
        /// <typeparam name="TNode">The type of nodes to obtain.</typeparam>
        /// <param name="parent">The parent of the nodes to gather.</param>
        /// <returns>The descendant nodes.</returns>
        public static IEnumerable<TNode> Descendants<TNode>(this INode parent)
        {
            return parent.Descendants().OfType<TNode>();
        }

        /// <summary>
        /// Gets the descendant nodes of the given parent.
        /// </summary>
        /// <param name="parent">The parent of the nodes to gather.</param>
        /// <returns>The descendant nodes.</returns>
        [Obsolete("Use Descendants")]
        public static IEnumerable<INode> Descendents(this INode parent)
        {
            return parent.Descendants();
        }

        /// <summary>
        /// Gets the descendant nodes of the given parent.
        /// </summary>
        /// <param name="parent">The parent of the nodes to gather.</param>
        /// <returns>The descendant nodes.</returns>
        public static IEnumerable<INode> Descendants(this INode parent)
        {
            if (parent is null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            return parent.GetDescendants();
        }

        /// <summary>
        /// Gets the descendant nodes including itself of the given parent.
        /// </summary>
        /// <typeparam name="TNode">The type of nodes to obtain.</typeparam>
        /// <param name="parent">The parent of the nodes to gather.</param>
        /// <returns>The descendant nodes including itself.</returns>
        [Obsolete("Use DescendantsAndSelf")]
        public static IEnumerable<TNode> DescendentsAndSelf<TNode>(this INode parent)
        {
            return parent.DescendantsAndSelf<TNode>();
        }

        /// <summary>
        /// Gets the descendant nodes including itself of the given parent.
        /// </summary>
        /// <typeparam name="TNode">The type of nodes to obtain.</typeparam>
        /// <param name="parent">The parent of the nodes to gather.</param>
        /// <returns>The descendant nodes including itself.</returns>
        public static IEnumerable<TNode> DescendantsAndSelf<TNode>(this INode parent)
        {
            return parent.DescendantsAndSelf().OfType<TNode>();
        }

        /// <summary>
        /// Gets the descendant nodes including itself of the given parent.
        /// </summary>
        /// <param name="parent">The parent of the nodes to gather.</param>
        /// <returns>The descendant nodes including itself.</returns>
        [Obsolete("Use DescendantsAndSelf")]
        public static IEnumerable<INode> DescendentsAndSelf(this INode parent)
        {
            return parent.DescendantsAndSelf();
        }

        /// <summary>
        /// Gets the descendant nodes including itself of the given parent.
        /// </summary>
        /// <param name="parent">The parent of the nodes to gather.</param>
        /// <returns>The descendant nodes including itself.</returns>
        public static IEnumerable<INode> DescendantsAndSelf(this INode parent)
        {
            if (parent is null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            return parent.GetDescendantsAndSelf();
        }

        /// <summary>
        /// Gets the ancestor nodes of the given child.
        /// </summary>
        /// <typeparam name="TNode">The type of nodes to obtain.</typeparam>
        /// <param name="child">The child of the nodes to gather.</param>
        /// <returns>The ancestor nodes.</returns>
        public static IEnumerable<TNode> Ancestors<TNode>(this INode child)
        {
            return child.Ancestors().OfType<TNode>();
        }

        /// <summary>
        /// Gets the ancestor nodes of the given child.
        /// </summary>
        /// <param name="child">The child of the nodes to gather.</param>
        /// <returns>The ancestor nodes.</returns>
        public static IEnumerable<INode> Ancestors(this INode child)
        {
            if (child is null)
            {
                throw new ArgumentNullException(nameof(child));
            }

            return child.GetAncestors();
        }
    }
}
