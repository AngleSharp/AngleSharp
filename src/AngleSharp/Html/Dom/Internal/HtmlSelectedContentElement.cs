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
        this.GetAncestor<HtmlSelectElement>()?.RegisterSelectedContent(this);
    }

    #endregion
}
