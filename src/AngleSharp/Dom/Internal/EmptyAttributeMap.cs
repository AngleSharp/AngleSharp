namespace AngleSharp.Dom
{
    using AngleSharp.Common;
    using AngleSharp.Html.Construction;
    using System;
    using System.Collections;
    using System.Collections.Generic;

    /// <summary>
    /// The attributes of an element that has never had one, for the readers that must not
    /// create the element's own map just to find it empty. Never handed out as an element's
    /// attributes: those are created on first access, see Element.Attributes.
    /// </summary>
    sealed class EmptyAttributeMap : INamedNodeMap, IConstructableNamedNodeMap
    {
        public static readonly EmptyAttributeMap Instance = new();

        private EmptyAttributeMap()
        {
        }

        public IAttr? this[Int32 index] => null;

        public IAttr? this[String name] => null;

        public Int32 Length => 0;

        public IAttr? GetNamedItem(String name) => null;

        public IAttr? GetNamedItem(String? namespaceUri, String localName) => null;

        public IAttr? SetNamedItem(IAttr item) => throw new InvalidOperationException();

        public IAttr? SetNamedItemWithNamespaceUri(IAttr item) => throw new InvalidOperationException();

        public IAttr RemoveNamedItem(String name) => throw new DomException(DomError.NotFound);

        public IAttr RemoveNamedItem(String? namespaceUri, String localName) => throw new DomException(DomError.NotFound);

        public IEnumerator<IAttr> GetEnumerator() => ((IEnumerable<IAttr>)Array.Empty<IAttr>()).GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        IConstructableAttr? IConstructableNamedNodeMap.this[StringOrMemory name] => null;

        // As NamedNodeMap answers it: any other empty map has the same attributes
        Boolean IConstructableNamedNodeMap.SameAs(IConstructableNamedNodeMap? attributes) => attributes is not null && attributes.Length == 0;
    }
}
