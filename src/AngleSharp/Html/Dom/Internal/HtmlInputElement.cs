namespace AngleSharp.Html.Dom
{
    using AngleSharp.Dom;
    using AngleSharp.Dom.Events;
    using AngleSharp.Html;
    using AngleSharp.Html.InputTypes;
    using AngleSharp.Io.Dom;
    using AngleSharp.Text;
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.CodeAnalysis;
    using System.Runtime.CompilerServices;
    using System.Threading.Tasks;

    /// <summary>
    /// Represents an HTML input element.
    /// </summary>
    sealed class HtmlInputElement : HtmlTextFormControlElement, IHtmlInputElement
    {
        #region Fields

        private static readonly ConditionalWeakTable<Document, DocumentRadios> _checkedRadios = new();
        private BaseInputType? _type;
        private Boolean? _checked;
        private Boolean _isCheckingRawValue;
        private Boolean _uncheckedByGroup;
        // Where this is listed as a checked radio button, if it is
        private CheckedRadios? _radios;
        private Boolean _isSettingUp;

        #endregion

        #region ctor

        public HtmlInputElement(Document owner, String? prefix = null)
            : base(owner, TagNames.Input, prefix, NodeFlags.SelfClosing)
        {
        }

        #endregion

        #region Properties

        public override String DefaultValue
        {
            get => this.GetOwnAttribute(AttributeNames.Value) ?? String.Empty;
            set => this.SetOwnAttribute(AttributeNames.Value, value);
        }

        public Boolean IsDefaultChecked
        {
            get => this.GetBoolAttribute(AttributeNames.Checked);
            set => this.SetBoolAttribute(AttributeNames.Checked, value);
        }

        public Boolean IsChecked
        {
            get => _checked ?? (IsDefaultChecked && !_uncheckedByGroup);
            set
            {
                _checked = value;
                UpdateRadioGroup();
            }
        }

        public String Type
        {
            get => _type!.Name;
            set => this.SetOwnAttribute(AttributeNames.Type, value);
        }

        public Boolean IsIndeterminate
        {
            get;
            set;
        }

        public Boolean IsMultiple
        {
            get => this.GetBoolAttribute(AttributeNames.Multiple);
            set => this.SetBoolAttribute(AttributeNames.Multiple, value);
        }

        public DateTime? ValueAsDate
        {
            get => _type!.ConvertToDate(Value);
            set
            {
                if (value is null)
                {
                    Value = String.Empty;
                }
                else
                {
                    Value = _type!.ConvertFromDate(value.Value);
                }
            }
        }

        public Double ValueAsNumber
        {
            get => _type!.ConvertToNumber(Value) ?? Double.NaN;
            set
            {
                if (Double.IsInfinity(value))
                {
                    throw new DomException(DomError.TypeMismatch);
                }

                if (Double.IsNaN(value))
                {
                    Value = String.Empty;
                }
                else
                {
                    Value = _type!.ConvertFromNumber(value);
                }
            }
        }

        public String? FormAction
        {
            get => this.GetOwnAttribute(AttributeNames.FormAction) ?? Owner?.DocumentUri;
            set => this.SetOwnAttribute(AttributeNames.FormAction, value);
        }

        public String FormEncType
        {
            get => this.GetOwnAttribute(AttributeNames.FormEncType).ToEncodingType() ?? String.Empty;
            set => this.SetOwnAttribute(AttributeNames.FormEncType, value);
        }

        public String FormMethod
        {
            get => this.GetOwnAttribute(AttributeNames.FormMethod).ToFormMethod() ?? String.Empty;
            set => this.SetOwnAttribute(AttributeNames.FormMethod, value);
        }

        public Boolean FormNoValidate
        {
            get => this.GetBoolAttribute(AttributeNames.FormNoValidate);
            set => this.SetBoolAttribute(AttributeNames.FormNoValidate, value);
        }

        [AllowNull]
        public String FormTarget
        {
            get => this.GetOwnAttribute(AttributeNames.FormTarget) ?? String.Empty;
            set => this.SetOwnAttribute(AttributeNames.FormTarget, value);
        }

        public String? Accept
        {
            get => this.GetOwnAttribute(AttributeNames.Accept);
            set => this.SetOwnAttribute(AttributeNames.Accept, value);
        }

        public Alignment Align
        {
            get => this.GetOwnAttribute(AttributeNames.Align).ToEnum(Alignment.Left);
            set => this.SetOwnAttribute(AttributeNames.Align, value.ToString());
        }

        public String? AlternativeText
        {
            get => this.GetOwnAttribute(AttributeNames.Alt);
            set => this.SetOwnAttribute(AttributeNames.Alt, value);
        }

        public String? Autocomplete
        {
            get => this.GetOwnAttribute(AttributeNames.AutoComplete);
            set => this.SetOwnAttribute(AttributeNames.AutoComplete, value);
        }

        public IFileList? Files
        {
            get
            {
                var type = _type as FileInputType;
                return type?.Files;
            }
        }

        public IHtmlDataListElement? List
        {
            get
            {
                var list = this.GetOwnAttribute(AttributeNames.List);

                if (list is { Length: > 0 })
                {
                    var element = Owner?.GetElementById(list);
                    return element as IHtmlDataListElement;
                }

                return null;
            }
        }

        public String? Maximum
        {
            get => this.GetOwnAttribute(AttributeNames.Max);
            set => this.SetOwnAttribute(AttributeNames.Max, value);
        }

        public String? Minimum
        {
            get => this.GetOwnAttribute(AttributeNames.Min);
            set => this.SetOwnAttribute(AttributeNames.Min, value);
        }

        public String? Pattern
        {
            get => this.GetOwnAttribute(AttributeNames.Pattern);
            set => this.SetOwnAttribute(AttributeNames.Pattern, value);
        }

        public Int32 Size
        {
            get => this.GetOwnAttribute(AttributeNames.Size).ToInteger(20);
            set => this.SetOwnAttribute(AttributeNames.Size, value.ToString());
        }

        public String? Source
        {
            get => this.GetOwnAttribute(AttributeNames.Src);
            set => this.SetOwnAttribute(AttributeNames.Src, value);
        }

        public String? Step
        {
            get => this.GetOwnAttribute(AttributeNames.Step);
            set => this.SetOwnAttribute(AttributeNames.Step, value);
        }

        public String? UseMap
        {
            get => this.GetOwnAttribute(AttributeNames.UseMap);
            set => this.SetOwnAttribute(AttributeNames.UseMap, value);
        }

        public Int32 DisplayWidth
        {
            get => this.GetOwnAttribute(AttributeNames.Width).ToInteger(OriginalWidth);
            set => this.SetOwnAttribute(AttributeNames.Width, value.ToString());
        }

        public Int32 DisplayHeight
        {
            get => this.GetOwnAttribute(AttributeNames.Height).ToInteger(OriginalHeight);
            set => this.SetOwnAttribute(AttributeNames.Height, value.ToString());
        }

        public Int32 OriginalWidth
        {
            get
            {
                var type = _type as ImageInputType;
                return type?.Width ?? 0;
            }
        }

        public Int32 OriginalHeight
        {
            get
            {
                var type = _type as ImageInputType;
                return type?.Height ?? 0;
            }
        }

        #endregion

        #region Design properties

        internal Boolean IsVisited
        {
            get;
            set;
        }

        internal Boolean IsActive
        {
            get;
            set;
        }

        #endregion

        #region Methods

        public sealed override Node Clone(Document owner, Boolean deep)
        {
            var node = (HtmlInputElement)base.Clone(owner, deep);
            node._checked = _checked;
            node._uncheckedByGroup = _uncheckedByGroup;
            node.IsIndeterminate = IsIndeterminate;
            node.UpdateType(_type!.Name);
            return node;
        }

        internal override Boolean HasActivationBehavior =>
            Type.IsOneOf(InputTypeNames.Checkbox, InputTypeNames.Radio, InputTypeNames.Submit, InputTypeNames.Image) ||
            Type.IsOneOf(InputTypeNames.Reset, InputTypeNames.Button);

        internal override async Task ClickAsync(Boolean immediate, Event? dispatched = null, IEventTarget? target = null)
        {
            // the legacy-pre-activation behavior: a checkbox or radio button is checked before
            // the listeners see the click, and goes back if one of them cancels it
            var isCheckbox = Type.Is(InputTypeNames.Checkbox);
            var isRadio = Type.Is(InputTypeNames.Radio);
            var wasChecked = IsChecked;
            var wasIndeterminate = IsIndeterminate;

            if (isCheckbox)
            {
                IsChecked = !wasChecked;
                IsIndeterminate = false;
            }
            else if (isRadio)
            {
                IsChecked = true;
            }

            var cancelled = await IsClickedCancelled(immediate, dispatched, target).ConfigureAwait(false);

            if (isCheckbox || isRadio)
            {
                if (cancelled)
                {
                    IsChecked = wasChecked;
                    IsIndeterminate = wasIndeterminate;
                }
                else if (wasChecked != IsChecked)
                {
                    this.FireSimpleEvent(EventNames.Input, bubble: true);
                    this.FireSimpleEvent(EventNames.Change, bubble: true);
                }

                return;
            }

            var form = Form;

            if (!cancelled && form != null)
            {
                var type = Type;

                if (type.IsOneOf(InputTypeNames.Submit, InputTypeNames.Image))
                {
                    await HtmlFormMemberExtensions.RequestSubmitAsync(form, this).ConfigureAwait(false);
                }
                else if (type.Is(InputTypeNames.Reset))
                {
                    form.Reset();
                }
            }
        }

        internal override FormControlState SaveControlState() =>
            new(Name!, Type, Value);

        internal override void RestoreFormControlState(FormControlState state)
        {
            if (state.Type.Is(Type) && state.Name.Is(Name))
            {
                Value = state.Value;
            }
        }

        public void StepUp(Int32 n = 1) => _type!.DoStep(n);

        public void StepDown(Int32 n = 1) => _type!.DoStep(-n);

        /// <inheritdoc />
        public override void DoFocus()
        {
            // A hidden input is never focusable, matching how a real browser treats it (it is not
            // even rendered) - every other type defers to the shared text-form-control behavior
            // (disabled-state check, then IsFocused = true).
            if (!Type.Is(InputTypeNames.Hidden))
            {
                base.DoFocus();
            }
        }

        #endregion

        #region Internal Methods

        internal override void SetupElement()
        {
            // The attributes are reported one by one, but the group is only known with all of them
            _isSettingUp = true;
            base.SetupElement();
            var type = this.GetOwnAttribute(AttributeNames.Type);
            UpdateType(type!);
            _isSettingUp = false;
            UpdateRadioGroup(isNew: true);
        }

        internal void UpdateType(String value)
        {
            _type = Context.GetFactory<IInputTypeFactory>().Create(this, value);
            TrackCheckedRadio();
        }

        internal void UpdateName() => TrackCheckedRadio();

        internal void UpdateCheckedness()
        {
            if (_checked is null && !_isSettingUp)
            {
                _uncheckedByGroup = false;
                UpdateRadioGroup();
            }
        }

        #endregion

        #region Helpers

        protected override String SanitizeValue(String value) =>
            _type is null || _isCheckingRawValue ? value : _type.Sanitize(value);

        internal override void ConstructDataSet(FormDataSet dataSet, IHtmlElement submitter)
        {
            if (_type!.IsAppendingData(submitter))
            {
                _type.ConstructDataSet(dataSet);
            }
        }

        internal override void Reset()
        {
            base.Reset();
            _checked = null;
            _uncheckedByGroup = false;
            UpdateType(Type);
            UpdateRadioGroup();
        }

        protected override void NodeIsAdopted(Document oldDocument) => TrackCheckedRadio();

        private Boolean IsCheckedRadio(String? name) =>
            _type?.Name == InputTypeNames.Radio && !String.IsNullOrEmpty(name) && IsChecked;

        private void UpdateRadioGroup(Boolean isNew = false)
        {
            var name = Name;

            if (IsCheckedRadio(name))
            {
                _checkedRadios.GetOrCreateValue(Owner).Check(this, name!, isNew);
            }
        }

        // A checked radio button has to be found by the ones that get checked later on. This is
        // necessary whenever it may have become one, or one of another name or document.
        private void TrackCheckedRadio()
        {
            var name = Name;

            if (!_isSettingUp && IsCheckedRadio(name))
            {
                _checkedRadios.GetOrCreateValue(Owner).Track(this, name!);
            }
        }

        // During parsing, template children have not yet moved into the content fragment.
        private INode RadioGroupRoot =>
            this.GetAncestor<HtmlTemplateElement>() is { IsParsingContent: true } template ? template : this.GetRoot();

        /// <summary>
        /// The checked radio buttons of a document by their name. Checking one only has to look
        /// at these to find the one it replaces, not at all inputs of the document.
        /// </summary>
        private sealed class DocumentRadios
        {
            private readonly Dictionary<String, CheckedRadios> _names = new(StringComparer.Ordinal);
            private Int32 _cleanupThreshold = 64;

            /// <summary>
            /// Unchecks the others in the group of the given radio button. A new one has just been
            /// set up and is not known to anyone else, which is how all of a parsed document are.
            /// </summary>
            public void Check(HtmlInputElement input, String name, Boolean isNew)
            {
                var radios = GetRadios(name);

                if (isNew)
                {
                    radios.AddNew(input);
                }
                else
                {
                    radios.UncheckOthers(input);
                    radios.Add(input);
                }
            }

            public void Track(HtmlInputElement input, String name) => GetRadios(name).Add(input);

            private CheckedRadios GetRadios(String name)
            {
                if (!_names.TryGetValue(name, out var radios))
                {
                    if (_names.Count >= _cleanupThreshold)
                    {
                        RemoveUnusedNames();
                        _cleanupThreshold = Math.Max(64, _names.Count * 2);
                    }

                    radios = new CheckedRadios(name);
                    _names.Add(name, radios);
                }

                return radios;
            }

            private void RemoveUnusedNames()
            {
                var unused = new List<String>();

                foreach (var entry in _names)
                {
                    if (entry.Value.Clean() == 0)
                    {
                        unused.Add(entry.Key);
                    }
                }

                foreach (var name in unused)
                {
                    _names.Remove(name);
                }
            }
        }

        /// <summary>
        /// The checked radio buttons with the same name, which may still be in different groups.
        /// The ones that have been unchecked, renamed, adopted or collected are left in until
        /// the next time the list is gone through.
        /// </summary>
        private sealed class CheckedRadios(String name)
        {
            private const Int32 GroupingThreshold = 32;

            private readonly List<WeakReference<HtmlInputElement>> _items = [];
            private Int32 _cleanupThreshold = 64;

            // The same by the root of their tree and their form, or the root once more without one.
            // It is there for documents with the same name in any number of forms, where comparing
            // with each of them is quadratic. While parsing, what is in the tree normally stays
            // where it is, so the groups are only used there and are dropped after a mutation.
            private ConditionalWeakTable<INode, Dictionary<INode, List<WeakReference<HtmlInputElement>>>>? _groups;
            private Int64 _version;

            public void Add(HtmlInputElement input)
            {
                if (!ReferenceEquals(input._radios, this))
                {
                    Append(input);
                    _groups = null;
                    _version = -1;
                }
            }

            public void AddNew(HtmlInputElement input)
            {
                if (input.Parent is null)
                {
                    // A clone is on its own until it is inserted, which is a mutation
                    Append(input);
                    return;
                }

                var form = GetForm(input);
                var root = input.RadioGroupRoot;
                var version = input.Owner.MutationVersion;

                // Grouping takes longer than comparing with each one once, so it has to wait until
                // there is a second new one without a mutation in between
                if (_items.Count <= GroupingThreshold || _version != version)
                {
                    _groups = null;
                    _version = version;
                    Uncheck(_items, input, form, root, isNew: true);
                    Append(input);
                }
                else
                {
                    if (_groups is null)
                    {
                        CreateGroups();
                    }

                    UpdateFormless(root);
                    var group = GetGroup(form, root);
                    Uncheck(group, input, form, root, isNew: true, isGroup: true);
                    group.Add(Append(input));
                }
            }

            public void UncheckOthers(HtmlInputElement input) =>
                Uncheck(_items, input, input.Form, input.RadioGroupRoot, isNew: false);

            /// <summary>
            /// Drops the ones that do not belong here any more.
            /// </summary>
            /// <returns>The number of the remaining ones.</returns>
            public Int32 Clean()
            {
                var kept = 0;

                for (var i = 0; i < _items.Count; i++)
                {
                    if (Find(_items[i]) is not null)
                    {
                        _items[kept++] = _items[i];
                    }
                }

                _items.RemoveRange(kept, _items.Count - kept);
                return kept;
            }

            private WeakReference<HtmlInputElement> Append(HtmlInputElement input)
            {
                if (_items.Count >= _cleanupThreshold)
                {
                    _cleanupThreshold = Math.Max(64, Clean() * 2);
                }

                var item = new WeakReference<HtmlInputElement>(input);
                input._radios = this;
                _items.Add(item);
                return item;
            }

            private void Uncheck(List<WeakReference<HtmlInputElement>> items, HtmlInputElement input, IHtmlFormElement? form, INode root, Boolean isNew, Boolean isGroup = false)
            {
                var kept = 0;

                for (var i = 0; i < items.Count; i++)
                {
                    var other = Find(items[i]);

                    if (other is null)
                    {
                        continue;
                    }

                    var otherForm = isNew ? GetForm(other) : other.Form;
                    var otherRoot = other.RadioGroupRoot;

                    if (ReferenceEquals(input, other) || !ReferenceEquals(root, otherRoot) || !ReferenceEquals(form, otherForm))
                    {
                        if (isGroup)
                        {
                            // Misnested tags have moved it somewhere else
                            GetGroup(otherForm, otherRoot).Add(items[i]);
                        }
                        else
                        {
                            items[kept++] = items[i];
                        }

                        continue;
                    }

                    if (other._checked.HasValue)
                    {
                        other._checked = false;
                    }
                    else
                    {
                        other._uncheckedByGroup = true;
                    }

                    other._radios = null;
                }

                items.RemoveRange(kept, items.Count - kept);
            }

            // The form owner, without walking the document under construction for each form attribute
            private static IHtmlFormElement? GetForm(HtmlInputElement input)
            {
                var id = input.GetOwnAttribute(AttributeNames.Form);

                if (!String.IsNullOrEmpty(id) && ReferenceEquals(input.GetRoot(), input.Owner))
                {
                    return input.Owner.FindConstructedElement(id!) as IHtmlFormElement;
                }

                return input.Form;
            }

            private void CreateGroups()
            {
                _groups = new ConditionalWeakTable<INode, Dictionary<INode, List<WeakReference<HtmlInputElement>>>>();

                foreach (var item in _items)
                {
                    if (Find(item) is { } input)
                    {
                        GetGroup(GetForm(input), input.RadioGroupRoot).Add(item);
                    }
                }
            }

            private List<WeakReference<HtmlInputElement>> GetGroup(IHtmlFormElement? form, INode root)
            {
                var forms = _groups!.GetOrCreateValue(root);
                var key = form ?? root;

                if (!forms.TryGetValue(key, out var group))
                {
                    group = [];
                    forms.Add(key, group);
                }

                return group;
            }

            // The form that a form attribute refers to may follow the radio button. There is hardly
            // ever more than one to look at: they are a group, where the last one unchecks the others.
            private void UpdateFormless(INode root)
            {
                var items = GetGroup(null, root);
                var kept = 0;

                for (var i = 0; i < items.Count; i++)
                {
                    var input = Find(items[i]);

                    if (input is null)
                    {
                        continue;
                    }

                    if (input.HasOwnAttribute(AttributeNames.Form) && GetForm(input) is { } form)
                    {
                        GetGroup(form, root).Add(items[i]);
                    }
                    else
                    {
                        items[kept++] = items[i];
                    }
                }

                items.RemoveRange(kept, items.Count - kept);
            }

            private HtmlInputElement? Find(WeakReference<HtmlInputElement> item)
            {
                if (!item.TryGetTarget(out var input) || !ReferenceEquals(input._radios, this))
                {
                    return null;
                }

                if (!input.IsCheckedRadio(name) || !String.Equals(name, input.Name, StringComparison.Ordinal))
                {
                    input._radios = null;
                    return null;
                }

                return input;
            }
        }

        protected override void Check(ValidityState state)
        {
            // the validity is the one of what was given, e.g., a color that isn't one is a bad
            // input, even though the value is sanitized to black
            _isCheckingRawValue = true;

            try
            {
                base.Check(state);
                var result = _type!.Check(state);
                state.Reset(result);
            }
            finally
            {
                _isCheckingRawValue = false;
            }
        }

        protected override Boolean CanBeValidated() =>
            _type!.CanBeValidated && base.CanBeValidated();

        #endregion
    }
}
