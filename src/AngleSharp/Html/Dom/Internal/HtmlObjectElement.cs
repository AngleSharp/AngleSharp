namespace AngleSharp.Html.Dom
{
    using AngleSharp.Dom;
    using AngleSharp.Io;
    using AngleSharp.Io.Processors;
    using AngleSharp.Text;
    using System;

    /// <summary>
    /// Represents the HTML object element.
    /// </summary>
    sealed class HtmlObjectElement : HtmlFormControlElement, IHtmlObjectElement, IConnectedResourceElement
    {
        #region Fields

        private readonly ObjectRequestProcessor _request;
        private Boolean _isSetUp;

        #endregion

        #region ctor
        
        public HtmlObjectElement(Document owner, String? prefix = null)
            : base(owner, TagNames.Object, prefix, NodeFlags.Scoped)
        {
            _request = new ObjectRequestProcessor(owner.Context);
            owner.HasConnectedResourceElements = true;
        }

        #endregion

        #region Properties

        public IDownload? CurrentDownload => _request?.Download;

        public String? Source
        {
            get => this.GetUrlAttribute(AttributeNames.Data);
            set => this.SetOwnAttribute(AttributeNames.Data, value);
        }

        public String? Type
        {
            get => this.GetOwnAttribute(AttributeNames.Type);
            set => this.SetOwnAttribute(AttributeNames.Type, value);
        }

        public Boolean TypeMustMatch
        {
            get => this.GetBoolAttribute(AttributeNames.TypeMustMatch);
            set => this.SetBoolAttribute(AttributeNames.TypeMustMatch, value);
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

        public Int32 OriginalWidth => _request?.Width ?? 0;

        public Int32 OriginalHeight => _request?.Height ?? 0;

        public IDocument? ContentDocument => null;

        public IWindow? ContentWindow => null;

        #endregion

        #region Methods

        protected override Boolean CanBeValidated()
        {
            return false;
        }

        #endregion

        #region Internal Methods

        internal override void SetupElement()
        {
            base.SetupElement();
            _isSetUp = true;
            UpdateSource(this.GetOwnAttribute(AttributeNames.Data));
        }

        /// <summary>
        /// The resource is only fetched while the element is in a document (HTML 4.8.3/4.8.4),
        /// e.g. once innerHTML put it there.
        /// </summary>
        void IConnectedResourceElement.OnConnected()
        {
            if (_isSetUp)
            {
                UpdateSource(this.GetOwnAttribute(AttributeNames.Data));
            }
        }

        protected override void NodeIsAdopted(Document oldDocument)
        {
            base.NodeIsAdopted(oldDocument);
            Owner.HasConnectedResourceElements = true;
        }

        internal void UpdateSource(String? value)
    {
            if (value != null && this.IsInLoadingTree())
            {
                var url = new Url(Source!);
                this.Process(_request, url);
            }
        }

        #endregion
    }
}
