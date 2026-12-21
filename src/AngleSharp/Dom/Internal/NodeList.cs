namespace AngleSharp.Dom
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.IO;
    using System.Runtime.CompilerServices;
    using Html.Construction;

    /// <summary>
    /// Represents a list of Node instances or nodes.
    /// </summary>
    /// <remarks>
    /// The entries of nearly every list just live in an array. What makes other uses of a list
    /// cheap is kept apart from it (see <see cref="Layout"/>), so that no node has to pay for it:
    /// - a free region at the front, so taking the first child off or putting one before it is as
    ///   cheap as appending. An array without one shifts every remaining child each time, and
    ///   moving all children of a large node to the front of another one would be quadratic;
    /// - segments once many changes in the middle of a large list have been shifting its entries
    ///   (see <see cref="NodeSegments"/>). An insertion or removal in the middle of an array has
    ///   to shift whichever side is shorter.
    /// </remarks>
    sealed class NodeList : INodeList, IConstructableNodeList
    {
        #region Fields

        private const Int32 DefaultCapacity = 4;

        // The first entry gets an array of its own size: two thirds of the elements of a real
        // page hold exactly one child, mostly a text, and the tree keeps the array as long as
        // it lives. The second entry grows it to DefaultCapacity, as if it had started there.
        private const Int32 FirstCapacity = 1;

        // So few entries are shifted or searched faster than with the help of a layout
        private const Int32 SmallCount = 16;

        // A list that has got this large may be segmented, and is until it has got that small
        private const Int32 MinimumSegmentedCount = 2048;
        private const Int32 MaximumUnsegmentedCount = 512;

        private Node[] _items;
        // Not set unless it is needed, so null means that the entries start at the first slot
        private Layout? _layout;
        private Int32 _count;
        private Int32 _version;

        /// <summary>
        /// Gets an empty node-list. Shouldn't be modified.
        /// </summary>
        internal static readonly NodeList Empty = [];

        #endregion

        #region ctor

        internal NodeList()
        {
            _items = [];
        }

        #endregion

        #region Index

        public Node this[Int32 index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if ((UInt32)index >= (UInt32)_count)
                {
                    ThrowIndexOutOfRange();
                }

                return _layout is null ? _items[index] : GetFromLayout(index);
            }
            set
            {
                if ((UInt32)index >= (UInt32)_count)
                {
                    ThrowIndexOutOfRange();
                }

                if (_layout?.Segments is { } segments)
                {
                    segments[index] = value;
                }
                else
                {
                    _items[Start + index] = value;
                    Remember(value, index);
                }

                _version++;
            }
        }

        INode INodeList.this[Int32 index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => this[index];
        }

        #endregion

        #region Properties

        public Int32 Length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => _count;
        }

        /// <summary>
        /// Gets a number that changes whenever the list does, for anything derived from it.
        /// </summary>
        internal Int32 Version
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => _version;
        }

        private Int32 Start => _layout?.Start ?? 0;

        #endregion

        #region Internal Methods

        internal void Add(Node node)
        {
            if (_layout?.Segments is { } segments)
            {
                segments.Add(node);
            }
            else
            {
                var end = Start + _count;

                if (end == _items.Length)
                {
                    MakeRoomAtEnd();
                    end = Start + _count;
                }

                _items[end] = node;
                Remember(node, _count);
            }

            _count++;
            _version++;
        }

        internal void AddRange(NodeList nodeList)
        {
            for (var i = 0; i < nodeList._count; i++)
            {
                Add(nodeList[i]);
            }
        }

        internal void Insert(Int32 index, Node node)
        {
            if ((UInt32)index > (UInt32)_count)
            {
                ThrowIndexOutOfRange();
            }

            if (index == _count)
            {
                Add(node);
                return;
            }

            var following = _count - index;

            if (_layout is null && following <= SmallCount)
            {
                if (_count == _items.Length)
                {
                    MakeRoomAtEnd();
                }

                Array.Copy(_items, index, _items, index + 1, following);
                _items[index] = node;
                Remember(node, index);
            }
            else
            {
                InsertIntoLayout(GetLayoutForChange(index), index, node);
            }

            _count++;
            _version++;
        }

        internal void Remove(Node node)
        {
            var index = Index(node);

            if (index >= 0)
            {
                RemoveAt(index);
            }
        }

        internal void RemoveAt(Int32 index)
        {
            if ((UInt32)index >= (UInt32)_count)
            {
                ThrowIndexOutOfRange();
            }

            var following = _count - index - 1;

            if (_layout is null && following <= SmallCount)
            {
                if (following > 0)
                {
                    Array.Copy(_items, index + 1, _items, index, following);
                }

                _items[_count - 1] = null!;
                _count--;
            }
            else
            {
                RemoveFromLayout(GetLayoutForChange(index), index);
            }

            _version++;
        }

        /// <summary>
        /// Removes all entries from the given index on.
        /// </summary>
        internal void Truncate(Int32 count)
        {
            if ((UInt32)count > (UInt32)_count)
            {
                ThrowIndexOutOfRange();
            }

            if (_layout?.Segments is { } segments)
            {
                LeaveSegments(segments);
            }

            Array.Clear(_items, Start + count, _count - count);
            _count = count;
            _version++;

            if (_count == 0)
            {
                Reset();
            }
        }

        internal Boolean Contains(Node node) => Index(node) >= 0;

        /// <summary>
        /// Gets the index of the given node, or -1. Shadows the IEnumerable extension, which
        /// boxes an enumerator, and answers from the node's IndexHint first, then for the last
        /// entry: removing from the end is the usual way to empty a node and would otherwise
        /// scan the whole list each time. Failing both, it searches outwards from the cursor.
        /// </summary>
        internal Int32 Index(INode? node)
        {
            // A null reference child is how an append asks, so it must not cost a scan; any
            // other INode cannot be among the items, which are Nodes.
            if (node is not Node n)
            {
                return -1;
            }

            if (_layout is { } layout)
            {
                return IndexInLayout(layout, n);
            }

            // Exact unless the list changed since the node was added or last looked up
            var last = _count - 1;
            var hint = (Int32)n.IndexHint;

            if (hint <= last && Object.ReferenceEquals(_items[hint], n))
            {
                return hint;
            }
            else if (last >= 0 && Object.ReferenceEquals(_items[last], n))
            {
                Remember(n, last);
                return last;
            }
            else if (last < SmallCount)
            {
                var index = Search(_items, 0, _count, hint, n);

                if (index >= 0)
                {
                    Remember(n, index);
                }

                return index;
            }

            // Only ever used for guesses here, so it does no harm if several threads do this at once
            _layout = layout = new Layout { Cursor = hint };
            return IndexInLayout(layout, n);
        }

        /// <summary>
        /// Searches for the node outwards from the given position, so each slot is looked at once
        /// at most. The position is only a guess and may be outside of the entries.
        /// </summary>
        /// <returns>The position relative to the start, or -1.</returns>
        internal static Int32 Search(Node[] items, Int32 start, Int32 count, Int32 from, Node node)
        {
            var last = count - 1;
            from = Math.Min(Math.Max(from, 0), last);

            for (var distance = 0; distance <= last; distance++)
            {
                var below = from - distance;
                var above = from + distance + 1;

                if (below >= 0 && Object.ReferenceEquals(items[start + below], node))
                {
                    return below;
                }
                else if (above <= last && Object.ReferenceEquals(items[start + above], node))
                {
                    return above;
                }
                else if (below < 0 && above > last)
                {
                    break;
                }
            }

            return -1;
        }

        // Benign under races: a hint is only ever a guess that Index verifies.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void Remember(Node node, Int32 index)
        {
            if (index < UInt16.MaxValue)
            {
                node.IndexHint = (UInt16)index;
            }
        }

        #endregion

        #region Methods

        public void ToHtml(TextWriter writer, IMarkupFormatter formatter)
        {
            for (var i = 0; i < _count; i++)
            {
                this[i].ToHtml(writer, formatter);
            }
        }

        #endregion

        #region Helpers

        [MethodImpl(MethodImplOptions.NoInlining)]
        private Node GetFromLayout(Int32 index)
        {
            var layout = _layout!;
            return layout.Segments is { } segments ? segments[index] : _items[layout.Start + index];
        }

        private Int32 IndexInLayout(Layout layout, Node node)
        {
            if (layout.Segments is { } segments)
            {
                return segments.IndexOf(node);
            }

            var items = _items;
            var start = layout.Start;
            var last = _count - 1;
            var hint = (Int32)node.IndexHint;

            if (hint <= last && Object.ReferenceEquals(items[start + hint], node))
            {
                return hint;
            }

            // Walking the children comes to the one after the cursor each time, and taking them off
            // the front to the one at the cursor
            var cursor = layout.Cursor;
            var index = cursor + 1;

            if (index > last || !Object.ReferenceEquals(items[start + index], node))
            {
                index = cursor;

                if (index > last || !Object.ReferenceEquals(items[start + index], node))
                {
                    if (last >= 0 && Object.ReferenceEquals(items[start + last], node))
                    {
                        Remember(node, last);
                        return last;
                    }

                    index = Search(items, start, _count, cursor, node);

                    if (index < 0)
                    {
                        return -1;
                    }

                    layout.Work += Math.Abs(index - cursor);
                }
            }

            Remember(node, index);
            layout.Cursor = index;
            return index;
        }

        private void InsertIntoLayout(Layout layout, Int32 index, Node node)
        {
            if (layout.Segments is { } segments)
            {
                segments.Insert(index, node);
                return;
            }

            if (index == 0 || (index < _count / 2 && layout.Start > 0))
            {
                if (layout.Start == 0)
                {
                    MakeRoomAtFront(layout);
                }

                layout.Start--;

                if (index > 0)
                {
                    // Moves the entries before the position one slot towards the front.
                    Array.Copy(_items, layout.Start + 1, _items, layout.Start, index);
                }
            }
            else
            {
                if (layout.Start + _count == _items.Length)
                {
                    MakeRoomAtEnd();
                }

                var position = layout.Start + index;
                Array.Copy(_items, position, _items, position + 1, _count - index);
            }

            _items[layout.Start + index] = node;
            Remember(node, index);
            layout.Cursor = index;
        }

        private void RemoveFromLayout(Layout layout, Int32 index)
        {
            _count--;

            if (layout.Segments is { } segments)
            {
                segments.RemoveAt(index);

                if (_count <= MaximumUnsegmentedCount)
                {
                    LeaveSegments(segments);
                }

                return;
            }

            var position = layout.Start + index;

            if (index <= _count / 2)
            {
                if (index > 0)
                {
                    Array.Copy(_items, layout.Start, _items, layout.Start + 1, index);
                }

                _items[layout.Start++] = null!;
            }
            else
            {
                if (index < _count)
                {
                    Array.Copy(_items, position + 1, _items, position, _count - index);
                }

                _items[layout.Start + _count] = null!;
            }

            layout.Cursor = index;

            if (_count == 0)
            {
                _layout = null;
            }
        }

        /// <summary>
        /// Gets the layout for an insertion or removal at the given index, after deciding if the
        /// entries are better off in segments: going through all of them for that pays off once
        /// the changes and lookups so far have done a multiple of it.
        /// </summary>
        private Layout GetLayoutForChange(Int32 index)
        {
            var layout = _layout ??= new Layout();

            if (_count >= MinimumSegmentedCount && layout.Segments is null)
            {
                // Shifting an entry is a lot cheaper than looking at one
                layout.Work += Math.Min(index, _count - index) / 8;

                if (layout.Work > 4L * _count)
                {
                    layout.Segments = new NodeSegments(_items, layout.Start, _count);
                    layout.Start = 0;
                    layout.Work = 0;
                    _items = [];
                }
            }

            return layout;
        }

        private void LeaveSegments(NodeSegments segments)
        {
            var items = new Node[Math.Max(_count, DefaultCapacity)];
            segments.CopyTo(items);
            _items = items;
            _layout = null;

            for (var i = 0; i < _count; i++)
            {
                Remember(items[i], i);
            }
        }

        private void Reset()
        {
            if (_layout?.Segments is not null)
            {
                _items = [];
            }

            _layout = null;
        }

        /// <summary>
        /// Called when the end of the array is reached: reclaims the front region once it is
        /// at least half of the array, otherwise doubles. Either way the next append is free.
        /// </summary>
        private void MakeRoomAtEnd()
        {
            var start = Start;

            if (_items.Length == 0)
            {
                _items = new Node[FirstCapacity];
            }
            else if (start > 0 && start * 2 >= _items.Length)
            {
                Array.Copy(_items, start, _items, 0, _count);
                Array.Clear(_items, _count, start);
                _layout!.Start = 0;
            }
            else
            {
                Resize(Math.Max(DefaultCapacity, _items.Length * 2), 0);
            }
        }

        /// <summary>
        /// Called when an entry has to go in front of the first one: re-centers the entries,
        /// doubling first unless at least half of the array is free, so that repeated inserts
        /// at the front are amortized constant time just like appends.
        /// </summary>
        private void MakeRoomAtFront(Layout layout)
        {
            var length = _items.Length;

            if ((length - _count) * 2 < length)
            {
                var resized = Math.Max(DefaultCapacity, length * 2);
                Resize(resized, (resized - _count + 1) / 2);
            }
            else
            {
                // Only called while the entries start at zero, so [0, start) is what they leave.
                var start = (length - _count + 1) / 2;
                Array.Copy(_items, 0, _items, start, _count);
                Array.Clear(_items, 0, start);
                layout.Start = start;
            }
        }

        private void Resize(Int32 length, Int32 start)
        {
            var items = new Node[length];
            Array.Copy(_items, Start, items, start, _count);
            _items = items;

            if (_layout is not null)
            {
                _layout.Start = start;
            }
        }

        private static void ThrowIndexOutOfRange() => throw new ArgumentOutOfRangeException("index");

        #endregion

        #region Nested Types

        /// <summary>
        /// How the entries are laid out if they do not just start at the first slot of the array,
        /// and what is known about the way the list is used.
        /// </summary>
        private sealed class Layout
        {
            /// <summary>
            /// The size of the free region at the front of the array.
            /// </summary>
            public Int32 Start;

            /// <summary>
            /// Where the last lookup, insertion or removal happened: a lookup the node's own hint
            /// cannot answer starts there and works outwards. Walking a parent's children while
            /// inserting or replacing shifts every later child, so their hints go stale, but the
            /// one asked for next is then next to the last position rather than anywhere.
            /// </summary>
            public Int32 Cursor;

            /// <summary>
            /// The number of entries that had to be looked at, by which a large list is found to
            /// be better off in segments. Lookups may be on several threads, so it is a rough one.
            /// </summary>
            public Int64 Work;

            /// <summary>
            /// Holds the entries instead of the array once they are in segments.
            /// </summary>
            public NodeSegments? Segments;
        }

        #endregion

        #region IEnumerable Implementation

        public Enumerator GetEnumerator() => new(this);
        IEnumerator<INode> IEnumerable<INode>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <summary>
        /// Enumerates the entries without allocating when used by foreach on the concrete
        /// type. Like the List enumerator it replaces, it throws once the list has changed.
        /// </summary>
        public struct Enumerator : IEnumerator<Node>
        {
            private readonly NodeList _list;
            private readonly Int32 _version;
            private Int32 _index;
            private Node? _current;

            internal Enumerator(NodeList list)
            {
                _list = list;
                _version = list._version;
                _index = 0;
                _current = null;
            }

            public readonly Node Current => _current!;

            readonly Object IEnumerator.Current => _current!;

            public Boolean MoveNext()
            {
                var list = _list;

                if (_version != list._version)
                {
                    throw new InvalidOperationException("The node list was modified during the enumeration.");
                }

                if (_index < list._count)
                {
                    _current = list[_index];
                    _index++;
                    return true;
                }

                _current = null;
                return false;
            }

            public void Reset()
            {
                _index = 0;
                _current = null;
            }

            public readonly void Dispose()
            {
            }
        }

        #endregion

        #region Construction

        IEnumerator<IConstructableNode> IEnumerable<IConstructableNode>.GetEnumerator() => GetEnumerator();

        void IConstructableNodeList.Clear()
        {
            Array.Clear(_items, 0, _items.Length);
            Reset();
            _count = 0;
            _version++;
        }

        IConstructableNode IConstructableNodeList.this[Int32 index] => this[index];

        #endregion
    }

    /// <summary>
    /// Helper interface which can remove interface dispatch overhead when used in combination with generic methods.
    /// </summary>
    internal interface INodeListAccessor
    {
        Int32 Length { get; }
        INode this[Int32 index] { get; }

        /// <summary>
        /// Gets the node at the given index if it is an element. Preferred over an
        /// "is IElement" test on the indexer, which goes through the interface cast
        /// helper on every child of every candidate.
        /// </summary>
        Boolean TryGetElement(Int32 index, out IElement element);
    }

    internal readonly struct ConcreteNodeListAccessor : INodeListAccessor
    {
        private readonly NodeList _nodeList;

        public ConcreteNodeListAccessor(NodeList nodeList)
        {
            _nodeList = nodeList;
        }

        public Int32 Length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => _nodeList.Length;
        }

        public INode this[Int32 index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => _nodeList[index];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Boolean TryGetElement(Int32 index, out IElement element)
        {
            var node = _nodeList[index];

            if (node.NodeType == NodeType.Element)
            {
                element = (Element)node;
                return true;
            }

            element = null!;
            return false;
        }
    }

    internal readonly struct InterfaceNodeListAccessor : INodeListAccessor
    {
        private readonly INodeList _nodeList;

        public InterfaceNodeListAccessor(INodeList nodeList)
        {
            _nodeList = nodeList;
        }

        public Int32 Length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => _nodeList.Length;
        }

        public INode this[Int32 index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => _nodeList[index];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Boolean TryGetElement(Int32 index, out IElement element)
        {
            if (_nodeList[index] is IElement child)
            {
                element = child;
                return true;
            }

            element = null!;
            return false;
        }
    }
}
