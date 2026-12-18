namespace AngleSharp.Common;

using System;
using System.Collections.Generic;

/// <summary>
/// A list that is used as a stack, but may also lose items from anywhere below the top. The
/// items are kept in segments of a limited size, so a removal moves at most what is left of one
/// segment instead of everything above the item. As long as there is only one segment, this
/// does the same as an ordinary list.
/// </summary>
sealed class SegmentedList<T>
{
    #region Fields

    private const Int32 InitialSize = 4;
    private const Int32 SegmentSize = 512;

    // The topmost segment, which nearly all accesses go to. It is only empty if the list is.
    private T[] _top;
    private Int32 _topStart;
    private Int32 _topCount;
    private List<Segment>? _lower;
    // The position of the first item of each of these. On their own, because a removal changes all
    // of the later ones, which is just a loop over a few numbers this way.
    private Int32[] _lowerStarts = [];
    // Keeps alternating between two segments from allocating one each time
    private T[]? _spare;

    #endregion

    #region ctor

    public SegmentedList()
    {
        _top = [];
    }

    #endregion

    #region Properties

    /// <summary>
    /// Gets the number of items.
    /// </summary>
    public Int32 Count => _topStart + _topCount;

    /// <summary>
    /// Gets the topmost item, or the default value if there is none.
    /// </summary>
    public T? Last
    {
        get
        {
            var position = _topCount - 1;
            var items = _top;
            return (UInt32)position < (UInt32)items.Length ? items[position] : default;
        }
    }

    /// <summary>
    /// Gets or sets the item at the given position.
    /// </summary>
    public T this[Int32 index]
    {
        // Small enough to be inlined, as the tree builder asks for every token
        get
        {
            var position = index - _topStart;
            return (UInt32)position < (UInt32)_topCount ? _top[position] : GetFromLower(index);
        }
        set
        {
            var position = index - _topStart;

            if ((UInt32)position < (UInt32)_topCount)
            {
                _top[position] = value;
                return;
            }

            var lower = FindSegment(index);
            _lower![lower].Items[index - _lowerStarts[lower]] = value;
        }
    }

    #endregion

    #region Methods

    /// <summary>
    /// Adds the item on top of the others.
    /// </summary>
    public void Add(T item)
    {
        if (_topCount == _top.Length)
        {
            Grow();
        }

        _top[_topCount++] = item;
    }

    /// <summary>
    /// Removes the item at the given position.
    /// </summary>
    public void RemoveAt(Int32 index)
    {
        var position = index - _topStart;

        if ((UInt32)position < (UInt32)_topCount)
        {
            RemoveFrom(_top, position, --_topCount);

            if (_topCount == 0 && _lower is { Count: > 0 })
            {
                UseSegmentBelow(_lower);
            }
        }
        else
        {
            RemoveFromLower(_lower!, index);
        }
    }

    /// <summary>
    /// Removes all items.
    /// </summary>
    public void Clear()
    {
        _top = [];
        _topStart = 0;
        _topCount = 0;
        _lower = null;
        _lowerStarts = [];
        _spare = null;
    }

    /// <summary>
    /// Finds an item in a list that has its items in ascending order.
    /// </summary>
    /// <returns>The position of the item, or -1 if the list does not contain it.</returns>
    public Int32 BinarySearch(T item)
    {
        var items = _top;
        var count = _topCount;
        var start = _topStart;

        if (_lower is { Count: > 0 } && Comparer<T>.Default.Compare(item, _top[0]) < 0)
        {
            var low = 0;
            var high = _lower.Count - 1;

            while (low < high)
            {
                var middle = (low + high + 1) >> 1;

                if (Comparer<T>.Default.Compare(item, _lower[middle].Items[0]) < 0)
                {
                    high = middle - 1;
                }
                else
                {
                    low = middle;
                }
            }

            items = _lower[low].Items;
            count = _lower[low].Count;
            start = _lowerStarts[low];
        }

        var position = Array.BinarySearch(items, 0, count, item);
        return position >= 0 ? start + position : -1;
    }

    #endregion

    #region Helpers

    private void Grow()
    {
        if (_top.Length < SegmentSize)
        {
            Array.Resize(ref _top, Math.Max(_top.Length * 2, InitialSize));
        }
        else
        {
            _lower ??= [];

            if (_lower.Count == _lowerStarts.Length)
            {
                Array.Resize(ref _lowerStarts, Math.Max(_lowerStarts.Length * 2, InitialSize));
            }

            _lowerStarts[_lower.Count] = _topStart;
            _lower.Add(new Segment(_top, _topCount));
            _topStart += _topCount;
            _topCount = 0;
            _top = _spare ?? new T[SegmentSize];
            _spare = null;
        }
    }

    private void UseSegmentBelow(List<Segment> lower)
    {
        var segment = lower[lower.Count - 1];
        _topStart = _lowerStarts[lower.Count - 1];
        lower.RemoveAt(lower.Count - 1);
        _spare = _top;
        _top = segment.Items;
        _topCount = segment.Count;
    }

    private void RemoveFromLower(List<Segment> lower, Int32 index)
    {
        var current = FindSegment(index);
        var segment = lower[current];
        var starts = _lowerStarts;
        RemoveFrom(segment.Items, index - starts[current], segment.Count - 1);

        if (segment.Count > 1)
        {
            lower[current] = new Segment(segment.Items, segment.Count - 1);
            current++;
        }
        else
        {
            lower.RemoveAt(current);
            Array.Copy(starts, current + 1, starts, current, lower.Count - current);
        }

        for (var end = lower.Count; current < end; current++)
        {
            starts[current]--;
        }

        _topStart--;
    }

    private static void RemoveFrom(T[] items, Int32 position, Int32 last)
    {
        if (position < last)
        {
            Array.Copy(items, position + 1, items, position, last - position);
        }

        items[last] = default!;
    }

    private T GetFromLower(Int32 index)
    {
        var lower = FindSegment(index);
        return _lower![lower].Items[index - _lowerStarts[lower]];
    }

    private Int32 FindSegment(Int32 index)
    {
        if (_lower is null || (UInt32)index >= (UInt32)_topStart)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        var low = 0;
        var high = _lower.Count - 1;

        while (low < high)
        {
            var middle = (low + high + 1) >> 1;

            if (index < _lowerStarts[middle])
            {
                high = middle - 1;
            }
            else
            {
                low = middle;
            }
        }

        return low;
    }

    #endregion

    #region Nested Types

    private readonly struct Segment(T[] items, Int32 count)
    {
        public readonly T[] Items = items;
        public readonly Int32 Count = count;
    }

    #endregion
}
