namespace AngleSharp.Dom;

using System;
using System.Collections.Generic;

/// <summary>
/// The entries of a large node list in segments of a limited size, so a change in the middle
/// only moves the entries of one segment. The hint of a node is the number of its segment here,
/// which stays the same no matter what happens before it: a lookup needs no search of the list.
/// </summary>
sealed class NodeSegments
{
    #region Fields

    private const Int32 SegmentSize = 512;

    private readonly List<Segment> _segments = [];
    // The index of the first entry of each. On their own, because a change of one segment changes
    // all of the later ones, which is just a loop over a few numbers this way.
    private Int32[] _starts = new Int32[8];
    // By their number; a number is used again once its segment is gone
    private readonly List<Segment?> _numbered = [];
    private readonly Stack<Int32> _unusedNumbers = new();

    /// <summary>
    /// The segment used last, where the next access is likely to be. Only ever a guess, as the
    /// readers of a document may be on several threads, but always one that is in the list.
    /// </summary>
    private Segment _recent;

    #endregion

    #region ctor

    /// <summary>
    /// Takes over the given entries, of which there has to be at least one.
    /// </summary>
    public NodeSegments(Node[] items, Int32 start, Int32 count)
    {
        // Leaves room, as there are insertions or removals in the middle to come
        const Int32 Size = SegmentSize * 3 / 4;

        for (var i = 0; i < count; i += Size)
        {
            var segment = CreateSegment(_segments.Count, i);
            segment.Count = Math.Min(Size, count - i);
            Array.Copy(items, start + i, segment.Items, 0, segment.Count);
            Remember(segment, 0, segment.Count);
        }

        _recent = _segments[0];
    }

    #endregion

    #region Index

    public Node this[Int32 index]
    {
        get
        {
            var segment = GetSegment(index);
            return segment.Items[index - _starts[segment.Position]];
        }
        set
        {
            var segment = GetSegment(index);
            var position = index - _starts[segment.Position];
            segment.Items[position] = value;
            Remember(segment, position, 1);
        }
    }

    #endregion

    #region Methods

    public void Add(Node node)
    {
        var segment = _segments[_segments.Count - 1];

        if (segment.Count == SegmentSize)
        {
            segment = CreateSegment(_segments.Count, _starts[segment.Position] + segment.Count);
        }

        segment.Items[segment.Count++] = node;
        Remember(segment, segment.Count - 1, 1);
    }

    public void Insert(Int32 index, Node node)
    {
        var segment = GetSegment(index);

        if (segment.Count == SegmentSize)
        {
            segment = Split(segment, index);
        }

        var position = index - _starts[segment.Position];
        Array.Copy(segment.Items, position, segment.Items, position + 1, segment.Count - position);
        segment.Items[position] = node;
        segment.Count++;
        segment.Cursor = position;
        Remember(segment, position, 1);
        MoveStarts(segment.Position + 1, 1);
        _recent = segment;
    }

    public void RemoveAt(Int32 index)
    {
        var segment = GetSegment(index);
        var position = index - _starts[segment.Position];
        segment.Count--;
        Array.Copy(segment.Items, position + 1, segment.Items, position, segment.Count - position);
        segment.Items[segment.Count] = null!;
        segment.Cursor = position;
        MoveStarts(segment.Position + 1, -1);

        if (segment.Count == 0 && _segments.Count > 1)
        {
            RemoveSegment(segment);
        }
        else
        {
            _recent = segment;
        }
    }

    /// <summary>
    /// Gets the index of the given node, or -1.
    /// </summary>
    public Int32 IndexOf(Node node)
    {
        var hint = node.IndexHint;

        if (hint < _numbered.Count && _numbered[hint] is { } hinted)
        {
            var position = hinted.Find(node);

            if (position >= 0)
            {
                return _starts[hinted.Position] + position;
            }
        }

        // The hint is gone if the node has been put into another list, too, such as the one of a
        // mutation record - most likely together with the nodes next to it
        var from = _recent.Position;

        for (var distance = 0; distance < _segments.Count; distance++)
        {
            var index = FindIn(from - distance, node);

            if (index < 0 && distance > 0)
            {
                index = FindIn(from + distance, node);
            }

            if (index >= 0)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>
    /// Puts the entries back into an array, which has to be large enough.
    /// </summary>
    public void CopyTo(Node[] items)
    {
        foreach (var segment in _segments)
        {
            Array.Copy(segment.Items, 0, items, _starts[segment.Position], segment.Count);
        }
    }

    #endregion

    #region Helpers

    private Int32 FindIn(Int32 segmentPosition, Node node)
    {
        if ((UInt32)segmentPosition < (UInt32)_segments.Count)
        {
            var segment = _segments[segmentPosition];
            var position = segment.Find(node);

            if (position >= 0)
            {
                Remember(segment, 0, segment.Count);
                _recent = segment;
                return _starts[segmentPosition] + position;
            }
        }

        return -1;
    }

    private Segment GetSegment(Int32 index)
    {
        var segment = _recent;

        if ((UInt32)(index - _starts[segment.Position]) >= (UInt32)segment.Count)
        {
            var low = 0;
            var high = _segments.Count - 1;

            while (low < high)
            {
                var middle = (low + high + 1) >> 1;

                if (index < _starts[middle])
                {
                    high = middle - 1;
                }
                else
                {
                    low = middle;
                }
            }

            _recent = segment = _segments[low];
        }

        return segment;
    }

    private Segment CreateSegment(Int32 position, Int32 start)
    {
        var number = _unusedNumbers.Count > 0 ? _unusedNumbers.Pop() : _numbered.Count;
        var segment = new Segment(new Node[SegmentSize], number) { Position = position };

        if (number == _numbered.Count)
        {
            _numbered.Add(segment);
        }
        else
        {
            _numbered[number] = segment;
        }

        if (_segments.Count == _starts.Length)
        {
            Array.Resize(ref _starts, _starts.Length * 2);
        }

        Array.Copy(_starts, position, _starts, position + 1, _segments.Count - position);
        _starts[position] = start;
        _segments.Insert(position, segment);
        return segment;
    }

    /// <summary>
    /// Moves the upper half to a new segment.
    /// </summary>
    /// <returns>The segment that contains the index from now on.</returns>
    private Segment Split(Segment segment, Int32 index)
    {
        const Int32 Half = SegmentSize / 2;

        var upper = CreateSegment(segment.Position + 1, _starts[segment.Position] + Half);
        Array.Copy(segment.Items, Half, upper.Items, 0, Half);
        Array.Clear(segment.Items, Half, Half);
        segment.Count = Half;
        upper.Count = Half;
        Remember(upper, 0, Half);

        for (var i = upper.Position + 1; i < _segments.Count; i++)
        {
            _segments[i].Position = i;
        }

        return index < _starts[upper.Position] ? segment : upper;
    }

    private void RemoveSegment(Segment segment)
    {
        _segments.RemoveAt(segment.Position);
        Array.Copy(_starts, segment.Position + 1, _starts, segment.Position, _segments.Count - segment.Position);
        _numbered[segment.Number] = null;
        _unusedNumbers.Push(segment.Number);

        for (var i = segment.Position; i < _segments.Count; i++)
        {
            _segments[i].Position = i;
        }

        _recent = _segments[Math.Min(segment.Position, _segments.Count - 1)];
    }

    private void MoveStarts(Int32 from, Int32 offset)
    {
        var starts = _starts;
        var end = _segments.Count;

        for (var i = from; i < end; i++)
        {
            starts[i] += offset;
        }
    }

    private static void Remember(Segment segment, Int32 position, Int32 count)
    {
        if (segment.Number <= UInt16.MaxValue)
        {
            for (var i = position; i < position + count; i++)
            {
                segment.Items[i].IndexHint = (UInt16)segment.Number;
            }
        }
    }

    #endregion

    #region Nested Types

    private sealed class Segment(Node[] items, Int32 number)
    {
        public readonly Node[] Items = items;
        public readonly Int32 Number = number;
        // The position among the other segments
        public Int32 Position;
        public Int32 Count;
        // Where the last change or lookup was, again only as a guess
        public Int32 Cursor;

        public Int32 Find(Node node)
        {
            var position = NodeList.Search(Items, 0, Count, Cursor, node);

            if (position >= 0)
            {
                Cursor = position;
            }

            return position;
        }
    }

    #endregion
}
