namespace AngleSharp.Html.Dom
{
    using AngleSharp.Common;
    using AngleSharp.Dom;
    using AngleSharp.Dom.Events;
    using AngleSharp.Html.Dom.Events;
    using AngleSharp.Text;
    using System;
    using System.Globalization;
    using System.Threading.Tasks;

    /// <summary>
    /// Represents a standard HTML element in the node tree.
    /// </summary>
    public class HtmlElement : Element, IHtmlElement
    {
        #region Fields

        private StringMap? _dataset;
        private IHtmlMenuElement? _menu;
        private SettableTokenList? _dropZone;

        #endregion

        #region Events

        /// <inheritdoc />
        public event DomEventHandler Aborted
        {
            add { AddEventListener(EventNames.Abort, value); }
            remove { RemoveEventListener(EventNames.Abort, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Blurred
        {
            add { AddEventListener(EventNames.Blur, value); }
            remove { RemoveEventListener(EventNames.Blur, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Cancelled
        {
            add { AddEventListener(EventNames.Cancel, value); }
            remove { RemoveEventListener(EventNames.Cancel, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler CanPlay
        {
            add { AddEventListener(EventNames.CanPlay, value); }
            remove { RemoveEventListener(EventNames.CanPlay, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler CanPlayThrough
        {
            add { AddEventListener(EventNames.CanPlayThrough, value); }
            remove { RemoveEventListener(EventNames.CanPlayThrough, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Changed
        {
            add { AddEventListener(EventNames.Change, value); }
            remove { RemoveEventListener(EventNames.Change, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Clicked
        {
            add { AddEventListener(EventNames.Click, value); }
            remove { RemoveEventListener(EventNames.Click, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler CueChanged
        {
            add { AddEventListener(EventNames.CueChange, value); }
            remove { RemoveEventListener(EventNames.CueChange, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler DoubleClick
        {
            add { AddEventListener(EventNames.DblClick, value); }
            remove { RemoveEventListener(EventNames.DblClick, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Drag
        {
            add { AddEventListener(EventNames.Drag, value); }
            remove { RemoveEventListener(EventNames.Drag, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler DragEnd
        {
            add { AddEventListener(EventNames.DragEnd, value); }
            remove { RemoveEventListener(EventNames.DragEnd, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler DragEnter
        {
            add { AddEventListener(EventNames.DragEnter, value); }
            remove { RemoveEventListener(EventNames.DragEnter, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler DragExit
        {
            add { AddEventListener(EventNames.DragExit, value); }
            remove { RemoveEventListener(EventNames.DragExit, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler DragLeave
        {
            add { AddEventListener(EventNames.DragLeave, value); }
            remove { RemoveEventListener(EventNames.DragLeave, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler DragOver
        {
            add { AddEventListener(EventNames.DragOver, value); }
            remove { RemoveEventListener(EventNames.DragOver, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler DragStart
        {
            add { AddEventListener(EventNames.DragStart, value); }
            remove { RemoveEventListener(EventNames.DragStart, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Dropped
        {
            add { AddEventListener(EventNames.Drop, value); }
            remove { RemoveEventListener(EventNames.Drop, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler DurationChanged
        {
            add { AddEventListener(EventNames.DurationChange, value); }
            remove { RemoveEventListener(EventNames.DurationChange, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Emptied
        {
            add { AddEventListener(EventNames.Emptied, value); }
            remove { RemoveEventListener(EventNames.Emptied, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Ended
        {
            add { AddEventListener(EventNames.Ended, value); }
            remove { RemoveEventListener(EventNames.Ended, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Error
        {
            add { AddEventListener(EventNames.Error, value); }
            remove { RemoveEventListener(EventNames.Error, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Focused
        {
            add { AddEventListener(EventNames.Focus, value); }
            remove { RemoveEventListener(EventNames.Focus, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Input
        {
            add { AddEventListener(EventNames.Input, value); }
            remove { RemoveEventListener(EventNames.Input, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Invalid
        {
            add { AddEventListener(EventNames.Invalid, value); }
            remove { RemoveEventListener(EventNames.Invalid, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler KeyDown
        {
            add { AddEventListener(EventNames.Keydown, value); }
            remove { RemoveEventListener(EventNames.Keydown, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler KeyPress
        {
            add { AddEventListener(EventNames.Keypress, value); }
            remove { RemoveEventListener(EventNames.Keypress, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler KeyUp
        {
            add { AddEventListener(EventNames.Keyup, value); }
            remove { RemoveEventListener(EventNames.Keyup, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Loaded
        {
            add { AddEventListener(EventNames.Load, value); }
            remove { RemoveEventListener(EventNames.Load, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler LoadedData
        {
            add { AddEventListener(EventNames.LoadedData, value); }
            remove { RemoveEventListener(EventNames.LoadedData, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler LoadedMetadata
        {
            add { AddEventListener(EventNames.LoadedMetaData, value); }
            remove { RemoveEventListener(EventNames.LoadedMetaData, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Loading
        {
            add { AddEventListener(EventNames.LoadStart, value); }
            remove { RemoveEventListener(EventNames.LoadStart, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler MouseDown
        {
            add { AddEventListener(EventNames.Mousedown, value); }
            remove { RemoveEventListener(EventNames.Mousedown, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler MouseEnter
        {
            add { AddEventListener(EventNames.Mouseenter, value); }
            remove { RemoveEventListener(EventNames.Mouseenter, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler MouseLeave
        {
            add { AddEventListener(EventNames.Mouseleave, value); }
            remove { RemoveEventListener(EventNames.Mouseleave, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler MouseMove
        {
            add { AddEventListener(EventNames.Mousemove, value); }
            remove { RemoveEventListener(EventNames.Mousemove, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler MouseOut
        {
            add { AddEventListener(EventNames.Mouseout, value); }
            remove { RemoveEventListener(EventNames.Mouseout, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler MouseOver
        {
            add { AddEventListener(EventNames.Mouseover, value); }
            remove { RemoveEventListener(EventNames.Mouseover, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler MouseUp
        {
            add { AddEventListener(EventNames.Mouseup, value); }
            remove { RemoveEventListener(EventNames.Mouseup, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler MouseWheel
        {
            add { AddEventListener(EventNames.Wheel, value); }
            remove { RemoveEventListener(EventNames.Wheel, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Paused
        {
            add { AddEventListener(EventNames.Pause, value); }
            remove { RemoveEventListener(EventNames.Pause, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Played
        {
            add { AddEventListener(EventNames.Play, value); }
            remove { RemoveEventListener(EventNames.Play, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Playing
        {
            add { AddEventListener(EventNames.Playing, value); }
            remove { RemoveEventListener(EventNames.Playing, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Progress
        {
            add { AddEventListener(EventNames.Progress, value); }
            remove { RemoveEventListener(EventNames.Progress, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler RateChanged
        {
            add { AddEventListener(EventNames.RateChange, value); }
            remove { RemoveEventListener(EventNames.RateChange, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Resetted
        {
            add { AddEventListener(EventNames.Reset, value); }
            remove { RemoveEventListener(EventNames.Reset, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Resized
        {
            add { AddEventListener(EventNames.Resize, value); }
            remove { RemoveEventListener(EventNames.Resize, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Scrolled
        {
            add { AddEventListener(EventNames.Scroll, value); }
            remove { RemoveEventListener(EventNames.Scroll, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Seeked
        {
            add { AddEventListener(EventNames.Seeked, value); }
            remove { RemoveEventListener(EventNames.Seeked, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Seeking
        {
            add { AddEventListener(EventNames.Seeking, value); }
            remove { RemoveEventListener(EventNames.Seeking, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Selected
        {
            add { AddEventListener(EventNames.Select, value); }
            remove { RemoveEventListener(EventNames.Select, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Shown
        {
            add { AddEventListener(EventNames.Show, value); }
            remove { RemoveEventListener(EventNames.Show, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Stalled
        {
            add { AddEventListener(EventNames.Stalled, value); }
            remove { RemoveEventListener(EventNames.Stalled, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Submitted
        {
            add { AddEventListener(EventNames.Submit, value); }
            remove { RemoveEventListener(EventNames.Submit, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Suspended
        {
            add { AddEventListener(EventNames.Suspend, value); }
            remove { RemoveEventListener(EventNames.Suspend, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler TimeUpdated
        {
            add { AddEventListener(EventNames.TimeUpdate, value); }
            remove { RemoveEventListener(EventNames.TimeUpdate, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Toggled
        {
            add { AddEventListener(EventNames.Toggle, value); }
            remove { RemoveEventListener(EventNames.Toggle, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler VolumeChanged
        {
            add { AddEventListener(EventNames.VolumeChange, value); }
            remove { RemoveEventListener(EventNames.VolumeChange, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler BeforeToggle
        {
            add { AddEventListener(EventNames.BeforeToggle, value); }
            remove { RemoveEventListener(EventNames.BeforeToggle, value); }
        }

        /// <inheritdoc />
        public event DomEventHandler Waiting
        {
            add { AddEventListener(EventNames.Waiting, value); }
            remove { RemoveEventListener(EventNames.Waiting, value); }
        }

        #endregion

        #region ctor

        /// <inheritdoc />
        public HtmlElement(Document owner, String localName, String? prefix = null, NodeFlags flags = NodeFlags.None)
            : base(owner, Combine(prefix, localName), localName, prefix, NamespaceNames.HtmlUri, flags | NodeFlags.HtmlMember)
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc />
        public Boolean IsHidden
        {
            get => this.GetBoolAttribute(AttributeNames.Hidden);
            set => this.SetBoolAttribute(AttributeNames.Hidden, value);
        }

        /// <inheritdoc />
        public IHtmlMenuElement? ContextMenu
        {
            get
            {
                if (_menu is null)
                {
                    var id = this.GetOwnAttribute(AttributeNames.ContextMenu);

                    if (id is { Length: > 0 })
                    {
                        return Owner.GetElementById(id) as IHtmlMenuElement;
                    }
                }

                return _menu;
            }
            set => _menu = value;
        }

        /// <inheritdoc />
        public ISettableTokenList DropZone
        {
            get
            {
                if (_dropZone is null)
                {
                    _dropZone = new SettableTokenList(this.GetOwnAttribute(AttributeNames.DropZone));
                    _dropZone.Changed += value => UpdateAttribute(AttributeNames.DropZone, value);
                }

                return _dropZone;
            }
        }

        /// <inheritdoc />
        public Boolean IsDraggable
        {
            get => this.GetOwnAttribute(AttributeNames.Draggable).ToBoolean(false);
            set => this.SetOwnAttribute(AttributeNames.Draggable, value.ToString());
        }

        /// <inheritdoc />
        public String? AccessKey
        {
            get => this.GetOwnAttribute(AttributeNames.AccessKey) ?? String.Empty;
            set => this.SetOwnAttribute(AttributeNames.AccessKey, value);
        }

        /// <inheritdoc />
        public String? AccessKeyLabel => AccessKey;

        /// <inheritdoc />
        public String? Language
        {
            get => this.GetOwnAttribute(AttributeNames.Lang) ?? GetDefaultLanguage();
            set => this.SetOwnAttribute(AttributeNames.Lang, value);
        }

        /// <inheritdoc />
        public String? Title
        {
            get => this.GetOwnAttribute(AttributeNames.Title) ?? String.Empty;
            set => this.SetOwnAttribute(AttributeNames.Title, value);
        }

        /// <inheritdoc />
        public String? Direction
        {
            get => this.GetOwnAttribute(AttributeNames.Dir) ?? String.Empty;
            set => this.SetOwnAttribute(AttributeNames.Dir, value);
        }

        /// <inheritdoc />
        public Boolean IsSpellChecked
        {
            get => this.GetOwnAttribute(AttributeNames.Spellcheck).ToBoolean(false);
            set => this.SetOwnAttribute(AttributeNames.Spellcheck, value.ToString());
        }

        /// <inheritdoc />
        public Int32 TabIndex
        {
            get => this.GetOwnAttribute(AttributeNames.TabIndex).ToInteger(0);
            set => this.SetOwnAttribute(AttributeNames.TabIndex, value.ToString());
        }

        /// <inheritdoc />
        public IStringMap Dataset => _dataset ??= new StringMap("data-", this);

        /// <inheritdoc />
        public String? ContentEditable
        {
            get => this.GetOwnAttribute(AttributeNames.ContentEditable);
            set => this.SetOwnAttribute(AttributeNames.ContentEditable, value);
        }

        /// <inheritdoc />
        public Boolean IsContentEditable
        {
            get
            {
                IHtmlElement? current = this;

                while (current is not null)
                {
                    var value = current.ContentEditable.ToEnum(ContentEditableMode.Inherited);

                    if (value == ContentEditableMode.True)
                    {
                        return true;
                    }

                    if (value != ContentEditableMode.Inherited)
                    {
                        return false;
                    }

                    current = current.ParentElement as IHtmlElement;
                }

                return false;
            }
        }

        /// <inheritdoc />
        public Boolean IsTranslated
        {
            get => this.GetOwnAttribute(AttributeNames.Translate).ToEnum(SimpleChoice.Yes) == SimpleChoice.Yes;
            set => this.SetOwnAttribute(AttributeNames.Translate, value ? Keywords.Yes : Keywords.No);
        }

        #endregion

        #region Methods

        /// <inheritdoc />
        public override IElement ParseSubtree(String html) => this.ParseHtmlSubtree(html);

        /// <inheritdoc />
        public void DoSpellCheck()
        {
            var spellcheck = Context?.GetSpellCheck(Language!);

            if (spellcheck != null)
            {
                //TODO
                //Go through all elements, finding single text nodes, then split
                //on word boundaries etc.
                //Finally check the single words, one by one.
                //Provide additional information on the Text Nodes which words
                //(if any) have errors.
            }
        }

        /// <inheritdoc />
        public void DoClick() => RunClick();

        /// <inheritdoc />
        public virtual void DoFocus()
        {
            // Any element with a valid tabindex is a focusable area; elements that are focusable
            // without one (links, form controls) widen this in their own override.
            if (HasValidTabIndex())
            {
                IsFocused = true;
            }
        }

        /// <inheritdoc />
        public virtual void DoBlur()
        {
            if (IsFocused)
            {
                IsFocused = false;
            }
        }

        /// <inheritdoc />
        public override Node Clone(Document owner, Boolean deep)
        {
            var factory = Context!.GetFactory<IElementFactory<Document, HtmlElement>>();
            var node = factory.Create(owner, LocalName, Prefix);
            CloneElement(node, owner, deep);
            return node;
        }

        #endregion

        #region Internal Methods

        internal void UpdateDropZone() => _dropZone?.Update(this.GetOwnAttribute(AttributeNames.DropZone));

        #endregion

        #region Helpers

        /// <summary>
        /// Fires the click event and, unless a listener canceled it, runs the element's
        /// activation behavior (navigation, form submission, ...). For the click a script
        /// dispatched (and its target), that one is dispatched instead of firing a new one.
        /// </summary>
        internal virtual Task ClickAsync(Boolean immediate, Event? dispatched = null, IEventTarget? target = null) =>
            IsClickedCancelled(immediate, dispatched, target);

        /// <summary>
        /// Gets if a click on the element (or one bubbling to it) does something, which is what
        /// overriding <see cref="ClickAsync(Boolean, Event, IEventTarget)"/> does.
        /// </summary>
        internal virtual Boolean HasActivationBehavior => false;

        /// <summary>
        /// Finds the element whose activation behavior a click at the target runs: the target, or
        /// for a bubbling click the closest ancestor having one.
        /// https://dom.spec.whatwg.org/#concept-event-dispatch
        /// </summary>
        internal static HtmlElement? FindActivationTarget(IEventTarget target, Boolean bubbles)
        {
            if (target is HtmlElement { HasActivationBehavior: true } element)
            {
                return element;
            }
            else if (bubbles && target is Node node)
            {
                for (var parent = node.Parent; parent is not null; parent = parent.Parent)
                {
                    if (parent is HtmlElement { HasActivationBehavior: true } ancestor)
                    {
                        return ancestor;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Runs the activation of the element for a click a script dispatched at the target, which
        /// is dispatched in place of the one the element would fire itself.
        /// </summary>
        internal void ActivateWith(Event click, IEventTarget target) => RunClick(click, target);

        private Boolean HasValidTabIndex()
        {
            var value = this.GetOwnAttribute(AttributeNames.TabIndex);
            return value is not null && Int32.TryParse(value.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _);
        }

        /// <summary>
        /// DoClick is void for the DOM's click(), so nobody can observe the activation it starts.
        /// A failure there (a throwing requester, say) must not escape an async void, where it
        /// would be rethrown on the thread pool and take the process down; it is reported as a
        /// context error instead. Hosts that want to await or catch it use DoClickAsync.
        /// </summary>
        private async void RunClick(Event? dispatched = null, IEventTarget? target = null)
        {
            try
            {
                // click() dispatches the event synchronously (a script sees its listeners run
                // before click() returns), the activation behavior may continue later
                var task = ClickAsync(true, dispatched, target);
                await task.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Context?.TrackError(ex);
            }
        }

        /// <inheritdoc />
        protected Task<Boolean> IsClickedCancelled(Boolean immediate) => IsClickedCancelled(immediate, null, null);

        /// <summary>
        /// Fires the click event, or dispatches the one a script dispatched at its target, and
        /// gives if a listener canceled it.
        /// </summary>
        internal Task<Boolean> IsClickedCancelled(Boolean immediate, Event? dispatched, IEventTarget? target)
        {
            if (dispatched is not null)
            {
                return Task.FromResult(dispatched.Dispatch(target ?? this));
            }
            else if (immediate)
            {
                return Task.FromResult(FireClick());
            }

            return Owner.QueueTaskAsync(_ => FireClick());
        }

        private Boolean FireClick() =>
            this.Fire<MouseEvent>(m =>
                m.Init(EventNames.Click, true, true, Owner.DefaultView, 0, 0, 0, 0, 0, false, false, false, false, MouseButton.Primary, this));

        /// <inheritdoc />
        protected IHtmlFormElement? GetAssignedForm()
        {
            var parent = Parent as INode;

            while (parent != null && parent is IHtmlFormElement == false)
            {
                parent = parent.ParentElement;
            }

            if (parent is null)
            {
                var formid = this.GetOwnAttribute(AttributeNames.Form);
                var owner = Owner;

                if (owner is null || String.IsNullOrEmpty(formid))
                {
                    return null;
                }

                parent = owner.GetElementById(formid!);
            }

            return parent as IHtmlFormElement;
        }

        private String? GetDefaultLanguage()
        {
            var last = this;
            var current = ParentElement;

            while (current is HtmlElement parent)
            {
                var lang = parent.GetOwnAttribute(AttributeNames.Lang);

                if (lang is not null)
                {
                    return lang;
                }

                last = parent;
                current = parent.ParentElement;
            }

            return current is IHtmlElement htmlParent ? htmlParent.Language : last.Context!.GetLanguage();
        }

        private static String Combine(String? prefix, String localName) => (prefix is not null ? String.Concat(prefix, ":", localName) : localName).ToUpperInvariant();

        #endregion

    }
}
