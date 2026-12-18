namespace AngleSharp.Dom;

using System;
using System.Collections.Generic;

/// <summary>
/// The elements of a document under construction by their id, which finds the same element as a
/// walk of the document does: the first one in tree order. Construction may put elements before
/// the ones that are already there (foster parenting), or take them away (the contents of a
/// template), but never changes the order of the ones that stay. A script may do anything in
/// between, so the index starts over after a mutation.
/// </summary>
sealed class ElementIdIndex
{
    #region Fields

    // So few lookups are not worth the index and just walk the document
    private const Int32 MaximumWalks = 16;

    private readonly Document _document;
    private Dictionary<String, Candidates>? _candidates;
    private Int64 _version;
    private Int32 _walks;

    #endregion

    #region ctor

    public ElementIdIndex(Document document)
    {
        _document = document;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Adds the element if it has an id. It does not have to be in the document already.
    /// </summary>
    public void Add(Element element)
    {
        if (_candidates is not null)
        {
            Add(_candidates, element);
        }
    }

    /// <summary>
    /// Finds the first element in the document with the given id.
    /// </summary>
    public Element? Find(String id)
    {
        if (_version != _document.MutationVersion)
        {
            _version = _document.MutationVersion;
            _candidates = null;
            _walks = 0;
        }

        if (_candidates is null)
        {
            if (_walks < MaximumWalks)
            {
                _walks++;
                return _document.ChildNodes.GetElementById(id) as Element;
            }

            _candidates = new Dictionary<String, Candidates>(StringComparer.Ordinal);
            var visitor = new Visitor(_candidates);
            ElementWalker.Walk(_document.ChildNodes, ref visitor);
        }

        return _candidates.TryGetValue(id, out var candidates) ? candidates.GetFirst(_document) : null;
    }

    #endregion

    #region Helpers

    private static void Add(Dictionary<String, Candidates> all, Element element)
    {
        var id = element.GetOwnAttribute(AttributeNames.Id);

        if (!String.IsNullOrEmpty(id))
        {
            if (!all.TryGetValue(id!, out var candidates))
            {
                candidates = new Candidates();
                all.Add(id!, candidates);
            }

            candidates.Add(element);
        }
    }

    #endregion

    #region Nested Types

    private readonly struct Visitor(Dictionary<String, Candidates> all) : IElementVisitor
    {
        public Boolean Visit(Element element)
        {
            Add(all, element);
            return false;
        }
    }

    private sealed class Candidates
    {
        private readonly List<Element> _elements = [];
        private Element? _first;
        // How many of the elements the first one has been determined from
        private Int32 _compared;

        public void Add(Element element) => _elements.Add(element);

        public Element? GetFirst(Document document)
        {
            if (_first is not null && !ReferenceEquals(_first.GetRoot(), document))
            {
                // What has left the document during its construction does not come back
                _elements.RemoveAll(element => !ReferenceEquals(element.GetRoot(), document));
                _first = null;
                _compared = 0;
            }

            for (; _compared < _elements.Count; _compared++)
            {
                var element = _elements[_compared];

                if (ReferenceEquals(element.GetRoot(), document) && (_first is null || element.IsBefore(_first)))
                {
                    _first = element;
                }
            }

            return _first;
        }
    }

    #endregion
}
