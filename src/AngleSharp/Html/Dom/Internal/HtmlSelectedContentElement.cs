namespace AngleSharp.Html.Dom;

using AngleSharp.Dom;
using System;

/// <summary>
/// Represents the HTML selectedcontent element.
/// </summary>
sealed class HtmlSelectedContentElement : HtmlElement
{
    #region ctor

    public HtmlSelectedContentElement(Document owner, String? prefix = null)
        : base(owner, TagNames.SelectedContent, prefix)
    {
    }

    #endregion

    #region Methods

    internal override void SetupElement()
    {
        base.SetupElement();
        GetEnabledSelect()?.RegisterSelectedContent(this);
    }

    /// <summary>
    /// Gets the select whose option is mirrored, if any. A selectedcontent in an option, in
    /// another selectedcontent or in a nested select is disabled (HTML 4.10.17): it would be
    /// cloned itself, which doubles the content with every level of nested selects.
    /// </summary>
    private HtmlSelectElement? GetEnabledSelect()
    {
        var select = default(HtmlSelectElement);

        for (var ancestor = Parent; ancestor is not null; ancestor = ancestor.Parent)
        {
            if (ancestor is HtmlOptionElement or HtmlSelectedContentElement || (ancestor is HtmlSelectElement && select is not null))
            {
                return null;
            }

            select ??= ancestor as HtmlSelectElement;
        }

        return select;
    }

    #endregion
}
