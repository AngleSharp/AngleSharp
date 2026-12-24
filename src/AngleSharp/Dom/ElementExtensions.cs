namespace AngleSharp.Dom
{
    using AngleSharp.Common;
    using AngleSharp.Css;
    using AngleSharp.Css.Dom;
    using AngleSharp.Html;
    using AngleSharp.Html.Dom;
    using AngleSharp.Html.Parser;
    using AngleSharp.Io;
    using AngleSharp.Io.Processors;
    using AngleSharp.Media;
    using AngleSharp.Text;
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.CodeAnalysis;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Html.Construction;

    /// <summary>
    /// Useful methods for element objects.
    /// </summary>
    public static class ElementExtensions
    {
        /// <summary>
        /// Locates the prefix of the given namespace.
        /// </summary>
        /// <param name="element">The element that might contain the namespace information.</param>
        /// <param name="namespaceUri">The url of the namespace.</param>
        /// <returns>The prefix or null, if the namespace could not be found.</returns>
        public static String? LocatePrefixFor(this IElement element, String namespaceUri)
        {
            // a loop over the ancestors rather than a call per level of them
            for (IElement? current = element; current is not null; current = current.ParentElement)
            {
                if (current.NamespaceUri.Is(namespaceUri) && current.Prefix != null)
                {
                    return current.Prefix;
                }

                foreach (var attr in current.PeekAttributes())
                {
                    if (attr.Prefix.Is(NamespaceNames.XmlNsPrefix) && attr.Value.Is(namespaceUri))
                    {
                        return attr.LocalName;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Locates the namespace of the given prefix.
        /// </summary>
        /// <param name="element">The element that might contain the namespace information.</param>
        /// <param name="prefix">The prefix of the namespace to find.</param>
        /// <returns>The url of the namespace or null, if the prefix could not be found.</returns>
        public static String? LocateNamespaceFor(this IElement element, String prefix)
        {
            // a loop over the ancestors rather than a call per level of them
            for (IElement? current = element; current is not null; current = current.ParentElement)
            {
                var ns = current.GivenNamespaceUri;

                if (!String.IsNullOrEmpty(ns) && current.Prefix.Is(prefix))
                {
                    return ns;
                }

                if (prefix is not null ? current.TryLocateCustomNamespace(prefix, out ns) : current.TryLocateStandardNamespace(out ns))
                {
                    return ns;
                }
            }

            return null;
        }

        /// <summary>
        /// Gets the non-fixed namespace of the element.
        /// </summary>
        /// <param name="element">The element.</param>
        /// <returns>The url of the namespace.</returns>
        public static String? GetNamespaceUri(this IElement element)
        {
            var prefix = element.Prefix;

            if (prefix is not null ? element.TryLocateCustomNamespace(prefix, out var ns) : element.TryLocateStandardNamespace(out ns))
            {
                return ns;
            }

            return element.ParentElement?.LocateNamespaceFor(prefix!);
        }

        /// <summary>
        /// Tries to locate a custom namespace URI.
        /// </summary>
        /// <param name="element">The element to locate the namespace URI for.</param>
        /// <param name="prefix">The prefix of the custom namespace.</param>
        /// <param name="namespaceUri">The located namespace URI.</param>
        /// <returns>True if the namespace URI could be located, otherwise false.</returns>
        public static Boolean TryLocateCustomNamespace(this IElement element, String prefix, out String? namespaceUri)
        {
            foreach (var attr in element.PeekAttributes())
            {
                if (attr.NamespaceUri.Is(NamespaceNames.XmlNsUri) && attr.Prefix.Is(NamespaceNames.XmlNsPrefix) && attr.LocalName.Is(prefix))
                {
                    var value = attr.Value;

                    if (String.IsNullOrEmpty(value))
                    {
                        value = null;
                    }

                    namespaceUri = value;
                    return true;
                }
            }

            namespaceUri = null;
            return false;
        }

        /// <summary>
        /// Tries to locate the standard namespace URI.
        /// </summary>
        /// <param name="element">The element to locate the namespace URI for.</param>
        /// <param name="namespaceUri">The located namespace URI.</param>
        /// <returns>True if the namespace URI could be located, otherwise false.</returns>
        public static Boolean TryLocateStandardNamespace(this IElement element, out String? namespaceUri)
        {
            foreach (var attr in element.PeekAttributes())
            {
                if (attr.Prefix is null && attr.LocalName.Is(NamespaceNames.XmlNsPrefix))
                {
                    var value = attr.Value;

                    if (String.IsNullOrEmpty(value))
                    {
                        value = null;
                    }

                    namespaceUri = value;
                    return true;
                }
            }

            namespaceUri = null;
            return false;
        }

        /// <summary>
        /// Creates a new resource request from the provided element for the
        /// given url.
        /// </summary>
        /// <param name="element">The element creating a request.</param>
        /// <param name="url">The address that specifies the target.</param>
        /// <returns>The new resource request with the information.</returns>
        public static ResourceRequest CreateRequestFor(this IElement element, Url url) => new(element, url);

        /// <summary>
        /// Checks if the element with the provided prefix matches the CSS
        /// namespace.
        /// </summary>
        /// <param name="el">The element to examine.</param>
        /// <param name="prefix">The namespace in question.</param>
        /// <returns>True if the namespace is matched, else false.</returns>
        public static Boolean MatchesCssNamespace(this IElement el, String prefix)
        {
            if (prefix is not "*")
            {
                var nsUri = el.GetAttribute(NamespaceNames.XmlNsPrefix) ?? el.NamespaceUri;

                if (prefix.Is(String.Empty))
                {
                    return nsUri.Is(String.Empty);
                }

                return nsUri.Is(GetCssNamespace(el, prefix));
            }

            return true;
        }

        /// <summary>
        /// Gets the CSS namespace that is defined via the provided prefix.
        /// </summary>
        /// <param name="el">The element that is connected to a doc.</param>
        /// <param name="prefix">The prefix to lookup.</param>
        /// <returns>The namespace url for the prefix.</returns>
        public static String? GetCssNamespace(this IElement el, String prefix) => el.Owner?.StyleSheets.LocateNamespace(prefix) ?? el.LocateNamespaceFor(prefix);

        /// <summary>
        /// Checks if the element is currently hovered. Not implemented, and
        /// will always return false.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is currently hovered, otherwise false.</returns>
        /// <remarks>
        /// Calls to this method will always return false as there is no renderer
        /// and, therefore, the element can never be hovered.
        /// </remarks>
        public static Boolean IsHovered(this IElement element) => false;

        /// <summary>
        /// Checks if the element is the only of its type among the parent's children.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is the only of its type among its siblings.</returns>
        public static Boolean IsOnlyOfType(this IElement element)
        {
            var parent = element.ParentElement;

            if (parent != null)
            {
                for (var i = 0; i < parent.ChildNodes.Length; i++)
                {
                    if (parent.ChildNodes[i].NodeName.Is(element.NodeName) && parent.ChildNodes[i] != element)
                    {
                        return false;
                    }
                }

                return true;
            }

            return false;
        }

        /// <summary>
        /// Checks if the element is the first of its type among the parent's children.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is the first of its type among its siblings.</returns>
        public static Boolean IsFirstOfType(this IElement element)
        {
            var parent = element.ParentElement;

            if (parent != null)
            {
                for (var i = 0; i < parent.ChildNodes.Length; i++)
                {
                    if (parent.ChildNodes[i].NodeName.Is(element.NodeName))
                    {
                        return parent.ChildNodes[i] == element;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Checks if the element is the last of its type among the parent's children.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is the last of its type among its siblings.</returns>
        public static Boolean IsLastOfType(this IElement element)
        {
            var parent = element.ParentElement;

            if (parent != null)
            {
                for (var i = parent.ChildNodes.Length - 1; i >= 0; i--)
                {
                    if (parent.ChildNodes[i].NodeName.Is(element.NodeName))
                    {
                        return parent.ChildNodes[i] == element;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Checks if the element is currently targeted.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element's ID is equal to the hash.</returns>
        public static Boolean IsTarget(this IElement element)
        {
            var id = element.Id;
            var hash = element.Owner?.Location.Hash;

            if (String.IsNullOrEmpty(id) || String.IsNullOrEmpty(hash))
            {
                return false;
            }

            // https://html.spec.whatwg.org/#select-the-indicated-part
            // the fragment is tried as it is, and then percent-decoded
            var fragment = hash.AsSpan(1);
            return fragment.SequenceEqual(id.AsSpan()) ||
                (fragment.IndexOf(Symbols.Percent) >= 0 && Url.Utf8PercentDecode(fragment.ToString()).Is(id));
        }

        /// <summary>
        /// Checks if the element is currently enabled.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is currently enabled, otherwise false.</returns>
        public static Boolean IsEnabled(this IElement element)
        {
            if (element is IHtmlButtonElement buttonElement)
            {
                return !buttonElement.IsDisabled;
            }
            else if (element is IHtmlInputElement inputElement)
            {
                return !inputElement.IsDisabled;
            }
            else if (element is IHtmlSelectElement selectElement)
            {
                return !selectElement.IsDisabled;
            }
            else if (element is IHtmlTextAreaElement textAreaElement)
            {
                return !textAreaElement.IsDisabled;
            }
            else if (element is IHtmlOptionElement optionElement)
            {
                return !optionElement.IsDisabled;
            }
            else if (element is IHtmlOptionsGroupElement or IHtmlMenuItemElement or IHtmlFieldSetElement)
            {
                var isDisabled = element.GetAttribute(null, AttributeNames.Disabled);
                return String.IsNullOrEmpty(isDisabled);
            }

            return false;
        }

        /// <summary>
        /// Checks if the element is currently disabled.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is currently disabled, otherwise false.</returns>
        public static Boolean IsDisabled(this IElement element)
        {
            if (element is IHtmlButtonElement buttonElement)
            {
                return buttonElement.IsDisabled;
            }
            else if (element is IHtmlInputElement inputElement)
            {
                return inputElement.IsDisabled;
            }
            else if (element is IHtmlSelectElement selectElement)
            {
                return selectElement.IsDisabled;
            }
            else if (element is IHtmlTextAreaElement textAreaElement)
            {
                return textAreaElement.IsDisabled;
            }
            else if (element is IHtmlOptionElement optionElement)
            {
                return optionElement.IsDisabled;
            }
            else if (element is IHtmlOptionsGroupElement or IHtmlMenuItemElement or IHtmlFieldSetElement)
            {
                var isDisabled = element.GetAttribute(null, AttributeNames.Disabled);
                return !String.IsNullOrEmpty(isDisabled);
            }

            return false;
        }

        /// <summary>
        /// Checks if the element is an input element that is currently in its default state.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is currently in its default state, otherwise false.</returns>
        public static Boolean IsDefault(this IElement element)
        {
            if (element is IHtmlButtonElement buttonElement)
            {
                var form = buttonElement.Form;

                //TODO Check if button is form def. button
                if (form != null)
                {
                    return true;
                }
            }
            else if (element is IHtmlInputElement inputElement)
            {
                var type = inputElement.Type;

                if (type.IsOneOf(InputTypeNames.Submit, InputTypeNames.Image))
                {
                    var form = inputElement.Form;

                    //TODO Check if input is form def. button
                    if (form != null)
                    {
                        return true;
                    }
                }
                else
                {
                    //TODO input that are checked and can be checked ...
                }
            }
            else if (element is IHtmlOptionElement)
            {
                var value = element.GetAttribute(null, AttributeNames.Selected);
                return !String.IsNullOrEmpty(value);
            }

            return false;
        }

        /// <summary>
        /// Checks if the element is a pseudo element (before or after).
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <param name="name">The pseudo element's name.</param>
        /// <returns>True if the element is a pseudo element, otherwise false.</returns>
        public static Boolean IsPseudo(this IElement element, String name)
        {
            var pseudoElement = element as IPseudoElement;
            return pseudoElement?.PseudoName.Is(name) ?? false;
        }

        /// <summary>
        /// Checks if the element is currently open.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is currently open, otherwise false.</returns>
        public static Boolean IsOpen(this IElement element)
        {
            //TODO implement semantic attributes
            // https://drafts.csswg.org/selectors/#open-state
            return false;
        }

        /// <summary>
        /// Checks if the element is currently checked.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is currently checked, otherwise false.</returns>
        public static Boolean IsChecked(this IElement element)
        {
            if (element is IHtmlInputElement input)
            {
                var type = input.Type;
                var canBeChecked = type.IsOneOf(InputTypeNames.Checkbox, InputTypeNames.Radio);
                return canBeChecked && input.IsChecked;
            }
            else if (element is IHtmlMenuItemElement menuItem)
            {
                var type = menuItem.Type;
                var canBeChecked = type.IsOneOf(InputTypeNames.Checkbox, InputTypeNames.Radio);
                return canBeChecked && menuItem.IsChecked;
            }
            else if (element is IHtmlOptionElement option)
            {
                return option.IsSelected;
            }

            return false;
        }

        /// <summary>
        /// Checks if the element is currently in its indeterminate state.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is currently indeterminate, otherwise false.</returns>
        public static Boolean IsIndeterminate(this IElement element)
        {
            if (element is IHtmlInputElement input)
            {
                var isCheckbox = input.Type.Is(InputTypeNames.Checkbox);
                return isCheckbox && input.IsIndeterminate;
            }
            else if (element is IHtmlProgressElement)
            {
                var value = element.GetAttribute(null, AttributeNames.Value);
                return String.IsNullOrEmpty(value);
            }

            return false;
        }

        /// <summary>
        /// Checks if the element is currently showing a placeholder.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is currently showing a placeholder, otherwise false.</returns>
        public static Boolean IsPlaceholderShown(this IElement element)
        {
            if (element is IHtmlInputElement input)
            {
                var containsPlaceholder = !String.IsNullOrEmpty(input.Placeholder);
                var isEmpty = String.IsNullOrEmpty(input.Value);
                return containsPlaceholder && isEmpty;
            }

            return false;
        }

        /// <summary>
        /// Checks if the element is currently unchecked.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is currently unchecked, otherwise false.</returns>
        public static Boolean IsUnchecked(this IElement element)
        {
            if (element is IHtmlInputElement input)
            {
                var type = input.Type;
                var canBeChecked = type.IsOneOf(InputTypeNames.Checkbox, InputTypeNames.Radio);
                return canBeChecked && !input.IsChecked;
            }
            else if (element is IHtmlMenuItemElement menuItem)
            {
                var type = menuItem.Type;
                var canBeChecked = type.IsOneOf(InputTypeNames.Checkbox, InputTypeNames.Radio);
                return canBeChecked && !menuItem.IsChecked;
            }
            else if (element is IHtmlOptionElement option)
            {
                return !option.IsSelected;
            }

            return false;
        }

        /// <summary>
        /// Checks if the element is currently active.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is currently active, otherwise false.</returns>
        public static Boolean IsActive(this IElement element)
        {
            if (element is IHtmlAnchorElement anchor)
            {
                var href = element.GetAttribute(null, AttributeNames.Href);
                return !String.IsNullOrEmpty(href) && CheckActive(anchor);
            }
            else if (element is IHtmlAreaElement area)
            {
                var href = element.GetAttribute(null, AttributeNames.Href);
                return !String.IsNullOrEmpty(href) && CheckActive(area);
            }
            else if (element is IHtmlLinkElement link)
            {
                var href = element.GetAttribute(null, AttributeNames.Href);
                return !String.IsNullOrEmpty(href) && CheckActive(link);
            }
            else if (element is IHtmlButtonElement button)
            {
                return !button.IsDisabled && CheckActive(button);
            }
            else if (element is IHtmlInputElement input)
            {
                var type = input.Type;
                var canBeSubmitted = type.IsOneOf(InputTypeNames.Submit, InputTypeNames.Image, InputTypeNames.Reset, InputTypeNames.Button);
                return canBeSubmitted && CheckActive(input);
            }
            else if (element is HtmlMenuItemElement menuItem)
            {
                return !menuItem.IsDisabled && CheckActive(menuItem);
            }

            return false;
        }

        /// <summary>
        /// Checks if the element has already been visited.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element has been visited, otherwise false.</returns>
        public static Boolean IsVisited(this IElement element)
        {
            if (element is IHtmlAnchorElement anchor)
            {
                return element.HasAttribute(null, AttributeNames.Href) && CheckVisited(anchor);
            }
            else if (element is IHtmlAreaElement area)
            {
                return element.HasAttribute(null, AttributeNames.Href) && CheckVisited(area);
            }

            return false;
        }

        /// <summary>
        /// Checks if the given element is currently active. Not implemented, and
        /// will always return false.
        /// </summary>
        /// <param name="element">The element to inspect.</param>
        /// <returns>True if the element is active, otherwise false.</returns>
        /// <remarks>
        /// Calls to this method will always return false as there is no renderer
        /// and, therefore, the element is never active.
        /// </remarks>
        private static Boolean CheckActive(IElement element) => false;

        /// <summary>
        /// Checks if the given element was visited previously. Not implemented, and
        /// will always return false.
        /// </summary>
        /// <param name="element">The element to inspect.</param>
        /// <returns>True if the element was previously visited, otherwise false.</returns>
        /// <remarks>
        /// Calls to this method will always return false as there is no renderer
        /// and, therefore, the element can never have been visisted.
        /// </remarks>
        private static Boolean CheckVisited(IElement element) => false;

        /// <summary>
        /// Checks if the element is a link.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is a link, otherwise false.</returns>
        public static Boolean IsLink(this IElement element)
        {
            if (element is IHtmlAnchorElement anchor)
            {
                return element.HasAttribute(null, AttributeNames.Href) && !anchor.IsVisited();
            }
            else if (element is IHtmlAreaElement area)
            {
                return element.HasAttribute(null, AttributeNames.Href) && !area.IsVisited();
            }

            return false;
        }

        /// <summary>
        /// Checks if the element hosts a shadow tree.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element hosts a shadow tree.</returns>
        public static Boolean IsShadow(this IElement element) => element?.ShadowRoot != null;

        /// <summary>
        /// Checks if the element is only optional and not required.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is optional, otherwise false.</returns>
        public static Boolean IsOptional(this IElement element)
        {
            if (element is IHtmlInputElement input)
            {
                return !input.IsRequired;
            }
            else if (element is IHtmlSelectElement select)
            {
                return !select.IsRequired;
            }
            else if (element is IHtmlTextAreaElement area)
            {
                return !area.IsRequired;
            }

            return false;
        }

        /// <summary>
        /// Checks if the element is visible on screen. Not implemented, and
        /// will always return false.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is visible, otherwise false.</returns>
        /// <remarks>
        /// Calls to this method will always return false as there is no renderer
        /// and, therefore, the element is never visible.
        /// </remarks>
        public static Boolean IsVisible(this IElement element) => false;

        /// <summary>
        /// Checks if the element is required and must be filled out.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is required, otherwise false.</returns>
        public static Boolean IsRequired(this IElement element)
        {
            if (element is IHtmlInputElement input)
            {
                return input.IsRequired;
            }
            else if (element is IHtmlSelectElement select)
            {
                return select.IsRequired;
            }
            else if (element is IHtmlTextAreaElement textArea)
            {
                return textArea.IsRequired;
            }

            return false;
        }

        /// <summary>
        /// Checks if the element does not validate.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is invalid, otherwise false.</returns>
        public static Boolean IsInvalid(this IElement element)
        {
            if (element is IValidation validator)
            {
                return !validator.CheckValidity();
            }
            else if (element is IHtmlFormElement form)
            {
                return !form.CheckValidity();
            }

            return false;
        }

        /// <summary>
        /// Checks if the element does validate.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is valid, otherwise false.</returns>
        public static Boolean IsValid(this IElement element)
        {
            if (element is IValidation validator)
            {
                return validator.CheckValidity();
            }
            else if (element is IHtmlFormElement form)
            {
                return form.CheckValidity();
            }

            return false;
        }

        /// <summary>
        /// Checks if the element is readonly.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is readonly, otherwise false.</returns>
        public static Boolean IsReadOnly(this IElement element)
        {
            if (element is IHtmlInputElement input)
            {
                return !input.IsMutable();
            }
            else if (element is IHtmlTextAreaElement textArea)
            {
                return !textArea.IsMutable();
            }
            else if (element is IHtmlElement general)
            {
                return !general.IsContentEditable;
            }

            return true;
        }

        /// <summary>
        /// Checks if the input can be changed.
        /// </summary>
        /// <param name="input">The input to check.</param>
        /// <returns>True if the element is mutable, otherwise false.</returns>
        public static Boolean IsMutable(this IHtmlInputElement input) => !input.IsDisabled && !input.IsReadOnly;

        /// <summary>
        /// Checks if the textarea can be changed.
        /// </summary>
        /// <param name="textArea">The area to check.</param>
        /// <returns>True if the element is mutable, otherwise false.</returns>
        public static Boolean IsMutable(this IHtmlTextAreaElement textArea) => !textArea.IsDisabled && !textArea.IsReadOnly;

        /// <summary>
        /// Clicks the element like DoClick(), but returns a task that completes once its
        /// activation behavior (navigation, form submission, ...) has finished. Unlike
        /// DoClick(), which reports a failure as a context error, the task surfaces it.
        /// </summary>
        /// <param name="element">The element to click.</param>
        /// <returns>The task running the click and the resulting activation.</returns>
        public static Task DoClickAsync(this IHtmlElement element)
        {
            if (element is HtmlElement html)
            {
                return html.ClickAsync(false);
            }

            element.DoClick();
            return Task.CompletedTask;
        }

        /// <summary>
        /// Checks if the element is editable.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element can be edited, otherwise false.</returns>
        public static Boolean IsEditable(this IElement element)
        {
            if (element is IHtmlInputElement input)
            {
                return input.IsMutable();
            }
            else if (element is IHtmlTextAreaElement textArea)
            {
                return textArea.IsMutable();
            }
            else if (element is IHtmlElement general)
            {
                return general.IsContentEditable;
            }

            return false;
        }

        /// <summary>
        /// Checks if the element's value is out-of-range.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is invalid, otherwise false.</returns>
        public static Boolean IsOutOfRange(this IElement element)
        {
            if (element is IValidation validation)
            {
                var state = validation.Validity;
                return state.IsRangeOverflow || state.IsRangeUnderflow;
            }

            return false;
        }

        /// <summary>
        /// Checks if the element's value is within the range.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element is valid, otherwise false.</returns>
        public static Boolean IsInRange(this IElement element)
        {
            if (element is IValidation validation)
            {
                var state = validation.Validity;
                return !state.IsRangeOverflow && !state.IsRangeUnderflow;
            }

            return false;
        }

        /// <summary>
        /// Checks if the element is its parent's only child.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element has no siblings, otherwise false.</returns>
        public static Boolean IsOnlyChild(this IElement element)
        {
            var parent = element.ParentElement;

            // Not ChildElementCount == 1: that counts every child, for each one tested
            return parent != null && parent.FirstElementChild == element && parent.LastElementChild == element;
        }

        /// <summary>
        /// Checks if the element is its parent's first child.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element's first child is the given one, otherwise false.</returns>
        public static Boolean IsFirstChild(this IElement element)
        {
            var parent = element.ParentElement;
            return parent?.FirstElementChild == element;
        }

        /// <summary>
        /// Checks if the element is its parent's last child.
        /// </summary>
        /// <param name="element">The element to check.</param>
        /// <returns>True if the element's last child is the given one, otherwise false.</returns>
        public static Boolean IsLastChild(this IElement element)
        {
            var parent = element.ParentElement;
            return parent?.LastElementChild == element;
        }

        /// <summary>
        /// Sets the specified attribute name to the specified value for all
        /// elements in the given collection.
        /// </summary>
        /// <typeparam name="T">The type of element collection.</typeparam>
        /// <param name="elements">The collection.</param>
        /// <param name="attributeName">The name of the attribute.</param>
        /// <param name="attributeValue">The value of the attribute.</param>
        /// <returns>The collection itself.</returns>
        public static T Attr<T>(this T elements, String attributeName, String attributeValue)
            where T : class, IEnumerable<IElement>
        {
            elements = elements ?? throw new ArgumentNullException(nameof(elements));
            attributeName = attributeName ?? throw new ArgumentNullException(nameof(attributeName));

            foreach (var element in elements)
            {
                element.SetAttribute(attributeName, attributeValue);
            }

            return elements;
        }

        /// <summary>
        /// Sets the specified attribute name to the specified value for all
        /// elements in the given collection.
        /// </summary>
        /// <typeparam name="T">The type of element collection.</typeparam>
        /// <param name="elements">The collection.</param>
        /// <param name="attributes">
        /// An enumeration of attributes in form of key-value pairs.
        /// </param>
        /// <returns>The collection itself.</returns>
        public static T Attr<T>(this T elements, IEnumerable<KeyValuePair<String, String>> attributes)
            where T : class, IEnumerable<IElement>
        {
            elements = elements ?? throw new ArgumentNullException(nameof(elements));
            attributes = attributes ?? throw new ArgumentNullException(nameof(attributes));

            foreach (var element in elements)
            {
                foreach (var attribute in attributes)
                {
                    element.SetAttribute(attribute.Key, attribute.Value);
                }
            }

            return elements;
        }

        /// <summary>
        /// Sets the specified attribute name to the specified value for all
        /// elements in the given collection.
        /// </summary>
        /// <typeparam name="T">The type of element collection.</typeparam>
        /// <typeparam name="TAttributes">The declared type whose properties are the attributes.</typeparam>
        /// <param name="elements">The collection of elements.</param>
        /// <param name="attributes">
        /// An enumeration of attributes in form of an anonymous object, that
        /// carries key-value pairs.
        /// </param>
        /// <returns>The collection itself.</returns>
        public static T Attr<T, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] TAttributes>(this T elements, TAttributes attributes)
            where T : class, IEnumerable<IElement>
        {
            // Typed as the interface so this binds to the key value pair overload, not back to itself.
            IEnumerable<KeyValuePair<String, String>> realAttributes = attributes.ToDictionary();
            return elements.Attr(realAttributes);
        }

        /// <summary>
        /// Sets the specified attribute name to the specified value for all
        /// elements in the given collection.
        /// </summary>
        /// <typeparam name="T">The type of element collection.</typeparam>
        /// <param name="elements">The collection of elements.</param>
        /// <param name="attributes">
        /// An enumeration of attributes in form of an anonymous object, that
        /// carries key-value pairs.
        /// </param>
        /// <returns>The collection itself.</returns>
        [Obsolete(ObjectExtensions.RuntimePropertiesObsolete)]
        [RequiresUnreferencedCode(ObjectExtensions.RuntimePropertiesTrimming)]
        public static T Attr<T>(this T elements, Object attributes)
            where T : class, IEnumerable<IElement>
        {
            IEnumerable<KeyValuePair<String, String>> realAttributes = ObjectExtensions.ReadRuntimeProperties(attributes);
            return elements.Attr(realAttributes);
        }

        /// <summary>
        /// Gets the values of the specified attribute for all elements in the
        /// given collection.
        /// </summary>
        /// <typeparam name="T">The type of element collection.</typeparam>
        /// <param name="elements">The collection of elements.</param>
        /// <param name="attributeName">The name of the attribute.</param>
        /// <returns>The attributes' values.</returns>
        public static IEnumerable<String> Attr<T>(this T elements, String attributeName)
            where T : IEnumerable<IElement> => elements.Select(m => m.GetAttribute(attributeName)!);

        /// <summary>
        /// Clears the attributes of the given element.
        /// </summary>
        /// <param name="element">The element to clear.</param>
        /// <returns>The element itself.</returns>
        public static IElement ClearAttr(this IElement element)
        {
            element = element ?? throw new ArgumentNullException(nameof(element));
            element.PeekAttributes().Clear();
            return element;
        }

        /// <summary>
        /// Clears the attributes of all elements.
        /// </summary>
        /// <typeparam name="T">The type of element collection.</typeparam>
        /// <param name="elements">The collection to clear.</param>
        /// <returns>The collection itself.</returns>
        public static T ClearAttr<T>(this T elements)
            where T : class, IEnumerable<IElement>
        {
            elements = elements ?? throw new ArgumentNullException(nameof(elements));

            foreach (var element in elements)
            {
                element.ClearAttr();
            }

            return elements;
        }

        /// <summary>
        /// Empties the provided element.
        /// </summary>
        /// <param name="element">The element to empty.</param>
        /// <returns>The element itself.</returns>
        public static IElement Empty(this IElement element)
        {
            element = element ?? throw new ArgumentNullException(nameof(element));
            element.InnerHtml = String.Empty;
            return element;
        }

        /// <summary>
        /// Empties all provided elements.
        /// </summary>
        /// <typeparam name="T">The type of element collection.</typeparam>
        /// <param name="elements">The collection.</param>
        /// <returns>The collection itself.</returns>
        public static T Empty<T>(this T elements)
            where T : class, IEnumerable<IElement>
        {
            elements = elements ?? throw new ArgumentNullException(nameof(elements));

            foreach (var element in elements)
            {
                element.Empty();
            }

            return elements;
        }

        /// <summary>
        /// Gets the inner HTML of the given element.
        /// </summary>
        /// <param name="element">The element.</param>
        /// <returns>The source code of the inner HTML.</returns>
        public static String Html(this IElement element)
        {
            element = element ?? throw new ArgumentNullException(nameof(element));
            return element.InnerHtml;
        }

        /// <summary>
        /// Sets the inner HTML of the given elements.
        /// </summary>
        /// <typeparam name="T">The type of collection.</typeparam>
        /// <param name="elements">The collection.</param>
        /// <param name="html">
        /// The source code of the inner HTML to set.
        /// </param>
        /// <returns>The collection itself.</returns>
        public static T Html<T>(this T elements, String html)
            where T : class, IEnumerable<IElement>
        {
            elements = elements ?? throw new ArgumentNullException(nameof(elements));

            foreach (var element in elements)
            {
                element.InnerHtml = html;
            }

            return elements;
        }

        /// <summary>
        /// Adds the specified class name(s) for all elements in the given
        /// collection.
        /// </summary>
        /// <typeparam name="T">The type of element collection.</typeparam>
        /// <param name="elements">The collection.</param>
        /// <param name="className">The name(s) of the class(es).</param>
        /// <returns>The collection itself.</returns>
        public static T AddClass<T>(this T elements, String className)
            where T : class, IEnumerable<IElement>
        {
            elements = elements ?? throw new ArgumentNullException(nameof(elements));
            className = className ?? throw new ArgumentNullException(nameof(className));
            var classes = className.SplitSpaces();

            foreach (var element in elements)
            {
                element.ClassList.Add(classes);
            }

            return elements;
        }

        /// <summary>
        /// Removes the specified class name(s) for all elements in the given
        /// collection.
        /// </summary>
        /// <typeparam name="T">The type of element collection.</typeparam>
        /// <param name="elements">The collection.</param>
        /// <param name="className">The name(s) of the class(es).</param>
        /// <returns>The collection itself.</returns>
        public static T RemoveClass<T>(this T elements, String className)
            where T : class, IEnumerable<IElement>
        {
            elements = elements ?? throw new ArgumentNullException(nameof(elements));
            className = className ?? throw new ArgumentNullException(nameof(className));
            var classes = className.SplitSpaces();

            foreach (var element in elements)
            {
                element.ClassList.Remove(classes);
            }

            return elements;
        }

        /// <summary>
        /// Toggles the specified class name(s) for all elements in the given
        /// collection.
        /// </summary>
        /// <typeparam name="T">The type of element collection.</typeparam>
        /// <param name="elements">The collection.</param>
        /// <param name="className">The name(s) of the class(es).</param>
        /// <returns>The collection itself.</returns>
        public static T ToggleClass<T>(this T elements, String className)
            where T : class, IEnumerable<IElement>
        {
            elements = elements ?? throw new ArgumentNullException(nameof(elements));
            className = className ?? throw new ArgumentNullException(nameof(className));
            var classes = className.SplitSpaces();

            foreach (var element in elements)
            {
                foreach (var @class in classes)
                {
                    element.ClassList.Toggle(@class);
                }
            }

            return elements;
        }

        /// <summary>
        /// Checks if any element in the given collection has the given
        /// class(es).
        /// </summary>
        /// <param name="elements">The collection of elements.</param>
        /// <param name="className">The name(s) of the class(es).</param>
        /// <returns>
        /// True if any element has the class(es), otherwise false.
        /// </returns>
        public static Boolean HasClass(this IEnumerable<IElement> elements, String className)
        {
            elements = elements ?? throw new ArgumentNullException(nameof(elements));
            className = className ?? throw new ArgumentNullException(nameof(className));
            var classes = className.SplitSpaces();

            foreach (var element in elements)
            {
                var found = true;

                foreach (var @class in classes)
                {
                    if (!element.ClassList.Contains(@class))
                    {
                        found = false;
                        break;
                    }
                }

                if (found)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Inserts the nodes generated from the given HTML code before
        /// each element of the provided elements.
        /// </summary>
        /// <typeparam name="T">The type of collection.</typeparam>
        /// <param name="elements">The elements to iterate through.</param>
        /// <param name="html">The HTML code that generates the nodes.</param>
        /// <returns>The unchanged collection.</returns>
        public static T Before<T>(this T elements, String html)
            where T : class, IEnumerable<IElement>
        {
            elements = elements ?? throw new ArgumentNullException(nameof(elements));

            foreach (var element in elements)
            {
                var parent = element.ParentElement;

                if (parent != null)
                {
                    var fragment = parent.CreateFragment(html);
                    parent.InsertBefore(fragment, element);
                }
            }

            return elements;
        }

        /// <summary>
        /// Inserts the nodes generated from the given HTML code after
        /// each element of the provided elements.
        /// </summary>
        /// <typeparam name="T">The type of collection.</typeparam>
        /// <param name="elements">The elements to iterate through.</param>
        /// <param name="html">The HTML code that generates the nodes.</param>
        /// <returns>The unchanged collection.</returns>
        public static T After<T>(this T elements, String html)
            where T : class, IEnumerable<IElement>
        {
            elements = elements ?? throw new ArgumentNullException(nameof(elements));

            foreach (var element in elements)
            {
                var parent = element.ParentElement;

                if (parent != null)
                {
                    var fragment = parent.CreateFragment(html);
                    parent.InsertBefore(fragment, element.NextSibling);
                }
            }

            return elements;
        }

        /// <summary>
        /// Appends the nodes generated from the given HTML code to each
        /// element of the provided elements.
        /// </summary>
        /// <typeparam name="T">The type of collection.</typeparam>
        /// <param name="elements">The elements to iterate through.</param>
        /// <param name="html">The HTML code that generates the nodes.</param>
        /// <returns>The unchanged collection.</returns>
        public static T Append<T>(this T elements, String html)
            where T : class, IEnumerable<IElement>
        {
            elements = elements ?? throw new ArgumentNullException(nameof(elements));

            foreach (var element in elements)
            {
                var fragment = element.CreateFragment(html);
                element.Append(fragment);
            }

            return elements;
        }

        /// <summary>
        /// Prepends the nodes generated from the given HTML code to each
        /// element of the provided elements.
        /// </summary>
        /// <typeparam name="T">The type of collection.</typeparam>
        /// <param name="elements">The elements to iterate through.</param>
        /// <param name="html">The HTML code that generates the nodes.</param>
        /// <returns>The unchanged collection.</returns>
        public static T Prepend<T>(this T elements, String html)
            where T : class, IEnumerable<IElement>
        {
            elements = elements ?? throw new ArgumentNullException(nameof(elements));

            foreach (var element in elements)
            {
                var fragment = element.CreateFragment(html);
                element.InsertBefore(fragment, element.FirstChild);
            }

            return elements;
        }

        /// <summary>
        /// Wraps the given elements in the inner most element of the tree
        /// generated form the provided HTML code.
        /// </summary>
        /// <typeparam name="T">The type of collection.</typeparam>
        /// <param name="elements">The elements to iterate through.</param>
        /// <param name="html">The HTML code that generates the tree.</param>
        /// <returns>The unchanged collection.</returns>
        public static T Wrap<T>(this T elements, String html)
            where T : class, IEnumerable<IElement>
        {
            elements = elements ?? throw new ArgumentNullException(nameof(elements));

            foreach (var element in elements)
            {
                var fragment = element.CreateFragment(html);
                var newParent = fragment.GetInnerMostElement();
                var parent = element.Parent;
                parent?.InsertBefore(fragment, element);
                newParent.AppendChild(element);
            }

            return elements;
        }

        /// <summary>
        /// Wraps the content of the given elements in the inner most element
        /// of the tree generated form the provided HTML code.
        /// </summary>
        /// <typeparam name="T">The type of collection.</typeparam>
        /// <param name="elements">The elements to iterate through.</param>
        /// <param name="html">The HTML code that generates the tree.</param>
        /// <returns>The unchanged collection.</returns>
        public static T WrapInner<T>(this T elements, String html)
            where T : class, IEnumerable<IElement>
        {
            elements = elements ?? throw new ArgumentNullException(nameof(elements));

            foreach (var element in elements)
            {
                var fragment = element.CreateFragment(html);
                var newParent = fragment.GetInnerMostElement();

                while (element.ChildNodes.Length > 0)
                {
                    var child = element.ChildNodes[0];
                    newParent.AppendChild(child);
                }

                element.AppendChild(fragment);
            }

            return elements;
        }

        /// <summary>
        /// Wraps all elements in the inner most element of the tree
        /// generated form the provided HTML code. The tree is appended before
        /// the first element of the given list.
        /// </summary>
        /// <typeparam name="T">The type of collection.</typeparam>
        /// <param name="elements">The elements to wrap.</param>
        /// <param name="html">The HTML code that generates the tree.</param>
        /// <returns>The unchanged collection.</returns>
        public static T WrapAll<T>(this T elements, String html)
            where T : class, IEnumerable<IElement>
        {
            elements = elements ?? throw new ArgumentNullException(nameof(elements));
            var element = elements.FirstOrDefault();

            if (element != null)
            {
                var fragment = element.CreateFragment(html);
                var newParent = fragment.GetInnerMostElement();
                var parent = element.Parent;
                parent?.InsertBefore(fragment, element);

                foreach (var child in elements)
                {
                    newParent.AppendChild(child);
                }
            }

            return elements;
        }

        /// <summary>
        /// Creates a new HTML Collection from the provided elements.
        /// </summary>
        /// <typeparam name="TElement">The base type of the elements.</typeparam>
        /// <param name="elements">The elements to include.</param>
        /// <returns>The created collection.</returns>
        public static IHtmlCollection<TElement> ToCollection<TElement>(this IEnumerable<TElement> elements)
            where TElement : class, IElement => new HtmlCollection<TElement>(elements);

        /// <summary>
        /// Navigates to the hyper reference given by the provided element
        /// without any possibility for cancellation.
        /// </summary>
        /// <typeparam name="TElement">The type of element.</typeparam>
        /// <param name="element">The element of navigation.</param>
        /// <returns>The task eventually resulting in the response.</returns>
        public static Task<IDocument> NavigateAsync<TElement>(this TElement element)
            where TElement : class, IUrlUtilities, IElement => element.NavigateAsync(CancellationToken.None);

        /// <summary>
        /// Navigates to the hyper reference given by the provided element.
        /// </summary>
        /// <typeparam name="TElement">The type of element.</typeparam>
        /// <param name="element">The element of navigation.</param>
        /// <param name="cancel">The token for cancellation.</param>
        /// <returns>The task eventually resulting in the response.</returns>
        public static Task<IDocument> NavigateAsync<TElement>(this TElement element, CancellationToken cancel)
            where TElement : class, IUrlUtilities, IElement
        {
            element = element ?? throw new ArgumentNullException(nameof(element));
            var document = element.Owner!;
            var address = element.Href;
            var url = Url.Create(address);
            var request = DocumentRequest.Get(url, source: element, referer: document.DocumentUri);
            return document.Context.NavigateToAsync(request);
        }

        /// <summary>
        /// Gets if the element is in a document that loads what is in it: connected, and not in
        /// the document of the fragment parser (e.g. for innerHTML), which the nodes leave.
        /// </summary>
        internal static Boolean IsInLoadingTree(this Element element) =>
            element.Owner is not { IsFragmentParsing: true } && CustomElementRegistry.IsConnected(element);

        /// <summary>
        /// Creates a task to use the processor for loading and processing the
        /// resource from the provided url.
        /// </summary>
        /// <param name="element">The element to use.</param>
        /// <param name="processor">The processor to use.</param>
        /// <param name="url">The url of the resource.</param>
        internal static void Process(this Element element, IRequestProcessor processor, Url url)
        {
            var request = element.CreateRequestFor(url);
            var task = processor?.ProcessAsync(request);
            element.Owner?.DelayLoad(task);
        }

        /// <summary>
        /// Faster way of getting the (known) attribute.
        /// </summary>
        /// <param name="element">The element to host the attribute.</param>
        /// <param name="name">The name of the attribute.</param>
        /// <returns>The attribute's value, if any.</returns>
        internal static String? GetOwnAttribute(this Element element, String name) => element.ExistingAttributes?.GetNamedItem(null, name)?.Value;

        /// <summary>
        /// Faster way of checking for a (known) attribute.
        /// </summary>
        /// <param name="element">The element to host the attribute.</param>
        /// <param name="name">The name of the attribute.</param>
        /// <returns>True if the attribute exists, otherwise false.</returns>
        internal static Boolean HasOwnAttribute(this Element element, String name) => element.ExistingAttributes?.GetNamedItem(null, name) != null;

        /// <summary>
        /// Gets the attributes of the element for a reader, without creating the map of an
        /// element that has never had an attribute (see <see cref="Element.Attributes"/>).
        /// </summary>
        /// <param name="element">The element to read.</param>
        /// <returns>The attributes, possibly a shared empty map.</returns>
        internal static INamedNodeMap PeekAttributes(this IElement element) =>
            element is Element el ? (INamedNodeMap?)el.ExistingAttributes ?? EmptyAttributeMap.Instance : element.Attributes;

        /// <summary>
        /// Easy way of getting the current absolute url from attributes.
        /// </summary>
        /// <param name="element">The element to host the attribute.</param>
        /// <param name="name">The name of the attribute.</param>
        /// <returns>The attribute's absolute url value.</returns>
        internal static String GetUrlAttribute(this Element element, String name)
        {
            var value = element.GetOwnAttribute(name);
            var url = value != null ? new Url(element.BaseUrl!, value) : null;
            return url != null && !url.IsInvalid ? url.Href : String.Empty;
        }

        /// <summary>
        /// Checks if the given attribute name corresponds to a boolean attribute.
        /// </summary>
        internal static Boolean IsBooleanAttribute(this IElement element, String name) =>
            (element is HtmlDetailsElement && name.Is(AttributeNames.Open)) ||
            (element is HtmlDialogElement && name.Is(AttributeNames.Open)) ||
            (element is HtmlElement && name.Is(AttributeNames.Hidden)) ||
            (element is HtmlFormControlElement && name.Is(AttributeNames.AutoFocus)) ||
            (element is HtmlFormControlElement && name.Is(AttributeNames.Disabled)) ||
            (element is HtmlLinkElement && name.Is(AttributeNames.Disabled)) ||
            (element is HtmlIFrameElement && name.Is(AttributeNames.SrcDoc)) ||
            (element is HtmlIFrameElement && name.Is(AttributeNames.AllowFullscreen)) ||
            (element is HtmlIFrameElement && name.Is(AttributeNames.AllowPaymentRequest)) ||
            (element is HtmlImageElement && name.Is(AttributeNames.IsMap)) ||
            (element is HtmlInputElement && name.Is(AttributeNames.Checked)) ||
            (element is HtmlInputElement && name.Is(AttributeNames.Multiple)) ||
            (element is HtmlTrackElement && name.Is(AttributeNames.Default)) ||
            (element is HtmlTextFormControlElement && name.Is(AttributeNames.Required)) ||
            (element is HtmlTextFormControlElement && name.Is(AttributeNames.Readonly)) ||
            (element is HtmlStyleElement && name.Is(AttributeNames.Scoped)) ||
            (element is HtmlStyleElement && name.Is(AttributeNames.Disabled)) ||
            (element is HtmlSelectElement && name.Is(AttributeNames.Required)) ||
            (element is HtmlSelectElement && name.Is(AttributeNames.Multiple)) ||
            (element is HtmlScriptElement && name.Is(AttributeNames.Defer)) ||
            (element is HtmlScriptElement && name.Is(AttributeNames.Async)) ||
            (element is HtmlOrderedListElement && name.Is(AttributeNames.Reversed)) ||
            (element is HtmlOptionsGroupElement && name.Is(AttributeNames.Disabled)) ||
            (element is HtmlOptionElement && name.Is(AttributeNames.Disabled)) ||
            (element is HtmlOptionElement && name.Is(AttributeNames.Selected)) ||
            (element is HtmlObjectElement && name.Is(AttributeNames.TypeMustMatch)) ||
            (element is HtmlMenuItemElement && name.Is(AttributeNames.Disabled)) ||
            (element is HtmlMenuItemElement && name.Is(AttributeNames.Checked)) ||
            (element is HtmlMenuItemElement && name.Is(AttributeNames.Default)) ||
            (element is IHtmlMediaElement && name.Is(AttributeNames.Autoplay)) ||
            (element is IHtmlMediaElement && name.Is(AttributeNames.Loop)) ||
            (element is IHtmlMediaElement && name.Is(AttributeNames.Muted)) ||
            (element is IHtmlMediaElement && name.Is(AttributeNames.Controls));

        /// <summary>
        /// Easy way of getting the current boolean value from attributes.
        /// </summary>
        /// <param name="element">The element to host the attribute.</param>
        /// <param name="name">The name of the attribute.</param>
        /// <returns>The attribute's boolean value.</returns>
        internal static Boolean GetBoolAttribute(this Element element, String name)
        {
            var value = element.GetOwnAttribute(name);
            return value != null;
        }

        /// <summary>
        /// Easy way of setting the current boolean value of an attribute.
        /// </summary>
        /// <param name="element">The element to host the attribute.</param>
        /// <param name="name">The name of the attribute.</param>
        /// <param name="value">The attribute's value.</param>
        internal static void SetBoolAttribute(this Element element, String name, Boolean value)
        {
            if (value)
            {
                element.SetOwnAttribute(name, String.Empty);
            }
            else
            {
                // Removing the attribute is as observable as adding it was.
                element.ExistingAttributes?.RemoveNamedItemOrDefault(name);
            }
        }

        /// <summary>
        /// Faster way of setting the (known) attribute.
        /// </summary>
        /// <param name="element">The element to host the attribute.</param>
        /// <param name="name">The name of the attribute.</param>
        /// <param name="value">The attribute's value.</param>
        /// <param name="suppressCallbacks">Flag to suppress callbacks.</param>
        internal static void SetOwnAttribute(this Element element, String name, String? value, Boolean suppressCallbacks = false) =>
            element.Attributes.SetValue(null, null, name, value!, suppressCallbacks);

        private static IDocumentFragment CreateFragment(this IElement context, String html)
        {
            var contextElement = context as Element;
            var content = html ?? String.Empty;
            return new DocumentFragment(contextElement!, content);
        }

        private static IElement GetInnerMostElement(this IDocumentFragment fragment)
        {
            if (fragment.ChildElementCount != 1)
            {
                throw new InvalidOperationException("The provided HTML code did not result in any element.");
            }

            var element = default(IElement);
            var child = fragment.FirstElementChild!;

            do
            {
                element = child;
                child = element.FirstElementChild;
            }
            while (child != null);

            return element;
        }

        /// <summary>
        /// Creates a unique selector path used to locate the element in the DOM.
        /// </summary>
        /// <param name="element">The starting node to create the selector path from.</param>
        /// <returns>The unique selector path for this element.</returns>
        public static String GetSelector(this IElement element)
        {
            // Initialize path
            var path = String.Empty;

            // If the current node is having an unique id property
            var hasId = false;

            do
            {
                // Set if node has id attribute set...
                hasId = !String.IsNullOrEmpty(element.Id) && element.Owner?.QuerySelectorAll($"[id='{element.Id}']").Length == 1;

                // Get parent element of the node
                var parent = element.ParentElement;

                // Always lowercase node name in the path
                var name = element.LocalName;

                // If node has id attribute...
                if (hasId)
                {
                    // Id is unique in the DOM, so we can use it to locate the element and skip other parents
                    name = "#" + CssUtilities.Escape(element.Id!);
                }
                // If node has siblings of the same type...
                else if (parent != null && !element.IsOnlyOfType())
                {
                    // Get node index in the parent node tree
                    var index = parent.Children.Index(element);

                    // Append nth child selector
                    name += $":nth-child({index + 1})";
                }

                // Recreate selector path
                if (!String.IsNullOrEmpty(path))
                {
                    path = $"{name}>{path}";
                }
                else
                {
                    path = name;
                }

                // Set current parent
                element = parent!;
            }
            while (element?.ParentElement != null && !hasId);

            // Return generated selector
            return path;
        }

        /// <summary>
        /// Returns the property attribute. Widely used for meta tags for Open Graph protocols
        /// </summary>
        /// <param name="element">The element to get the property attribute from.</param>
        /// <returns>The value of property attribute</returns>
        public static String? GetProperty(this IHtmlMetaElement element)
        {
            return element.GetAttribute("property");
        }

        /// <summary>
        /// Sets the property value
        /// </summary>
        /// <param name="element">The element to set the property attribute on.</param>
        /// <param name="value">The value to set for the property attribute.</param>
        public static void SetProperty(this IHtmlMetaElement element, String value)
        {
            element.SetAttribute("property", value);
        }

        /// <summary>
        /// Checks if the script element has started execution.
        /// </summary>
        /// <param name="element">The script element to check.</param>
        /// <returns>True if the script has started, otherwise false.</returns>
        public static Boolean IsScriptStarted(this IHtmlScriptElement element)
        {
            if (element is HtmlScriptElement script)
            {
                return script.IsStarted;
            }

            return false;
        }

        /// <summary>
        /// Parses the HTML subtree of the given content in the context of
        /// the provided element.
        /// </summary>
        /// <param name="element">The element to use as context.</param>
        /// <param name="html">The HTML source for the subtree.</param>
        /// <returns>The root element of the HTML subtree.</returns>
        internal static IElement ParseHtmlSubtree(this Element element, String html)
        {
            var context = element.Context;
            var source = new TextSource(html);
            var document = new HtmlDocument(context, source)
            {
                QuirksMode = element.Owner.QuirksMode,
                IsFragmentParsing = true,
            };
            var options = new HtmlParserOptions
            {
                IsEmbedded = false,
                IsStrictMode = false,
                IsScripting = context.IsScripting() && !element.Owner.IsScriptingDisabled,
            };
            var parser = new HtmlDomBuilder(HtmlDomConstructionFactory.Instance, document, new HtmlTokenizerOptions(options));
            var root = parser.ParseFragment(options, element).DocumentElement;
            parser.Release(options);
            return root;
        }
    }
}
