namespace AngleSharp.Html.Parser;

using AngleSharp.Common;
using AngleSharp.Dom;
using AngleSharp.Html.Construction;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

/// <summary>
/// The elements that end a walk up the stack of open elements, by what is looked for.
/// </summary>
enum OpenElementBoundary : Byte
{
    /// <summary>
    /// Ends the (default) scope.
    /// </summary>
    Scope,
    /// <summary>
    /// Ends the list item scope.
    /// </summary>
    ListItemScope,
    /// <summary>
    /// Ends the table scope.
    /// </summary>
    TableScope,
    /// <summary>
    /// Any special element, which ends the search for the element of an ordinary end tag.
    /// </summary>
    Special,
    /// <summary>
    /// The special elements except address, div and p, which end the search for the element
    /// that a li, dd or dt start tag closes.
    /// </summary>
    ListItem,
    /// <summary>
    /// Any HTML element, which ends the search for the element of a foreign end tag.
    /// </summary>
    Html,
    /// <summary>
    /// The HTML elements that determine the insertion mode when it is reset.
    /// </summary>
    InsertionMode,
    /// <summary>
    /// The elements that must not be open any more when the body is closed.
    /// </summary>
    NotImplicitlyClosed,
}

/// <summary>
/// Answers what the tree builder asks about the stack of open elements without walking it.
/// The stack is not bounded by the maximum depth of the tree, and tags that leave it as it is
/// (e.g. a stray end tag, or an element that is closed right away) are free to ask about all
/// of it once per tag, which makes such a document quadratic.
/// </summary>
/// <remarks>
/// Every entry of the stack has a label, ascending from the bottom to the top. For each name
/// and each boundary the labels of the matching elements are kept in that order, hence
/// whether a name is in scope only takes comparing the topmost label of either. An element
/// leaving the stack from the middle takes its label along and leaves the others untouched.
/// The names of HTML elements and of foreign ones are kept apart: the tree builder looks for
/// an HTML element of a name everywhere but in the end tag steps of foreign content, which
/// stop at the first HTML element and hence only ever match a foreign one.
/// </remarks>
sealed class OpenElementIndex
{
    #region Fields

    private const Int32 BoundaryCount = 8;

    private readonly SegmentedList<Int32> _labels;
    private readonly Dictionary<IConstructableElement, Int32> _elements;
    private readonly Dictionary<StringOrMemory, SegmentedList<Int32>> _names;
    private readonly Dictionary<StringOrMemory, SegmentedList<Int32>> _foreignNames;
    private readonly SegmentedList<Int32>[] _boundaries;
    private readonly Stack<SegmentedList<Int32>> _unused;

    #endregion

    #region ctor

    public OpenElementIndex()
    {
        _labels = new SegmentedList<Int32>();
        _elements = new Dictionary<IConstructableElement, Int32>(IdentityComparer.Instance);
        _names = new Dictionary<StringOrMemory, SegmentedList<Int32>>(OrdinalStringOrMemoryComparer.Instance);
        _foreignNames = new Dictionary<StringOrMemory, SegmentedList<Int32>>(OrdinalStringOrMemoryComparer.Instance);
        _boundaries = new SegmentedList<Int32>[BoundaryCount];
        _unused = new Stack<SegmentedList<Int32>>();

        for (var i = 0; i < BoundaryCount; i++)
        {
            _boundaries[i] = new SegmentedList<Int32>();
        }
    }

    #endregion

    #region Queries

    /// <summary>
    /// Gets the number of open elements.
    /// </summary>
    public Int32 Count => _labels.Count;

    /// <summary>
    /// Gets the position of an element in the stack, or -1 if it is not open.
    /// </summary>
    public Int32 IndexOf(IConstructableElement element) =>
        _elements.TryGetValue(element, out var label) ? IndexOf(_labels, label) : -1;

    /// <summary>
    /// Gets if the given element is open.
    /// </summary>
    public Boolean Contains(IConstructableElement element) => _elements.ContainsKey(element);

    /// <summary>
    /// Gets if an HTML element with the given name is open.
    /// </summary>
    public Boolean Contains(StringOrMemory name) => _names.ContainsKey(name);

    /// <summary>
    /// Gets if an element that belongs to the given boundary is open.
    /// </summary>
    public Boolean Contains(OpenElementBoundary boundary) => _boundaries[(Int32)boundary].Count > 0;

    /// <summary>
    /// Gets if a walk from the top finds an HTML element with the given name no later than the
    /// first one of the boundary.
    /// </summary>
    public Boolean IsWithin(StringOrMemory name, OpenElementBoundary boundary)
    {
        var label = GetTopmost(_names, name);
        return label >= 0 && label >= GetTopmost(boundary);
    }

    /// <summary>
    /// Gets if a walk from the top finds an HTML element with one of the given names no later
    /// than the first one of the boundary.
    /// </summary>
    public Boolean IsWithin(HashSet<StringOrMemory> names, OpenElementBoundary boundary)
    {
        foreach (var name in names)
        {
            if (IsWithin(name, boundary))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets if the topmost SVG or MathML element with the given name is above any element of
    /// the boundary.
    /// </summary>
    public Boolean IsForeignAbove(StringOrMemory name, OpenElementBoundary boundary) =>
        GetTopmost(_foreignNames, name) > GetTopmost(boundary);

    /// <summary>
    /// Gets if the topmost HTML element with the first name is above any HTML element with
    /// the second.
    /// </summary>
    public Boolean IsAbove(StringOrMemory name, StringOrMemory other) => GetTopmost(_names, name) > GetTopmost(_names, other);

    /// <summary>
    /// Gets the position of the topmost element that belongs to the boundary, or -1.
    /// </summary>
    public Int32 IndexOfTopmost(OpenElementBoundary boundary)
    {
        var label = GetTopmost(boundary);
        return label >= 0 ? IndexOf(_labels, label) : -1;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Adds an element that has been pushed onto the stack.
    /// </summary>
    public void Push(IConstructableElement element)
    {
        var label = _labels.Count > 0 ? _labels[_labels.Count - 1] + 1 : 0;
        var name = element.LocalName;
        var byName = NamesOf(element);

        if (!byName.TryGetValue(name, out var names))
        {
            names = _unused.Count > 0 ? _unused.Pop() : new SegmentedList<Int32>();
            byName.Add(name, names);
        }

        _labels.Add(label);
        _elements[element] = label;
        names.Add(label);

        for (Int32 i = 0, mask = GetBoundaries(element); mask != 0; i++, mask >>= 1)
        {
            if ((mask & 1) != 0)
            {
                _boundaries[i].Add(label);
            }
        }
    }

    /// <summary>
    /// Removes the element at the given position, which may be anywhere in the stack.
    /// </summary>
    public void RemoveAt(Int32 index, IConstructableElement element)
    {
        var label = _labels[index];
        var name = element.LocalName;
        _labels.RemoveAt(index);
        _elements.Remove(element);

        var byName = NamesOf(element);

        if (byName.TryGetValue(name, out var names))
        {
            Remove(names, label);

            if (names.Count == 0)
            {
                byName.Remove(name);
                _unused.Push(names);
            }
        }

        for (Int32 i = 0, mask = GetBoundaries(element); mask != 0; i++, mask >>= 1)
        {
            if ((mask & 1) != 0)
            {
                Remove(_boundaries[i], label);
            }
        }
    }

    /// <summary>
    /// Puts the copy of an element where the original has been. A copy has the same name and
    /// the same flags, so it also belongs to the same boundaries.
    /// </summary>
    public void Replace(IConstructableElement element, IConstructableElement copy)
    {
        var label = _elements[element];
        _elements.Remove(element);
        _elements[copy] = label;
    }

    /// <summary>
    /// Exchanges the element at the given position with the one above it. Both keep to the two
    /// labels, so nothing has to be moved - no matter how much of the stack is above them.
    /// </summary>
    public void Swap(Int32 index, IConstructableElement element, IConstructableElement above)
    {
        var lower = _labels[index];
        var upper = _labels[index + 1];
        var name = element.LocalName;
        var nameAbove = above.LocalName;
        var mask = GetBoundaries(element);
        var maskAbove = GetBoundaries(above);

        _elements[element] = upper;
        _elements[above] = lower;

        var byName = NamesOf(element);
        var byNameAbove = NamesOf(above);

        if (!name.Equals(nameAbove) || byName != byNameAbove)
        {
            Relabel(byName[name], lower, upper);
            Relabel(byNameAbove[nameAbove], upper, lower);
        }

        for (var i = 0; i < BoundaryCount; i++)
        {
            var isMember = (mask >> i & 1) != 0;

            if (isMember != ((maskAbove >> i & 1) != 0))
            {
                Relabel(_boundaries[i], isMember ? lower : upper, isMember ? upper : lower);
            }
        }
    }

    #endregion

    #region Helpers

    private static Int32 GetTopmost(Dictionary<StringOrMemory, SegmentedList<Int32>> byName, StringOrMemory name) =>
        byName.TryGetValue(name, out var labels) ? labels[labels.Count - 1] : -1;

    private Dictionary<StringOrMemory, SegmentedList<Int32>> NamesOf(IConstructableElement element) =>
        (element.Flags & NodeFlags.HtmlMember) != NodeFlags.None ? _names : _foreignNames;

    private Int32 GetTopmost(OpenElementBoundary boundary)
    {
        var labels = _boundaries[(Int32)boundary];
        return labels.Count > 0 ? labels[labels.Count - 1] : -1;
    }

    private static Int32 GetBoundaries(IConstructableElement element)
    {
        var flags = element.Flags;
        var boundaries = 0;

        if ((flags & NodeFlags.Scoped) != NodeFlags.None)
        {
            boundaries |= 1 << (Int32)OpenElementBoundary.Scope;
        }

        if ((flags & (NodeFlags.Scoped | NodeFlags.HtmlListScoped)) != NodeFlags.None)
        {
            boundaries |= 1 << (Int32)OpenElementBoundary.ListItemScope;
        }

        if ((flags & NodeFlags.HtmlTableScoped) != NodeFlags.None)
        {
            boundaries |= 1 << (Int32)OpenElementBoundary.TableScope;
        }

        if ((flags & NodeFlags.Special) != NodeFlags.None)
        {
            boundaries |= 1 << (Int32)OpenElementBoundary.Special;

            if (!TagNames.AllBasicBlocks.Contains(element.LocalName))
            {
                boundaries |= 1 << (Int32)OpenElementBoundary.ListItem;
            }
        }

        if ((flags & NodeFlags.HtmlMember) != NodeFlags.None)
        {
            boundaries |= 1 << (Int32)OpenElementBoundary.Html;

            if (TagNames.AllInsertionModes.Contains(element.LocalName))
            {
                boundaries |= 1 << (Int32)OpenElementBoundary.InsertionMode;
            }
        }

        if ((flags & NodeFlags.ImplicitlyClosed) == NodeFlags.None)
        {
            boundaries |= 1 << (Int32)OpenElementBoundary.NotImplicitlyClosed;
        }

        return boundaries;
    }

    // Nearly everything that is looked up is at the top, where no search is needed
    private static Int32 IndexOf(SegmentedList<Int32> labels, Int32 label)
    {
        var last = labels.Count - 1;
        return last >= 0 && labels[last] == label ? last : labels.BinarySearch(label);
    }

    private static void Remove(SegmentedList<Int32> labels, Int32 label)
    {
        var index = IndexOf(labels, label);

        if (index >= 0)
        {
            labels.RemoveAt(index);
        }
    }

    private static void Relabel(SegmentedList<Int32> labels, Int32 current, Int32 replacement)
    {
        var index = IndexOf(labels, current);

        if (index >= 0)
        {
            labels[index] = replacement;
        }
    }

    #endregion

    #region Comparer

    /// <summary>
    /// The stack holds elements, not values: a custom element may define its own equality.
    /// </summary>
    private sealed class IdentityComparer : IEqualityComparer<IConstructableElement>
    {
        public static readonly IdentityComparer Instance = new();

        public Boolean Equals(IConstructableElement? x, IConstructableElement? y) => Object.ReferenceEquals(x, y);

        public Int32 GetHashCode(IConstructableElement obj) => RuntimeHelpers.GetHashCode(obj);
    }

    #endregion
}
