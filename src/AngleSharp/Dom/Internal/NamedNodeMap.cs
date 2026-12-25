namespace AngleSharp.Dom
{
    using AngleSharp.Text;
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Threading;
    using Common;
    using Html.Construction;

    /// <summary>
    /// NamedNodeNap is a key/value pair of nodes that can be accessed by
    /// numeric or string index.
    /// </summary>
    sealed class NamedNodeMap : INamedNodeMap, IConstructableNamedNodeMap
    {
        #region Fields

        /// <summary>
        /// The attributes in order, in the <see cref="_count"/> slots from <see cref="_start"/>.
        /// Every element owns a map, so the storage is the array itself rather than a list
        /// wrapping one: the shared empty array until there is an attribute, and exactly as long
        /// as the tag's attribute list when the tree builder fills it (see <see cref="Reserve"/>).
        /// </summary>
        private Attr[] _items;

        /// <summary>
        /// The free region at the front, as in NodeList: removing the attributes in order takes
        /// the first one each time, which would otherwise shift all the others along. A UInt16
        /// fits in the padding the other fields leave, so a map is no larger for it; past
        /// UInt16.MaxValue the remaining attributes are moved back to the front instead.
        /// </summary>
        private UInt16 _start;

        /// <summary>
        /// Maps each qualified name to its first attribute, once a name lookup found more than
        /// <see cref="IndexThreshold"/> of them; null until then, and whenever it has to be
        /// rebuilt. A name lookup is a scan otherwise, and the tree builder does one for every
        /// attribute it merges onto html or body - repeated start tags piling attributes up
        /// there made that quadratic.
        /// </summary>
        private Dictionary<StringOrMemory, Attr>? _index;

        // A plain reference: the element owns the map, so the two are collected together anyway,
        // and a weak one costs a GC handle and a finalizable object for every element of a tree.
        private readonly Element _owner;
        private Int32 _count;

        /// <summary>
        /// Set once two attributes share a qualified name, which the namespaced setter can
        /// produce.
        /// </summary>
        private Boolean _hasDuplicateNames;

        private const Int32 IndexThreshold = 16;

        #endregion

        #region ctor

        /// <inheritdoc />
        public NamedNodeMap(Element owner)
        {
            _items = [];
            _owner = owner;
        }

        #endregion

        #region Index

        /// <inheritdoc />
        public IAttr? this[String name] => GetNamedItem(name);

        /// <inheritdoc />
        public IAttr? this[Int32 index] => (UInt32)index < (UInt32)_count ? _items[_start + index] : null;

        #endregion

        #region Properties

        /// <inheritdoc />
        public Int32 Length => _count;

        public Element? Owner => _owner;

        /// <summary>
        /// Gets the attributes in order, for the loops that must not allocate an enumerator.
        /// </summary>
        internal ReadOnlySpan<Attr> Items => new(_items, _start, _count);

        #endregion

        #region Internal Methods

        // Construction only: no duplicate check, no attribute change steps, no mutation record and
        // no advance of the document's mutation version - the tree builder reaches this for every
        // attribute of a parsed document. See Element.AddAttribute and SetAttributes; a mutation of
        // an existing element goes through SetNamedItem and NotifyChanged below instead.
        internal void FastAddItem(Attr attr) => Add(attr);

        // Construction only, like the one above, for an attribute that may be there already
        internal void FastSetItem(String? namespaceUri, String? prefix, String localName, String value)
        {
            // Nearly every name is a new one, which the lookup by the qualified name tells without
            // a scan for any number of attributes. The tree builder only has a prefix together with
            // a namespace, so without one the local name is the qualified name.
            var isNew = namespaceUri is null && Find(localName) is null;

            if (!isNew && Find(namespaceUri, localName) is { } attr)
            {
                attr.ChangeValue(value);
            }
            else
            {
                Add(new Attr(prefix, localName, value, namespaceUri) { Container = this });
            }
        }

        /// <summary>
        /// Makes room for the given number of attributes ahead of adding them, so that a tag's
        /// attribute list is stored in an array of exactly its length.
        /// </summary>
        internal void Reserve(Int32 capacity)
        {
            if (capacity > _items.Length - _start)
            {
                var items = new Attr[capacity];
                Array.Copy(_items, _start, items, 0, _count);
                _items = items;
                _start = 0;
            }
        }

        internal void RaiseChangedEvent(Attr attr, String? newValue, String? oldValue) =>
            NotifyChanged(attr, newValue, oldValue, suppressMutationObservers: false);

        /// <summary>
        /// Advances the owning document's mutation version and, unless the caller does its own
        /// bookkeeping, runs the attribute change steps. This is already the level that decided a
        /// mutation happened - only a set or a remove through the map reaches it, never the tree
        /// builder - so the version is advanced either way: a suppressed write still changes the
        /// attribute, exactly as a suppressed child list step still changes the tree.
        /// </summary>
        private void NotifyChanged(Attr attr, String? newValue, String? oldValue, Boolean suppressMutationObservers)
        {
            var element = _owner;
            element.Owner?.MarkMutated();

            if (!suppressMutationObservers)
            {
                element.AttributeChanged(attr.LocalName, attr.NamespaceUri, oldValue, newValue);
            }
        }

        /// <summary>
        /// https://dom.spec.whatwg.org/#concept-element-attributes-set-value - changes the value of
        /// the attribute with the given namespace and local name in place, so it keeps its prefix
        /// and its identity, or appends a new attribute when there is none.
        /// </summary>
        internal void SetValue(String? namespaceUri, String? prefix, String localName, String value, Boolean suppressMutationObservers)
        {
            if (Find(namespaceUri, localName) is { } attr)
            {
                ChangeValue(attr, value, suppressMutationObservers);
            }
            else
            {
                Append(new Attr(prefix, localName, value, namespaceUri), suppressMutationObservers);
            }
        }

        /// <summary>
        /// The setAttribute flavour of <see cref="SetValue(String?, String?, String, String, Boolean)"/>: the first attribute whose qualified
        /// name matches is changed, whatever its namespace.
        /// </summary>
        internal void SetValue(String qualifiedName, String value)
        {
            if (Find(qualifiedName) is { } attr)
            {
                ChangeValue(attr, value, false);
            }
            else
            {
                Append(new Attr(qualifiedName, value), false);
            }
        }

        private void ChangeValue(Attr attr, String value, Boolean suppressMutationObservers)
        {
            var oldValue = attr.Value;
            attr.ChangeValue(value);
            NotifyChanged(attr, value, oldValue, suppressMutationObservers);
        }

        private void Append(Attr attr, Boolean suppressMutationObservers)
        {
            attr.Container = this;
            Add(attr);
            NotifyChanged(attr, attr.Value, null, suppressMutationObservers);
        }

        internal IAttr? RemoveNamedItemOrDefault(String name, Boolean suppressMutationObservers)
        {
            var attr = Find(name);

            if (attr is not null)
            {
                RemoveAt(IndexOf(attr));
                attr.Container = null;
                NotifyChanged(attr, null, attr.Value, suppressMutationObservers);
            }

            return attr;
        }

        internal IAttr? RemoveNamedItemOrDefault(String name) => RemoveNamedItemOrDefault(name, false);

        internal IAttr? RemoveNamedItemOrDefault(String? namespaceUri, String localName, Boolean suppressMutationObservers)
        {
            for (var i = 0; i < _count; i++)
            {
                if (localName.Is(_items[_start + i].LocalName) && namespaceUri.Is(_items[_start + i].NamespaceUri))
                {
                    var attr = _items[_start + i];
                    RemoveAt(i);
                    attr.Container = null;
                    NotifyChanged(attr, null, attr.Value, suppressMutationObservers);
                    return attr;
                }
            }

            return null;
        }

        internal IAttr? RemoveNamedItemOrDefault(String? namespaceUri, String localName) => RemoveNamedItemOrDefault(namespaceUri, localName, false);

        #endregion

        #region Methods

        /// <inheritdoc />
        public IAttr? GetNamedItem(String name) => Find(name);

        /// <inheritdoc />
        public IAttr? GetNamedItem(StringOrMemory name) => Find(name);

        /// <inheritdoc />
        public IAttr? GetNamedItem(String? namespaceUri, String localName)
        {
            for (var i = 0; i < _count; i++)
            {
                if (localName.Is(_items[_start + i].LocalName) && namespaceUri.Is(_items[_start + i].NamespaceUri))
                {
                    return _items[_start + i];
                }
            }

            return null;
        }

        /// <inheritdoc />
        // https://dom.spec.whatwg.org/#dom-namednodemap-setnameditem - the same "set an attribute"
        // as setNamedItemNS, which matches by namespace and local name; a match by qualified name
        // would let an attribute replace one of another namespace.
        public IAttr? SetNamedItem(IAttr item) => SetNamedItemWithNamespaceUri(item, false);

        /// <inheritdoc />
        public IAttr? SetNamedItemWithNamespaceUri(IAttr item, Boolean suppressMutationObservers)
        {
            var proposed = Prepare(item);

            if (proposed != null)
            {
                var localName = item.LocalName;
                var namespaceUri = item.NamespaceUri;

                for (var i = 0; i < _count; i++)
                {
                    if (localName.Is(_items[_start + i].LocalName) && namespaceUri.Is(_items[_start + i].NamespaceUri))
                    {
                        var attr = _items[_start + i];
                        _items[_start + i] = proposed;

                        if (_index is { } index)
                        {
                            var name = attr.Name;

                            // The prefix, and with it the qualified name, may differ; and with a
                            // duplicate name the entry may belong to an earlier attribute.
                            if (!name.Is(proposed.Name))
                            {
                                _index = null;
                            }
                            else if (index.TryGetValue(name, out var first) && Object.ReferenceEquals(first, attr))
                            {
                                index[name] = proposed;
                            }
                        }

                        // the replaced attribute is free again, as after a removal: it may be set
                        // on another element, and changing it no longer reports on this one
                        attr.Container = null;
                        NotifyChanged(proposed, proposed.Value, attr.Value, suppressMutationObservers);
                        return attr;
                    }
                }

                Add(proposed);
                NotifyChanged(proposed, proposed.Value, null, suppressMutationObservers);
            }

            return null;
        }

        /// <inheritdoc />
        public IAttr? SetNamedItemWithNamespaceUri(IAttr item) => SetNamedItemWithNamespaceUri(item, false);

        /// <inheritdoc />
        public IAttr RemoveNamedItem(String name)
        {
            var result = RemoveNamedItemOrDefault(name);

            if (result is null)
            {
                throw new DomException(DomError.NotFound);
            }

            return result;
        }

        /// <inheritdoc />
        public IAttr RemoveNamedItem(String? namespaceUri, String localName)
        {
            var result = RemoveNamedItemOrDefault(namespaceUri, localName);

            if (result is null)
            {
                throw new DomException(DomError.NotFound);
            }

            return result;
        }


        /// <inheritdoc />
        public IEnumerator<IAttr> GetEnumerator()
        {
            for (var i = 0; i < _count; i++)
            {
                yield return _items[_start + i];
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        #endregion

        #region Helpers

        private Attr? Find(StringOrMemory name)
        {
            var count = _count;

            if (count > IndexThreshold)
            {
                return GetIndex().TryGetValue(name, out var attr) ? attr : null;
            }

            var items = _items;
            var start = _start;

            for (var i = start; i < start + count; i++)
            {
                if (items[i].HasName(name))
                {
                    return items[i];
                }
            }

            return null;
        }

        private Attr? Find(String? namespaceUri, String localName)
        {
            for (var i = 0; i < _count; i++)
            {
                var attr = _items[_start + i];

                if (localName.Is(attr.LocalName) && namespaceUri.Is(attr.NamespaceUri))
                {
                    return attr;
                }
            }

            return null;
        }

        // Built on a read, which a parsed document may see from several threads at once: each
        // racing reader builds its own and one is published.
        private Dictionary<StringOrMemory, Attr> GetIndex()
        {
            var index = _index;

            if (index is null)
            {
                var count = _count;
                var items = Items;
                index = new Dictionary<StringOrMemory, Attr>(count, AngleSharp.Html.OrdinalStringOrMemoryComparer.Instance);

                for (var i = 0; i < count; i++)
                {
                    var attr = items[i];
                    var name = attr.Name;

                    if (!index.ContainsKey(name))
                    {
                        index.Add(name, attr);
                    }
                    else
                    {
                        _hasDuplicateNames = true;
                    }
                }

                index = Interlocked.CompareExchange(ref _index, index, null) ?? index;
            }

            return index;
        }

        /// <summary>
        /// Finds the attribute by reference from both ends at once, so removing the attributes
        /// one at a time costs no scan in either order.
        /// </summary>
        private Int32 IndexOf(Attr attr)
        {
            var items = _items;
            var start = _start;
            var low = 0;
            var high = _count - 1;

            while (low <= high)
            {
                if (Object.ReferenceEquals(items[start + low], attr))
                {
                    return low;
                }

                if (Object.ReferenceEquals(items[start + high], attr))
                {
                    return high;
                }

                low++;
                high--;
            }

            return -1;
        }

        private void Add(Attr attr)
        {
            var items = _items;
            var count = _count;
            var start = _start;

            if (start + count == items.Length)
            {
                // Reclaims the front region once it is at least half of the array, otherwise
                // doubles: either way the next append is free.
                if (start > 0 && start * 2 >= items.Length)
                {
                    Array.Copy(items, start, items, 0, count);
                    Array.Clear(items, count, start);
                }
                else
                {
                    items = new Attr[count == 0 ? 4 : items.Length * 2];
                    Array.Copy(_items, start, items, 0, count);
                    _items = items;
                }

                _start = 0;
                start = 0;
            }

            items[start + count] = attr;
            _count = count + 1;

            // The tree builder comes here for every attribute it parses, and nearly no map is
            // ever indexed.
            if (_index is { } index)
            {
                var name = attr.Name;

                if (!index.ContainsKey(name))
                {
                    index.Add(name, attr);
                }
                else
                {
                    _hasDuplicateNames = true;
                }
            }
        }

        private void RemoveAt(Int32 position)
        {
            var items = _items;
            var start = _start;
            var attr = items[start + position];
            var count = _count - 1;

            // Shifts whichever side of the position is shorter.
            if (position < count - position)
            {
                Array.Copy(items, start, items, start + 1, position);
                items[start] = null!;

                if (count == 0)
                {
                    _start = 0;
                }
                else if (start < UInt16.MaxValue - 1)
                {
                    _start = (UInt16)(start + 1);
                }
                else
                {
                    // Rare: tens of thousands of front removals. Moves the rest back to the front.
                    Array.Copy(items, start + 1, items, 0, count);
                    Array.Clear(items, count, start + 1);
                    _start = 0;
                }
            }
            else
            {
                Array.Copy(items, start + position + 1, items, start + position, count - position);
                items[start + count] = null!;

                if (count == 0)
                {
                    _start = 0;
                }
            }

            _count = count;

            if (_index is { } index)
            {
                // With a duplicate name the next attribute in order would have to take the entry
                // over; dropping the index, to be rebuilt by the next lookup, is simpler.
                if (_hasDuplicateNames)
                {
                    _index = null;
                }
                else
                {
                    index.Remove(attr.Name);
                }
            }
        }

        private Attr? Prepare(IAttr item)
        {
            var attr = item as Attr;

            if (attr != null)
            {
                if (Object.ReferenceEquals(attr.Container, this))
                {
                    return null;
                }

                if (attr.Container != null)
                {
                    throw new DomException(DomError.InUse);
                }

                attr.Container = this;
            }

            return attr;
        }

        #endregion

        #region Construction

        IConstructableAttr? IConstructableNamedNodeMap.this[StringOrMemory name] => Find(name);

        Boolean IConstructableNamedNodeMap.SameAs(IConstructableNamedNodeMap? attributes)
        {
            if (attributes is null || attributes.Length != Length)
            {
                return false;
            }

            for (var i = 0; i < _count; i++)
            {
                var attr = _items[_start + i];
                var other = attributes[attr.Name];

                if (other is null || !attr.Value.Is(other.Value))
                {
                    return false;
                }
            }

            return true;
        }

        // IEnumerator<IConstructableAttr> IEnumerable<IConstructableAttr>.GetEnumerator() =>
        //     _items.GetEnumerator();

        #endregion
    }
}
