namespace AngleSharp.Dom
{
    using AngleSharp.Css.Parser;
    using AngleSharp.Dom.Events;
    using AngleSharp.Text;
    using System;
    using System.Linq;
    using Common;
    using Html.Construction;
    using Html.Parser;
    using Html.Parser.Tokens.Struct;
    using System.Runtime.CompilerServices;
    using System.Threading;

    /// <summary>
    /// Represents an element node.
    /// </summary>
    public abstract class Element : Node, IElement, IConstructableElement
    {
        #region Fields

        // Created on first need: most elements of a real page carry no attribute at all, and a
        // map is an object per element that the tree keeps alive.
        private NamedNodeMap? _attributes;
        private readonly String _name;
        private readonly String _namespace;
        private readonly String? _prefix;
        private readonly String _localName;
        private ChildElementCollection? _elements;
        private TokenList? _classList;
        private IShadowRoot? _shadowRoot;

        #endregion

        #region ctor

        /// <inheritdoc />
        public Element(Document owner, String localName, String? prefix, String? namespaceUri, NodeFlags flags = NodeFlags.None)
            : this(owner, prefix != null ? String.Concat(prefix, ":", localName) : localName, localName, prefix, namespaceUri!, flags)
        {
        }

        /// <inheritdoc />
        public Element(Document owner, String name, String localName, String? prefix, String namespaceUri, NodeFlags flags = NodeFlags.None)
            : base(owner, NodeType.Element, flags)
        {
            _name = name ?? String.Empty;
            _localName = localName;
            _prefix = prefix;
            _namespace = namespaceUri;
        }

        #endregion

        #region Internal Properties

        internal IBrowsingContext Context => Owner?.Context!;

        /// <summary>
        /// Gets the attributes, creating the map if the element has none yet. Readers that only
        /// look use <see cref="ExistingAttributes"/> or <see cref="ElementExtensions.PeekAttributes"/> instead.
        /// </summary>
        internal NamedNodeMap Attributes => _attributes ?? CreateAttributes();

        /// <summary>
        /// Gets the attributes if the element has ever had one, otherwise null.
        /// </summary>
        internal NamedNodeMap? ExistingAttributes => _attributes;

        // A parsed document is read from several threads at once, and the first write to an
        // element without attributes can race a reader asking for the map: all must get one.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private NamedNodeMap CreateAttributes()
        {
            var created = new NamedNodeMap(this);
            return Interlocked.CompareExchange(ref _attributes, created, null) ?? created;
        }

        #endregion

        #region Properties

        /// <inheritdoc />
        public IElement? AssignedSlot => ParentElement?.ShadowRoot?.GetAssignedSlot(Slot);

        /// <inheritdoc />
        public String? Slot
        {
            get => this.GetOwnAttribute(AttributeNames.Slot) ?? String.Empty;
            set => this.SetOwnAttribute(AttributeNames.Slot, value);
        }

        /// <inheritdoc />
        public IShadowRoot? ShadowRoot => _shadowRoot;

        /// <inheritdoc />
        public String? Prefix => _prefix;

        /// <inheritdoc />
        public String LocalName => _localName;

        /// <inheritdoc />
        public String? NamespaceUri => _namespace ?? this.GetNamespaceUri();

        /// <inheritdoc />
        public String? GivenNamespaceUri => _namespace;

        /// <inheritdoc />
        public override String TextContent
        {
            get
            {
                var sb = StringBuilderPool.Obtain();
                AppendText(this, sb, 0);
                return sb.ToPool();
            }
            set
            {
                var node = !String.IsNullOrEmpty(value) ? new TextNode(Owner, value) : null;
                ReplaceAll(node, false);
            }
        }

        /// <inheritdoc />
        public ITokenList ClassList
        {
            get
            {
                var classList = Volatile.Read(ref _classList);

                if (classList is null)
                {
                    var list = new TokenList(this.GetOwnAttribute(AttributeNames.Class));
                    list.Changed += value => UpdateAttribute(AttributeNames.Class, value);
                    var current = Interlocked.CompareExchange(ref _classList, list, null);
                    classList = current ?? list;
                }

                return classList;
            }
        }

        /// <inheritdoc />
        public String? ClassName
        {
            get => this.GetOwnAttribute(AttributeNames.Class) ?? String.Empty;
            set => this.SetOwnAttribute(AttributeNames.Class, value);
        }

        /// <inheritdoc />
        public String? Id
        {
            get => this.GetOwnAttribute(AttributeNames.Id) ?? String.Empty;
            set => this.SetOwnAttribute(AttributeNames.Id, value);
        }

        /// <inheritdoc />
        public String TagName => _name;

        /// <inheritdoc />
        public sealed override String NodeName => _name;

        /// <inheritdoc />
        public ISourceReference? SourceReference { get; set; }

        /// <inheritdoc />
        public IElement? PreviousElementSibling
        {
            get
            {
                var parent = Parent;

                if (parent is not null)
                {
                    var children = parent.ChildNodes;

                    // Index answers from the node's hint, so only the gap to the sibling is walked
                    for (var i = children.Index(this) - 1; i >= 0; i--)
                    {
                        var node = children[i];

                        if (node.NodeType == NodeType.Element)
                        {
                            return (Element)node;
                        }
                    }
                }

                return null;
            }
        }

        /// <inheritdoc />
        public IElement? NextElementSibling
        {
            get
            {
                var parent = Parent;

                if (parent is not null)
                {
                    var children = parent.ChildNodes;
                    var n = children.Length;
                    var index = children.Index(this);

                    // As above; a child is always found, so index is never -1 here
                    if (index >= 0)
                    {
                        for (var i = index + 1; i < n; i++)
                        {
                            var node = children[i];

                            if (node.NodeType == NodeType.Element)
                            {
                                return (Element)node;
                            }
                        }
                    }
                }

                return null;
            }
        }

        /// <inheritdoc />
        public Int32 ChildElementCount
        {
            get
            {
                var children = ChildNodes;
                var n = children.Length;
                var count = 0;

                for (var i = 0; i < n; i++)
                {
                    if (children[i].NodeType == NodeType.Element)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <inheritdoc />
        public IHtmlCollection<IElement> Children => _elements ??= new ChildElementCollection(this);

        /// <inheritdoc />
        public IElement? FirstElementChild
        {
            get
            {
                var children = ChildNodes;
                var n = children.Length;

                for (var i = 0; i < n; i++)
                {
                    if (children[i] is IElement child)
                    {
                        return child;
                    }
                }

                return null;
            }
        }

        /// <inheritdoc />
        public IElement? LastElementChild
        {
            get
            {
                var children = ChildNodes;

                for (var i = children.Length - 1; i >= 0; i--)
                {

                    if (children[i] is IElement child)
                    {
                        return child;
                    }
                }

                return null;
            }
        }

        /// <inheritdoc />
        public String InnerHtml
        {
            // what a template holds is its content (HTML 4.12.3)
            get => this is Html.Dom.IHtmlTemplateElement template && !HasChildNodes ? template.Content.ChildNodes.ToHtml() : ChildNodes.ToHtml();
            set
            {
                // a template's content is what is replaced (HTML 8.4.1); replacing the template's
                // own children instead moved the new nodes behind the old content
                if (this is Html.Dom.HtmlTemplateElement template)
                {
                    ((Node)template.Content).ReplaceAll(new DocumentFragment(this, value), false);
                }
                else
                {
                    ReplaceAll(new DocumentFragment(this, value), false);
                }
            }
        }

        /// <inheritdoc />
        public String OuterHtml
        {
            get => this.ToHtml();
            set
            {
                var parentNode = Parent;
                var contextElement = parentNode as Element;

                if (parentNode != null)
                {
                    switch (parentNode.NodeType)
                    {
                        case NodeType.Document:
                            throw new DomException(DomError.NoModificationAllowed);
                        case NodeType.DocumentFragment:
                            // only the parsing takes a body as its context; the replacement
                            // happens in the fragment (or shadow root) that holds this element
                            contextElement = new Html.Dom.HtmlBodyElement(Owner);
                            break;
                    }
                }

                if (parentNode is null || contextElement is null)
                {
                    throw new DomException(DomError.NotSupported);
                }

                parentNode.ReplaceChild(new DocumentFragment(contextElement, value), this);
            }
        }

        INamedNodeMap IElement.Attributes => Attributes;

        /// <inheritdoc />
        public Boolean IsFocused
        {
            get => Object.ReferenceEquals(Owner?.FocusElement, this);
            protected set
            {
                var document = Owner;

                if (document is not null && (value || IsFocused))
                {
                    // Clearing focus only means something for the element that actually holds it -
                    // otherwise this would hand Document.SetFocus(null) regardless of who else may
                    // currently be focused, silently stealing their focus (and firing a spurious
                    // blur on them) whenever an unrelated, never-focused element's own IsFocused is
                    // set to false (e.g. a DoBlur() call on an element that was never focused).
                    // the focus moves (and blur and focus are fired) right away (HTML 6.6.4)
                    document.SetFocus(value ? this : null);
                }

            }
        }

        #endregion

        #region Methods

        /// <summary>
        /// Takes a given string source and parses it into a subtree
        /// using the current element as context.
        /// Follows the fragment parsing strategy for the given namespace.
        /// </summary>
        /// <param name="source">The source to parse into a subtree.</param>
        /// <returns>The documentElement of the new subtree.</returns>
        public abstract IElement ParseSubtree(String source);

        /// <inheritdoc />
        public IShadowRoot AttachShadow(ShadowRootMode mode = ShadowRootMode.Open)
        {
            if (TagNames.AllNoShadowRoot.Contains(_localName))
            {
                throw new DomException(DomError.NotSupported);
            }

            if (ShadowRoot != null)
            {
                throw new DomException(DomError.NotSupported);
            }

            _shadowRoot = new ShadowRoot(this, mode);
            return _shadowRoot;
        }

        /// <inheritdoc />
        public IElement? QuerySelector(String selectors) => ChildNodes.QuerySelector(selectors, this);

        /// <inheritdoc />
        public IHtmlCollection<IElement> QuerySelectorAll(String selectors) => ChildNodes.QuerySelectorAll(selectors, this);

        /// <inheritdoc />
        public IHtmlCollection<IElement> GetElementsByClassName(String classNames) => new LiveHtmlCollection(this, () => ChildNodes.GetElementsByClassName(classNames));

        /// <inheritdoc />
        public IHtmlCollection<IElement> GetElementsByTagName(String tagName) => new LiveHtmlCollection(this, () => ChildNodes.GetElementsByTagName(tagName));

        /// <inheritdoc />
        public IHtmlCollection<IElement> GetElementsByTagNameNS(String? namespaceURI, String tagName) => new LiveHtmlCollection(this, () => ChildNodes.GetElementsByTagName(namespaceURI, tagName));

        /// <inheritdoc />
        public Boolean Matches(String selectorText)
        {
            var parser = Context.GetService<ICssSelectorParser>()!;
            var sg = parser.ParseSelector(selectorText) ?? throw new DomException(DomError.Syntax);
            return sg.Match(this, this);
        }

        /// <inheritdoc />
        public IElement? Closest(String selectorText)
        {
            var parser = Context.GetService<ICssSelectorParser>()!;
            var sg = parser.ParseSelector(selectorText) ?? throw new DomException(DomError.Syntax);
            var node = (IElement)this;

            while (node != null)
            {
                // :scope is the element closest() is called on (DOM 4.9), not each candidate
                if (sg.Match(node, this))
                {
                    return node;
                }
                else
                {
                    node = node.ParentElement;
                }
            }

            return null;
        }

        /// <inheritdoc />
        public Boolean HasAttribute(String name)
        {
            if (_namespace.Is(NamespaceNames.HtmlUri))
            {
                name = name.HtmlLower();
            }

            return _attributes?.GetNamedItem(name) != null;
        }

        /// <inheritdoc />
        public Boolean HasAttribute(StringOrMemory name)
        {
            if (_namespace.Is(NamespaceNames.HtmlUri))
            {
                name = name.HtmlLower();
            }

            return _attributes?.GetNamedItem(name) != null;
        }

        /// <inheritdoc />
        public Boolean HasAttribute(String? namespaceUri, String localName)
        {
            if (String.IsNullOrEmpty(namespaceUri))
            {
                namespaceUri = null;
            }

            return _attributes?.GetNamedItem(namespaceUri, localName) != null;
        }

        /// <inheritdoc />
        public String? GetAttribute(String name)
        {
            if (_namespace.Is(NamespaceNames.HtmlUri))
            {
                name = name.HtmlLower();
            }

            return _attributes?.GetNamedItem(name)?.Value;
        }

        /// <inheritdoc />
        public String? GetAttribute(String? namespaceUri, String localName)
        {
            if (String.IsNullOrEmpty(namespaceUri))
            {
                namespaceUri = null;
            }

            return _attributes?.GetNamedItem(namespaceUri, localName)?.Value;
        }

        /// <inheritdoc />
        public void SetAttribute(String name, String? value)
        {
            if (value != null)
            {
                if (!name.IsXmlName())
                {
                    throw new DomException(DomError.InvalidCharacter);
                }

                if (_namespace.Is(NamespaceNames.HtmlUri))
                {
                    name = name.HtmlLower();
                }

                // https://dom.spec.whatwg.org/#dom-element-setattribute - looked up by qualified
                // name, so setAttribute("xlink:href") changes the namespaced attribute the parser
                // created rather than adding a second one named alike.
                Attributes.SetValue(name, value);
            }
            else
            {
                RemoveAttribute(name);
            }
        }

        /// <inheritdoc />
        public void SetAttribute(String? namespaceUri, String name, String? value)
        {
            if (value != null)
            {
                GetPrefixAndLocalName(name, ref namespaceUri, out var prefix, out var localName);

                // Matched by namespace and local name, never by qualified name, so a namespaced
                // attribute cannot replace a plain one of the same local name.
                Attributes.SetValue(namespaceUri, prefix, localName, value, false);
            }
            else
            {
                RemoveAttribute(namespaceUri, name);
            }
        }

        /// <summary>
        /// Adds an attribute the way the tree builder does: no duplicate check, no attribute
        /// change steps, no mutation record and no advance of the document's mutation version.
        /// Use <see cref="SetAttribute(String, String?)"/> for a mutation of an existing element.
        /// </summary>
        /// <param name="attr">The attribute to add.</param>
        public void AddAttribute(Attr attr)
        {
            var attributes = Attributes;
            attr.Container = attributes;
            attributes.FastAddItem(attr);
        }

        /// <inheritdoc />
        public Boolean RemoveAttribute(String name)
        {
            if (_namespace.Is(NamespaceNames.HtmlUri))
            {
                name = name.HtmlLower();
            }

            return _attributes?.RemoveNamedItemOrDefault(name) != null;
        }

        /// <inheritdoc />
        public Boolean RemoveAttribute(String? namespaceUri, String localName)
        {
            if (String.IsNullOrEmpty(namespaceUri))
            {
                namespaceUri = null;
            }

            return _attributes?.RemoveNamedItemOrDefault(namespaceUri, localName) != null;
        }

        /// <inheritdoc />
        public void Prepend(params INode[] nodes)
        {
            this.PrependNodes(nodes);
        }

        /// <inheritdoc />
        public void Append(params INode[] nodes)
        {
            this.AppendNodes(nodes);
        }

        /// <inheritdoc />
        public void Before(params INode[] nodes) => this.InsertBefore(nodes);

        /// <inheritdoc />
        public void After(params INode[] nodes) => this.InsertAfter(nodes);

        /// <inheritdoc />
        public void Replace(params INode[] nodes) => this.ReplaceWith(nodes);

        /// <inheritdoc />
        public void Remove() => this.RemoveFromParent();

        /// <inheritdoc />
        public void Insert(AdjacentPosition position, String html)
        {
            var useThis = position == AdjacentPosition.AfterBegin || position == AdjacentPosition.BeforeEnd;
            var context = useThis ? this : Parent as Element ?? throw new DomException("The element has no parent.");
            var nodes = new DocumentFragment(context, html);

            switch (position)
            {
                case AdjacentPosition.BeforeBegin:
                    Parent!.InsertBefore(nodes, this);
                    break;

                case AdjacentPosition.AfterEnd:
                    Parent!.InsertChild(Parent.IndexOf(this) + 1, nodes);
                    break;

                case AdjacentPosition.AfterBegin:
                    InsertChild(0, nodes);
                    break;

                case AdjacentPosition.BeforeEnd:
                    AppendChild(nodes);
                    break;
            }
        }

        /// <inheritdoc />
        public override Node Clone(Document owner, Boolean deep)
        {
            var node = new AnyElement(owner, LocalName, _prefix, _namespace, Flags);
            CloneElement(node, owner, deep);
            return node;
        }

        #endregion

        #region Internal Methods

        internal virtual void SetupElement()
        {
            var attrs = _attributes;

            if (attrs is { Length: > 0 })
            {
                var observers = Owner.AttributeObservers;

                // Not through the map's enumerator: that one is an object per element.
                foreach (var attr in attrs.Items)
                {
                    var name = attr.LocalName;
                    var value = attr.Value;

                    foreach (var observer in observers)
                    {
                        observer.NotifyChange(this, name, value);
                    }
                }
            }
        }

        internal void AttributeChanged(String localName, String? namespaceUri, String? oldValue, String? newValue)
        {
            if (namespaceUri is null)
            {
                var observers = Owner.AttributeObservers;

                foreach (var observer in observers)
                {
                    observer.NotifyChange(this, localName, newValue);
                }
            }

            // Building the record is an allocation on every attribute change, and QueueMutation
            // throws it away again when nothing is observing. Asking first is the same behaviour
            // for a fraction of the cost - and this path is now walked by classList as well.
            if (Owner.HasMutationObservers)
            {
                Owner.QueueMutation(MutationRecord.Attributes(
                    target: this,
                    attributeName: localName,
                    attributeNamespace: namespaceUri,
                    previousValue: oldValue));
            }

            CustomElementRegistry.NotifyAttributeChanged(this, localName, oldValue, newValue, namespaceUri);

            if (this is AngleSharp.Html.Dom.HtmlElement htmlElement &&
                namespaceUri is null &&
                newValue is null &&
                String.Equals(localName, AttributeNames.Popover, StringComparison.Ordinal))
            {
                AngleSharp.Html.Dom.HtmlPopoverMemberExtensions.PopoverAttributeChanged(htmlElement);
            }
        }

        // Reads the attribute rather than the value it was handed: Configuration.With prepends, so
        // a host observer runs before this one and may already have written a different value. The
        // delivered value is the one captured when the write started, the attribute is the truth,
        // and a token list that mirrors an attribute has to follow the truth.
        internal void UpdateClassList() => _classList?.Update(this.GetOwnAttribute(AttributeNames.Class));

        #endregion

        #region Helpers

        /// <summary>
        /// Appends the data of every descendant text node, in tree order. Equivalent to
        /// iterating GetDescendants().OfType&lt;IText&gt;(), without the nested iterators.
        /// Recurses for the first levels and continues with an explicit stack below them, so
        /// deeply nested documents cannot overflow the call stack.
        /// </summary>
        private static void AppendText(Node parent, System.Text.StringBuilder sb, Int32 depth)
        {
            if (depth == ChildIndexStack.RecursionLimit)
            {
                AppendTextIteratively(parent, sb);
                return;
            }

            var children = parent.ChildNodes;
            var n = children.Length;

            for (var i = 0; i < n; i++)
            {
                var child = children[i];

                if (child is TextNode text)
                {
                    sb.Append(text.Data);
                }
                else if (child.HasChildNodes)
                {
                    AppendText(child, sb, depth + 1);
                }
            }
        }

        private static void AppendTextIteratively(Node root, System.Text.StringBuilder sb)
        {
            var resume = new ChildIndexStack(stackalloc Int32[ChildIndexStack.InitialDepth]);

            try
            {
                var parent = root;
                var children = parent.ChildNodes;
                var n = children.Length;
                var i = 0;
                var depth = 0;

                while (true)
                {
                    if (i < n)
                    {
                        var child = children[i++];

                        if (child is TextNode text)
                        {
                            sb.Append(text.Data);
                        }
                        else if (child.HasChildNodes)
                        {
                            // After the last child there is nothing to come back to
                            if (i < n)
                            {
                                resume.Push(i, depth);
                            }

                            parent = child;
                            children = parent.ChildNodes;
                            n = children.Length;
                            i = 0;
                            depth++;
                        }
                    }
                    else if (resume.Count > 0)
                    {
                        i = resume.Pop(out var target);

                        for (; depth > target; depth--)
                        {
                            parent = parent.Parent!;
                        }

                        children = parent.ChildNodes;
                        n = children.Length;
                    }
                    else
                    {
                        return;
                    }
                }
            }
            finally
            {
                resume.Dispose();
            }
        }

        /// <summary>
        /// Writes the content attribute an IDL member reflects. This is an ordinary attribute
        /// change: it runs the attribute change steps and queues a mutation record, exactly as
        /// setAttribute does, because DOM requires every attribute change to be observable no
        /// matter which member performed it. The list that raised the change guards its own
        /// re-entry instead of the write suppressing everyone's.
        /// </summary>
        /// <param name="name">The name of the attribute to write.</param>
        /// <param name="value">The serialized value to write.</param>
        protected void UpdateAttribute(String name, String value) => this.SetOwnAttribute(name, value);

        /// <inheritdoc />
        protected sealed override String? LocateNamespace(String prefix) => this.LocateNamespaceFor(prefix);

        /// <inheritdoc />
        protected sealed override String? LocatePrefix(String namespaceUri) => this.LocatePrefixFor(namespaceUri);

        /// <inheritdoc />
        protected void CloneElement(Element element, Document owner, Boolean deep)
        {
            CustomElementRegistry.CopyIsValue(this, element);
            CloneNode(element, owner, deep);

            if (_attributes is { Length: > 0 } attributes)
            {
                var copies = element.Attributes;
                copies.Reserve(attributes.Length);

                foreach (var attribute in attributes.Items)
                {
                    var attr = new Attr(attribute.Prefix, attribute.LocalName, attribute.Value, attribute.NamespaceUri);
                    attr.Container = copies;
                    copies.FastAddItem(attr);
                }
            }

            owner.TrackConstructedElement(element);
            element.SetupElement();

            if (owner.CustomElements is { HasDefinitions: true } registry)
            {
                registry.ElementCloned(element);
            }
        }

        #endregion

        #region Construction

        StringOrMemory IConstructableElement.LocalName => _localName;

        IConstructableNamedNodeMap IConstructableElement.Attributes => (IConstructableNamedNodeMap?)_attributes ?? EmptyAttributeMap.Instance;

        StringOrMemory IConstructableElement.NamespaceUri => NamespaceUri ?? "";

        void IConstructableElement.SetAttribute(String? ns, StringOrMemory name, StringOrMemory value)
        {
            GetPrefixAndLocalName(name.ToString(), ref ns, out var prefix, out var localName);
            Attributes.FastSetItem(ns, prefix, localName, Owner.GetConstructionString(value));
        }

        void IConstructableElement.SetOwnAttribute(StringOrMemory name, StringOrMemory value)
        {
            var localName = Owner.GetConstructionString(name);
            Attributes.FastSetItem(null, null, localName, Owner.GetConstructionString(value));

            if (localName.Is(AttributeNames.Id))
            {
                Owner.TrackConstructedElement(this);
            }
        }

        StringOrMemory IConstructableElement.GetAttribute(StringOrMemory @namespace, StringOrMemory name)
        {
            var result = GetAttribute(@namespace.ToString(), name.ToString());
            return result ?? StringOrMemory.Empty;
        }

        void IConstructableElement.SetAttributes(StructAttributes tagAttributes)
        {
            var count = tagAttributes.Count;

            if (count != 0)
            {
                var container = Attributes;
                var document = Owner;
                container.Reserve(count);

                for (var i = 0; i < count; i++)
                {
                    var attribute = tagAttributes[i];
                    var name = document.GetConstructionString(attribute.Name);
                    var value = document.GetConstructionString(attribute.Value);
                    var item = new Attr(name, value);
                    item.Container = container;
                    container.FastAddItem(item);
                }

                document.TrackConstructedElement(this);
            }
        }

        void IConstructableElement.SetupElement() => SetupElement();

        void IConstructableElement.AddComment(ref StructHtmlToken token) => this.AddComment(ref token);

        IConstructableNode IConstructableElement.ShallowCopy() => Clone(Owner, false);

        StringOrMemory IConstructableElement.Prefix => Prefix ?? StringOrMemory.Empty;

        #endregion
    }
}
