namespace AngleSharp.Dom
{
    using AngleSharp.Browser;
    using AngleSharp.Common;
    using AngleSharp.Css.Dom;
    using AngleSharp.Dom.Events;
    using AngleSharp.Html.Dom;
    using AngleSharp.Io;
    using AngleSharp.Mathml.Dom;
    using AngleSharp.Svg.Dom;
    using AngleSharp.Text;
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Runtime.InteropServices;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Html.Construction;
    using Html.Parser;
    using Html.Parser.Tokens.Struct;

    /// <summary>
    /// Represents a document node.
    /// </summary>
    public abstract class Document : Node, IDocument, IConstructableDocument
    {
        #region Fields

        private readonly List<WeakReference> _attachedReferences;
        // The ranges and iterators among them, which every insertion and removal has to adjust. A
        // page may attach a browsing context for each of its frames, so those are kept apart.
        private List<WeakReference>? _attachedPositions;
        private readonly Queue<HtmlScriptElement> _loadingScripts;
        private readonly MutationHost _mutations;
        private readonly IBrowsingContext _context;
        private readonly IEventLoop? _loop;
        private readonly Window _view;
        private readonly IResourceLoader? _loader;
        private readonly Location _location;
        private readonly Object _importedUrisLock = new();

        private TextSource _source;
        private IAttributeObserver[]? _attributeObservers;
        private QuirksMode _quirksMode;
        private Sandboxes _sandbox;
        private Boolean _async;
        private Boolean _designMode;
        private Boolean _shown;
        private Boolean _salvageable;
        private Boolean _firedUnload;
        private DocumentReadyState _ready;
        private IElement? _focus;
        private HtmlAllCollection? _all;
        private HtmlCollection<IHtmlAnchorElement>? _anchors;
        private ChildElementCollection? _children;
        private DomImplementation? _implementation;
        private IStringList? _styleSheetSets;
        private HtmlCollection<IHtmlFormElement>? _forms;
        private HtmlCollection<IHtmlImageElement>? _images;
        private HtmlCollection<IHtmlScriptElement>? _scripts;
        private HtmlCollection<IHtmlEmbedElement>? _plugins;
        private HtmlCollection<IElement>? _commands;
        private HtmlCollection<IElement>? _links;
        private IStyleSheetList? _styleSheets;
        private HtmlBaseElement? _activeBaseElement;
        private Url? _fallbackBaseUrl;
        private HttpStatusCode _statusCode;
        private HashSet<Uri>? _importedUris;
        private Int64 _mutationVersion;
        private StringBuilder? _writtenText;
        private Int32 _insertions;
        private Boolean _isParsingWrittenText;
        private StringCache? _constructionStrings;
        private Int32 _constructionStringCount;
        private ElementIdIndex? _constructionIds;
        private Document? _templateContentsOwner;
        private Boolean _isTemplateContentsOwner;

        #endregion

        #region Events

        /// <inheritdoc />
        public event DomEventHandler ReadyStateChanged
        {
            add { AddEventListener(EventNames.ReadyStateChanged, value); }
            remove { RemoveEventListener(EventNames.ReadyStateChanged, value); }
        }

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
        public event DomEventHandler BeforeToggle
        {
            add { AddEventListener(EventNames.BeforeToggle, value); }
            remove { RemoveEventListener(EventNames.BeforeToggle, value); }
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
        public event DomEventHandler Waiting
        {
            add { AddEventListener(EventNames.Waiting, value); }
            remove { RemoveEventListener(EventNames.Waiting, value); }
        }

        #endregion

        #region ctor

        /// <inheritdoc />
        public Document(IBrowsingContext context, TextSource source)
            : base(null, NodeType.Document)
        {
            Referrer = String.Empty;
            ContentType = MimeTypeNames.ApplicationXml;
            _attachedReferences = [];
            _async = true;
            _designMode = false;
            _firedUnload = false;
            _salvageable = true;
            _shown = false;
            _context = context;
            _source = source;
            _ready = DocumentReadyState.Loading;
            _sandbox = context.Security;
            _quirksMode = QuirksMode.Off;
            _loadingScripts = new Queue<HtmlScriptElement>();
            _location = new Location("about:blank");
            _location.Changed += LocationChanged;
            _view = new Window(this);
            _loader = context.GetService<IResourceLoader>();
            _loop = context.GetService<IEventLoop>()!;
            _mutations = new MutationHost(_loop);
            _statusCode = HttpStatusCode.OK;
        }

        #endregion

        #region Properties

        /// <inheritdoc />
        public TextSource Source => (_source ?? _source as TextSource)!;

        /// <inheritdoc />
        public abstract IEntityProvider Entities
        {
            get;
        }

        /// <inheritdoc />
        public IDocument? ImportAncestor
        {
            get;
            private set;
        }

        /// <inheritdoc />
        public IEventLoop? Loop => _loop;

        /// <summary>
        /// Gets the gate a script holds from running until its load event, so that no
        /// other script runs in between (as with an event loop these are separate tasks).
        /// </summary>
        internal SemaphoreSlim ScriptExecution { get; } = new SemaphoreSlim(1, 1);

        /// <summary>
        /// Gets the number of times text was written into the source while it is parsed.
        /// </summary>
        internal Int32 Insertions => _insertions;

        /// <inheritdoc />
        public String DesignMode
        {
            get => _designMode ? Keywords.On : Keywords.Off;
            set => _designMode = value.Isi(Keywords.On);
        }

        /// <inheritdoc />
        public IHtmlAllCollection All => _all ??= new HtmlAllCollection(this);

        /// <inheritdoc />
        public IHtmlCollection<IHtmlAnchorElement> Anchors => _anchors ??= new HtmlCollection<IHtmlAnchorElement>(this, predicate: IsAnchor);

        /// <inheritdoc />
        public Int32 ChildElementCount => ChildNodes.OfType<Element>().Count();

        /// <inheritdoc />
        public IHtmlCollection<IElement> Children => _children ??= new ChildElementCollection(this);

        /// <inheritdoc />
        public IElement? FirstElementChild
        {
            get
            {
                var children = ChildNodes;
                var n = children.Length;

                for (var i = 0; i < n; i++)
                {
                    if (children[i] is IElement child)
                    {
                        return child;
                    }
                }

                return null;
            }
        }

        /// <inheritdoc />
        public IElement? LastElementChild
        {
            get
            {
                var children = ChildNodes;

                for (var i = children.Length - 1; i >= 0; i--)
                {
                    if (children[i] is IElement child)
                    {
                        return child;
                    }
                }

                return null;
            }
        }

        /// <inheritdoc />
        public Boolean IsAsync => _async;

        /// <inheritdoc />
        public IHtmlScriptElement? CurrentScript { get; internal set; }

        /// <inheritdoc />
        public IImplementation Implementation => _implementation ??= new DomImplementation(this);

        /// <inheritdoc />
        public String? LastModified
        {
            get;
            protected set;
        }

        /// <inheritdoc />
        public IDocumentType Doctype => this.FindChild<DocumentType>()!;

        /// <inheritdoc />
        public String ContentType
        {
            get;
            protected set;
        }

        /// <inheritdoc />
        public DocumentReadyState ReadyState
        {
            get => _ready;
            protected set
            {
                _ready = value;
                this.FireSimpleEvent(EventNames.ReadyStateChanged);
            }
        }

        /// <inheritdoc />
        public IStyleSheetList StyleSheets => _styleSheets ??= this.CreateStyleSheets();

        /// <inheritdoc />
        public IStringList StyleSheetSets => _styleSheetSets ??= this.CreateStyleSheetSets();

        /// <inheritdoc />
        public String Referrer
        {
            get;
            protected set;
        }

        /// <inheritdoc />
        public ILocation Location => _location;

        /// <inheritdoc />
        public String DocumentUri
        {
            get => _location.Href;
            protected set
            {
                _location.Changed -= LocationChanged;
                _location.Href = value;
                _location.Changed += LocationChanged;
            }
        }

        /// <inheritdoc />
        public Url DocumentUrl => _location.Original;

        /// <inheritdoc />
        public IWindow DefaultView => _view;

        /// <inheritdoc />
        public String? Direction
        {
            get => (DocumentElement as IHtmlElement ?? new HtmlHtmlElement(this)).Direction;
            set => (DocumentElement as IHtmlElement ?? new HtmlHtmlElement(this)).Direction = value;
        }

        /// <inheritdoc />
        public String CharacterSet => _source.CurrentEncoding.WebName;

        /// <inheritdoc />
        public abstract IElement DocumentElement
        {
            get;
        }

        /// <inheritdoc />
        public IElement? ActiveElement => All.FirstOrDefault(m => m.IsFocused);

        /// <inheritdoc />
        public String CompatMode => _quirksMode.GetCompatiblity();

        /// <inheritdoc />
        public String Url => _location.Href;

        /// <inheritdoc />
        public IHtmlCollection<IHtmlFormElement> Forms => _forms ??= new HtmlCollection<IHtmlFormElement>(this);

        /// <inheritdoc />
        public IHtmlCollection<IHtmlImageElement> Images => _images ??= new HtmlCollection<IHtmlImageElement>(this);

        /// <inheritdoc />
        public IHtmlCollection<IHtmlScriptElement> Scripts => _scripts ??= new HtmlCollection<IHtmlScriptElement>(this);

        /// <inheritdoc />
        public IHtmlCollection<IHtmlEmbedElement> Plugins => _plugins ??= new HtmlCollection<IHtmlEmbedElement>(this);

        /// <inheritdoc />
        public IHtmlCollection<IElement> Commands => _commands ??= new HtmlCollection<IElement>(this, predicate: IsCommand);

        /// <inheritdoc />
        public IHtmlCollection<IElement> Links => _links ??= new HtmlCollection<IElement>(this, predicate: IsLink);

        /// <inheritdoc />
        public String? Title
        {
            get => GetTitle();
            set => SetTitle(value);
        }

        /// <inheritdoc />
        public IHtmlHeadElement? Head => DocumentElement.FindChild<IHtmlHeadElement>();

        /// <inheritdoc />
        public IHtmlElement? Body
        {
            get
            {
                var root = DocumentElement;

                if (root != null)
                {
                    foreach (var child in root.ChildNodes)
                    {

                        if (child is HtmlBodyElement body)
                        {
                            return body;
                        }


                        if (child is HtmlFrameSetElement frameset)
                        {
                            return frameset;
                        }
                    }
                }

                return null;
            }
            set
            {
                if (value is IHtmlBodyElement == false && value is HtmlFrameSetElement == false)
                {
                    throw new DomException(DomError.HierarchyRequest);
                }

                var body = Body;

                if (body != value)
                {
                    if (body is null)
                    {
                        var root = DocumentElement;

                        if (root is null)
                        {
                            throw new DomException(DomError.HierarchyRequest);
                        }

                        root.AppendChild(value);
                    }
                    else
                    {
                        ReplaceChild(value, body);
                    }
                }
            }
        }

        /// <inheritdoc />
        public IBrowsingContext Context => _context;

        internal IResourceLoader? ResourceLoader => _loader;

        // Typed as the array it already is: through IReadOnlyList a foreach goes via the interface
        // and boxes an enumerator on every attribute change, which is 32 bytes on a path classList
        // now walks too.
        /// <summary>
        /// Turns a piece of token text into the string a node of the tree under construction
        /// keeps: the same instance for the same characters, where the text is short enough for
        /// that to be likely (see <see cref="StringCache"/>).
        /// </summary>
        /// <remarks>
        /// Only for the tree builder, which is the one thing that fills a document from a single
        /// thread and in bulk. The cache is not set up before a few strings were asked for, so
        /// that parsing a small fragment - an innerHTML of a handful of nodes - does not pay for
        /// a table it has no use for; it is dropped when the document has finished loading.
        /// </remarks>
        internal String GetConstructionString(StringOrMemory text, Int32 maximumLength = StringCache.MaximumLength)
        {
            var memory = text.Memory;
            var length = memory.Length;

            // Text that is a string already (a well-known name, or a tokenizer buffering in a
            // StringBuilder) is not backed by an array, and needs nothing done.
            if ((UInt32)(length - 1) < (UInt32)maximumLength && MemoryMarshal.TryGetArray(memory, out var segment))
            {
                var strings = _constructionStrings;

                if (strings is null)
                {
                    if (++_constructionStringCount <= 16)
                    {
                        return memory.ToString();
                    }

                    _constructionStrings = strings = new StringCache();
                }

                return strings.Get(segment.AsSpan());
            }

            return text.ToString();
        }

        /// <summary>
        /// Finds the same element as GetElementById, but without walking the document each time.
        /// </summary>
        /// <remarks>
        /// Only for what is looked up while the document is being built; as with the strings above,
        /// the index is dropped when loading has finished.
        /// </remarks>
        internal Element? FindConstructedElement(String id) => (_constructionIds ??= new ElementIdIndex(this)).Find(id);

        /// <summary>
        /// Has to be called for an element that got its attributes other than by a mutation.
        /// </summary>
        internal void TrackConstructedElement(Element element) => _constructionIds?.Add(element);

        internal IAttributeObserver[] AttributeObservers =>
            _attributeObservers ??= _context.GetServices<IAttributeObserver>().ToArray();

        internal Url? ActiveBaseUrl => _activeBaseElement?.FrozenBaseUrl;

        /// <summary>
        /// Gets or sets the base URL given to the document itself, see <see cref="Node.BaseUrl"/>.
        /// </summary>
        internal Url? ExplicitBaseUrl { get; set; }

        internal Url FallbackBaseUrl => _fallbackBaseUrl ?? DocumentUrl;

        /// <summary>
        /// Gets the inert document the contents of the templates of this document belong to
        /// (HTML 4.12.3). It has the services of this one's browsing context (e.g. the styles of
        /// its elements), but is never shown in it, and its scripts don't run.
        /// </summary>
        internal Document TemplateContentsOwner
        {
            get
            {
                if (_isTemplateContentsOwner)
                {
                    return this;
                }

                if (_templateContentsOwner is null)
                {
                    var inert = new Html.Dom.HtmlDocument(_context);
                    inert._isTemplateContentsOwner = true;
                    // what the contents refer to is still resolved against this document
                    inert._fallbackBaseUrl = new Url(BaseUrl ?? DocumentUrl);
                    _templateContentsOwner = inert;
                }

                return _templateContentsOwner;
            }
        }

        internal void UseBaseUrlOfCreator() => _fallbackBaseUrl = _context.Creator is Node { BaseUrl: Url url } ? new Url(url) : null;

        internal void RefreshBaseUrl(HtmlBaseElement? changedElement = null)
        {
            HtmlBaseElement? firstBase = null;

            foreach (var node in this.GetDescendants())
            {
                if (node is HtmlBaseElement baseElement && baseElement.HasHref && IsInTree(baseElement))
                {
                    firstBase = baseElement;
                    break;
                }
            }

            if (!Object.ReferenceEquals(firstBase, _activeBaseElement) || Object.ReferenceEquals(firstBase, changedElement))
            {
                if (firstBase is not null)
                {
                    firstBase.FreezeBaseUrl();
                }

                _activeBaseElement = firstBase;
            }
        }

        /// <summary>
        /// Updates the base URL after the given element has been set up or got another href.
        /// </summary>
        internal void UpdateBaseUrl(HtmlBaseElement element)
        {
            if (!Object.ReferenceEquals(element, _activeBaseElement))
            {
                ActivateBaseElement(element);
            }
            else if (element.HasHref)
            {
                element.FreezeBaseUrl();
            }
            else
            {
                RefreshBaseUrl();
            }
        }

        /// <summary>
        /// Updates the base URL after the given node has been inserted somewhere.
        /// </summary>
        internal void UpdateBaseUrlForInsertion(Node node)
        {
            if (!node.HasTreeHooks)
            {
                return;
            }

            foreach (var hook in node.GetTreeHooks())
            {
                if (hook is HtmlBaseElement { HasHref: true } element)
                {
                    ActivateBaseElement(element);
                    break;
                }
            }
        }

        /// <summary>
        /// Updates the base URL after the given node has been removed from where it was.
        /// </summary>
        internal void UpdateBaseUrlForRemoval(Node node)
        {
            if (node.HasTreeHooks && _activeBaseElement is not null && !IsInTree(_activeBaseElement))
            {
                RefreshBaseUrl();
            }
        }

        // The active base element is the first one of the document with a href, so another one
        // only has to be compared with it. Looking for the first one again would take a walk over
        // the document for every base element in it.
        private void ActivateBaseElement(HtmlBaseElement element)
        {
            if (!element.HasHref || Object.ReferenceEquals(element, _activeBaseElement) || !IsInTree(element))
            {
                return;
            }

            if (_activeBaseElement is null || element.IsBefore(_activeBaseElement))
            {
                element.FreezeBaseUrl();
                _activeBaseElement = element;
            }
        }

        // What the parser has put into a template that is still open is only there until the
        // template gets closed, hence it is not a part of the document.
        private Boolean IsInTree(HtmlBaseElement element)
        {
            for (Node? ancestor = element.Parent; ancestor is not null; ancestor = ancestor.Parent)
            {
                if (Object.ReferenceEquals(ancestor, this))
                {
                    return true;
                }
                else if (ancestor is HtmlTemplateElement { IsParsingContent: true })
                {
                    return false;
                }
            }

            return false;
        }

        /// <summary>
        /// Gets the mutation version of this document. The value changes whenever the DOM is mutated:
        /// a node is inserted into or removed from this document's tree, an attribute of an element in
        /// that tree is added, removed or given a new value, or the data of a character data node in
        /// it changes. Building the tree in the first place is a parse, not a mutation, and does not
        /// change it.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This answers "may anything have changed since I last looked?" without registering a
        /// <see cref="MutationObserver"/>. It is advanced synchronously with the mutation itself,
        /// costs a single increment and allocates nothing, so two readings that are equal mean
        /// nothing in the document changed in between. The converse does not hold: a differing
        /// reading only means a mutation was attempted, not that the result is different.
        /// </para>
        /// <para>
        /// Compare two readings for equality, not for order or distance. The value is opaque -
        /// neither its magnitude nor the size of a step between two readings carries meaning, a
        /// single API call may advance it more than once, and it may advance for a mutation that
        /// turned out to be a no-op. It is a 64 bit counter and so does not wrap in any realistic
        /// document lifetime, but nothing may be built on that.
        /// </para>
        /// <para>
        /// A parse does not advance it. Building a tree is not mutating one, so the counter of a
        /// freshly parsed document is the value it started at, and it stays there for everything the
        /// tree builder does - including the nodes a script writes with <c>document.write</c>, which
        /// go to the tokenizer rather than to the DOM, and including <c>document.open</c>, which
        /// discards the tree without notification to start another parse. A consumer caching against
        /// this counter must therefore treat a parser boundary as an invalidation point of its own:
        /// a cache is valid across two equal readings of one parsed document, never across the parse
        /// that produced it.
        /// The only thing it advances for is custom elements that were upgraded on the way, which
        /// count as a single change once the parse has finished.
        /// </para>
        /// <para>
        /// It deliberately does not cover a node while it is detached from every document either
        /// (there is no document to version - inserting it later advances the counter of the document
        /// it joins) nor anything derived outside AngleSharp.Core, such as a style sheet an extension
        /// keeps.
        /// </para>
        /// <para>
        /// The DOM is not thread safe, so read this on the thread that owns the document. The
        /// property is deliberately declared here rather than on <see cref="IDocument"/>, which
        /// cannot gain a member without breaking every implementor of it, so reaching it from an
        /// <c>IDocument</c> is a cast: <c>((Document)document).MutationVersion</c>.
        /// </para>
        /// </remarks>
        public Int64 MutationVersion => _mutationVersion;

        /// <summary>
        /// Advances <see cref="MutationVersion"/>. Called from the algorithms that decided a mutation
        /// happened - the tree mutation algorithms on <see cref="Node"/>, the attribute change steps,
        /// the replace data steps - never from the raw operations underneath them, which the tree
        /// builder drives directly for every node of a parsed document.
        /// </summary>
        internal void MarkMutated() => _mutationVersion++;

        /// <inheritdoc />
        public HttpStatusCode StatusCode
        {
            get => _statusCode;
            private set => _statusCode = value;
        }

        /// <inheritdoc />
        public String Cookie
        {
            get => _context.GetCookie(_location.Original);
            set => _context.SetCookie(_location.Original, value);
        }

        /// <inheritdoc />
        public String Domain
        {
            get => String.IsNullOrEmpty(DocumentUri) ? String.Empty : new Uri(DocumentUri).Host;
            set { if (_location is null) { return; } _location.Host = value; }
        }

        /// <inheritdoc />
        public String? Origin => _location.Origin;

        /// <inheritdoc />
        public String? SelectedStyleSheetSet
        {
            get
            {
                var enabled = StyleSheets.GetEnabledStyleSheetSets();
                var enabledName = enabled.FirstOrDefault();
                var others = StyleSheets.Where(m => !String.IsNullOrEmpty(m.Title) && !m.IsDisabled);

                if (enabled.Count() == 1 && !others.Any(m => !m.Title.Is(enabledName)))
                {
                    return enabledName;
                }
                else if (others.Any())
                {
                    return null;
                }

                return String.Empty;
            }
            set
            {
                if (value != null)
                {
                    StyleSheets.EnableStyleSheetSet(value);
                    LastStyleSheetSet = value;
                }
            }
        }

        /// <inheritdoc />
        public String? LastStyleSheetSet
        {
            get;
            private set;
        }

        /// <inheritdoc />
        public String? PreferredStyleSheetSet => All.OfType<IHtmlLinkElement>().Where(m => m.IsPreferred()).Select(m => m.Title).FirstOrDefault();

        /// <inheritdoc />
        public Boolean IsReady => ReadyState == DocumentReadyState.Complete;

        /// <inheritdoc />
        public Boolean IsLoading => ReadyState == DocumentReadyState.Loading;

        #endregion

        #region Internal Properties

        internal MutationHost Mutations => _mutations;

        /// <summary>
        /// Gets whether any <see cref="MutationObserver"/> is registered on this document. A
        /// mutation record is an allocation, and without an observer it is built only to be thrown
        /// away, so the mutating paths check this before constructing one.
        /// </summary>
        internal Boolean HasMutationObservers => _mutations.HasObservers;

        internal QuirksMode QuirksMode
        {
            get => _quirksMode;
            set => _quirksMode = value;
        }

        internal Sandboxes ActiveSandboxing
        {
            get => _sandbox;
            set => _sandbox = value;
        }

        /// <summary>
        /// Gets or sets if scripting is disabled for this document, whatever services its
        /// browsing context has. Lives on the document, as the scripting flag of the spec
        /// does, since the scripts of a document may be inserted long after it was parsed.
        /// </summary>
        internal Boolean IsScriptingDisabled { get; set; }

        /// <summary>
        /// Gets or sets if the document only holds a fragment while it is parsed (e.g. for
        /// innerHTML), before its nodes are adopted by the document of the context element.
        /// Like a document without a browsing context, it fetches no images.
        /// </summary>
        internal Boolean IsFragmentParsing { get; set; }

        /// <summary>
        /// Gets or sets the registry of custom elements, once somebody asked for it.
        /// </summary>
        internal CustomElementRegistry? CustomElements { get; set; }

        internal void AddScript(HtmlScriptElement script)
        {
            _loadingScripts.Enqueue(script);
        }

        internal Boolean IsInBrowsingContext => _context.Active != null;

        internal Boolean IsToBePrinted => false;

        internal IElement? FocusElement => _focus;

        #endregion

        #region Methods

        /// <summary>
        /// Clears the whole document without any notification.
        /// </summary>
        public void Clear() => ReplaceAll(null, true);

        /// <inheritdoc />
        public virtual void Dispose()
        {
            // going away with the document is no removal scripts get to see
            CustomElements = null;
            //Important to fix #45
            Clear();
            _loop?.CancelAll();
            _loadingScripts.Clear();
            _source.Dispose();
            _view?.Dispose();
            ((IConstructableDocument)this).Builder?.Dispose();
        }

        /// <inheritdoc />
        public void EnableStyleSheetsForSet(String name)
        {
            if (name != null)
            {
                StyleSheets.EnableStyleSheetSet(name);
            }
        }

        /// <inheritdoc />
        public IDocument Open(String type = "text/html", String? replace = null)
        {
            if (!ContentType.Is(MimeTypeNames.Html))
            {
                throw new DomException(DomError.InvalidState);
            }

            // what a script does while the parser is running stays part of that parse
            if (IsLoading && CurrentScript is not null)
            {
                return this;
            }

            var responsibleDocument = _context?.Parent?.Active;

            // about:srcdoc and about:blank have no origin of their own, but the one of their creator
            if (responsibleDocument != null && !DocumentUri.StartsWith("about:", StringComparison.Ordinal) && !responsibleDocument.Origin.Is(Origin))
            {
                throw new DomException(DomError.Security);
            }

            if (_writtenText is not null || _firedUnload || _loadingScripts.Count > 0)
            {
                return this;
            }

            // Moved up, i.e., before any destructive action as per #1276
            _source.CurrentEncoding = TextEncoding.Utf8;

            // No unloading (HTML 8.4.2): a script may be calling this from the event loop, which
            // therefore could not run anything that had to be waited for here.
            CancelTasks();
            Abort();
            RemoveEventListeners();

            foreach (var element in this.Descendants<Element>())
            {
                element.RemoveEventListeners();
            }

            // not the event loop's tasks: that ends the loop for good, and with it all of the page
            ReplaceAll(null, suppressObservers: true);
            _ready = DocumentReadyState.Loading;

            var index = type?.IndexOf(Symbols.Semicolon) ?? -1;

            if (type.Isi(Keywords.Replace))
            {
                type = MimeTypeNames.Html;
            }
            else if (index >= 0)
            {
                type = type!.Substring(0, index);
            }

            type = type!.StripLeadingTrailingSpaces();

            if (!type.Isi(MimeTypeNames.Html))
            {
                //Act as if the tokenizer had emitted a start tag token with the tag name "pre" followed by a single
                //U+000A LINE FEED(LF) character, then switch the HTML parser's tokenizer to the PLAINTEXT state.
            }

            ContentType = type;
            _writtenText = new StringBuilder();
            ScheduleParsingOfWrittenText(_writtenText);
            return this;
        }

        // What's written is parsed in one go, which is when this task ends unless close comes first,
        // as a document doesn't have to be closed to show what was written to it.
        private void ScheduleParsingOfWrittenText(StringBuilder text)
        {
            _loop?.Enqueue(() =>
            {
                if (ReferenceEquals(_writtenText, text))
                {
                    ParseWrittenText();
                }
            });
        }

        private void ParseWrittenText()
        {
            var text = _writtenText!.ToString();
            _writtenText = null;
            _isParsingWrittenText = true;

            var previous = _source;
            _source = new TextSource(text);
            previous.Dispose();

            if (this is HtmlDocument document)
            {
                var parser = _context.GetService<IHtmlParser>() as HtmlParser ?? new HtmlParser(_context);
                _ = parser.ParseWrittenTextAsync(document);
            }
        }

        /// <inheritdoc />
        public void Load(String url) => Location.Href = url;

        void IDocument.Close()
        {
            if (_writtenText is not null)
            {
                ParseWrittenText();
            }
            else if (IsLoading)
            {
                FinishLoadingAsync().Wait();
            }
        }

        /// <inheritdoc />
        public void Write(String content)
        {
            if (IsReady)
            {
                Open();
            }

            if (_writtenText is not null)
            {
                _writtenText.Append(content);
            }
            else if (!IsReady)
            {
                if (_source is ITextSource wts)
                {
                    wts.InsertText(content);
                    _insertions++;
                }
            }
        }

        /// <inheritdoc />
        public void WriteLine(String content) => Write(content + Symbols.LineFeed);

        /// <inheritdoc />
        public IHtmlCollection<IElement> GetElementsByName(String name) => new LiveHtmlCollection(this, () =>
        {
            var result = new List<IElement>();
            ChildNodes.GetElementsByName(name, result);
            return new HtmlCollection<IElement>(result);
        });

        /// <inheritdoc />
        public INode Import(INode externalNode, Boolean deep = true)
        {
            if (externalNode.NodeType == NodeType.Document || externalNode is IShadowRoot)
            {
                throw new DomException(DomError.NotSupported);
            }

            // INode.Clone keeps the source document as the owner; the copy has to belong to this one.
            return externalNode is Node node ? node.Clone(this, deep) : externalNode.Clone(deep);
        }

        /// <inheritdoc />
        public INode Adopt(INode externalNode)
        {
            if (externalNode.NodeType == NodeType.Document)
            {
                throw new DomException(DomError.NotSupported);
            }

            this.AdoptNode(externalNode);
            return externalNode;
        }

        /// <inheritdoc />
        public Event CreateEvent(String type)
        {
            var factory = _context.GetFactory<IEventFactory>();
            var ev = factory.Create(type) ?? throw new DomException(DomError.NotSupported);
            return ev;
        }

        /// <inheritdoc />
        public INodeIterator CreateNodeIterator(INode root, FilterSettings settings = FilterSettings.All, NodeFilter? filter = null)
        {
            var iterator = new NodeIterator(root, settings, filter);
            AttachReference(iterator);
            return iterator;
        }

        /// <inheritdoc />
        public ITreeWalker CreateTreeWalker(INode root, FilterSettings settings = FilterSettings.All, NodeFilter? filter = null)
        {
            var walker = new TreeWalker(root, settings, filter);
            AttachReference(walker);
            return walker;
        }

        /// <inheritdoc />
        public IRange CreateRange()
        {
            var range = new Range(this);
            AttachReference(range);
            return range;
        }

        /// <inheritdoc />
        public void Prepend(params INode[] nodes) => this.PrependNodes(nodes);

        /// <inheritdoc />
        public void Append(params INode[] nodes) => this.AppendNodes(nodes);

        /// <inheritdoc />
        public IElement CreateElement(String localName)
        {
            var element = CreateUncustomizedElement(localName);
            CustomElements?.ElementCreated(element);
            return element;
        }

        internal Element CreateUncustomizedElement(String localName)
        {
            if (localName.IsXmlName())
            {
                var factory = _context.GetFactory<IElementFactory<Document, HtmlElement>>();
                var element = factory.Create(this, localName.HtmlLower());
                element.SetupElement();
                return element;
            }

            throw new DomException(DomError.InvalidCharacter);
        }

        /// <inheritdoc />
        public IElement CreateElement(String? namespaceUri, String qualifiedName)
        {
            GetPrefixAndLocalName(qualifiedName, ref namespaceUri, out var prefix, out var localName);

            if (namespaceUri.Is(NamespaceNames.HtmlUri))
            {
                var factory = _context.GetFactory<IElementFactory<Document, HtmlElement>>();
                var element = factory.Create(this, localName, prefix);
                element.SetupElement();
                CustomElements?.ElementCreated(element);
                return element;
            }
            else if (namespaceUri.Is(NamespaceNames.SvgUri))
            {
                var factory = _context.GetFactory<IElementFactory<Document, SvgElement>>();
                var element = factory.Create(this, localName, prefix);
                element.SetupElement();
                return element;
            }
            else if (namespaceUri.Is(NamespaceNames.MathMlUri))
            {
                var factory = _context.GetFactory<IElementFactory<Document, MathElement>>();
                var element = factory.Create(this, localName, prefix);
                element.SetupElement();
                return element;
            }
            else
            {
                var element = new AnyElement(this, localName, prefix, namespaceUri);
                element.SetupElement();
                return element;
            }
        }

        /// <inheritdoc />
        public IComment CreateComment(String data) => new Comment(this, data);

        /// <inheritdoc />
        public IDocumentFragment CreateDocumentFragment() => new DocumentFragment(this);

        /// <inheritdoc />
        public IProcessingInstruction CreateProcessingInstruction(String target, String data)
        {
            if (!target.IsXmlName() || data.Contains("?>"))
            {
                throw new DomException(DomError.InvalidCharacter);
            }

            return new ProcessingInstruction(this, target) { Data = data };
        }

        /// <inheritdoc />
        public IText CreateTextNode(String data) => new TextNode(this, data);

        /// <inheritdoc />
        public IElement? GetElementById(String elementId) => ChildNodes.GetElementById(elementId);

        /// <inheritdoc />
        public IElement? QuerySelector(String selectors) => ChildNodes.QuerySelector(selectors, DocumentElement);

        /// <inheritdoc />
        public IHtmlCollection<IElement> QuerySelectorAll(String selectors) => ChildNodes.QuerySelectorAll(selectors, DocumentElement);

        /// <inheritdoc />
        public IHtmlCollection<IElement> GetElementsByClassName(String classNames) => new LiveHtmlCollection(this, () => ChildNodes.GetElementsByClassName(classNames));

        /// <inheritdoc />
        public IHtmlCollection<IElement> GetElementsByTagName(String tagName) => new LiveHtmlCollection(this, () => ChildNodes.GetElementsByTagName(tagName));

        /// <inheritdoc />
        public IHtmlCollection<IElement> GetElementsByTagName(String? namespaceURI, String tagName) => new LiveHtmlCollection(this, () => ChildNodes.GetElementsByTagName(namespaceURI, tagName));

        /// <inheritdoc />
        public Boolean HasFocus() => Object.ReferenceEquals(_context.Active, this);

        /// <inheritdoc />
        public IAttr CreateAttribute(String localName)
        {
            if (!localName.IsXmlName())
            {
                throw new DomException(DomError.InvalidCharacter);
            }

            return new Attr(localName);
        }

        /// <inheritdoc />
        public IAttr CreateAttribute(String? namespaceUri, String qualifiedName)
        {
            GetPrefixAndLocalName(qualifiedName, ref namespaceUri, out var prefix, out var localName);
            return new Attr(prefix, localName, String.Empty, namespaceUri);
        }

        /// <summary>
        /// Sets the document up with the given parameters.
        /// </summary>
        /// <param name="response">The received response.</param>
        /// <param name="contentType">The content-type.</param>
        /// <param name="importAncestor">The ancestor, if any.</param>
        public void Setup(IResponse response, MimeType contentType, IDocument? importAncestor)
        {
            ContentType = contentType.Content;
            StatusCode = response.StatusCode;
            Referrer = response.Headers.GetOrDefault(HeaderNames.Referer, String.Empty);
            DocumentUri = response.Address!.Href;
            _fallbackBaseUrl = DocumentUri.Is("about:srcdoc") && _context.Creator is Node creator && creator.BaseUrl is Url creatorBaseUrl
                ? new Url(creatorBaseUrl)
                : null;
            Cookie = response.Headers.GetOrDefault(HeaderNames.SetCookie, String.Empty);
            ImportAncestor = importAncestor;
            ReadyState = DocumentReadyState.Loading;
        }

        /// <summary>
        /// Creates a new element in the current namespace from the infos.
        /// </summary>
        /// <param name="name">The name of the new element.</param>
        /// <param name="prefix">The optional prefix to use.</param>
        /// <param name="flags">The optional flags, if any.</param>
        /// <returns>The created element.</returns>
        public abstract Element CreateElementFrom(String name, String prefix, NodeFlags flags = NodeFlags.None);

        /// <summary>
        /// Waits for the given task before raising the load event.
        /// </summary>
        /// <param name="task">The task to wait for.</param>
        public void DelayLoad(Task? task)
        {
            if (!IsReady && task != null && !task.IsCompleted)
            {
                AttachReference(task);
            }
        }

        #endregion

        #region Internal Methods

        /// <summary>
        /// Gets the specified attached references.
        /// </summary>
        /// <typeparam name="T">The type of values to get.</typeparam>
        /// <returns>Gets the enumeration over all values.</returns>
        internal IEnumerable<T> GetAttachedReferences<T>()
            where T : class
        {
            var references = typeof(T) == typeof(Range) || typeof(T) == typeof(IPreInsert) || typeof(T) == typeof(IPreRemove) ? _attachedPositions : _attachedReferences;

            if (references is null)
            {
                yield break;
            }

            foreach (var entry in references)
            {
                if (entry.IsAlive && entry.Target is T entryTarget)
                {
                    yield return entryTarget;
                }
            }
        }

        /// <summary>
        /// Attaches another reference to this document.
        /// </summary>
        /// <param name="value">The value to attach.</param>
        internal void AttachReference(Object value)
        {
            var references = value is IPreInsert or IPreRemove ? _attachedPositions ??= [] : _attachedReferences;
            references.Add(new WeakReference(value));
        }

        /// <summary>
        /// Gets if any range or iterator was ever attached, so a mutation can skip asking for them (an
        /// iterator allocation) in the usual document that has none.
        /// </summary>
        internal Boolean HasAttachedPositions => _attachedPositions is not null;

        /// <summary>
        /// Sets the focus to the provided element, transitioning cleanly away from whichever
        /// element (if any) previously held it - firing <c>blur</c> on the outgoing element and
        /// <c>focus</c> on the incoming one, the same way a real browser fires both halves of a
        /// focus change. This is the single place a focus transition actually happens (every public
        /// entry point, e.g. Element.IsFocused's setter, funnels through here), so it is the only
        /// place that needs to know about both the old and new element at once.
        /// </summary>
        /// <param name="element">The element to focus on, or null to clear focus entirely.</param>
        internal void SetFocus(IElement? element)
        {
            if (!Object.ReferenceEquals(_focus, element))
            {
                var previous = _focus;
                _focus = element;

                previous?.Fire<FocusEvent>(m => m.Init(EventNames.Blur, false, false));
                element?.Fire<FocusEvent>(m => m.Init(EventNames.Focus, false, false));
            }
        }

        /// <summary>
        /// Finishes writing to a document.
        /// </summary>
        internal async Task FinishLoadingAsync()
        {
            // Only the tree builder shares strings and looks up ids, and it is done.
            _constructionStrings = null;
            _constructionStringCount = 0;
            _constructionIds = null;

            var tasks = GetAttachedReferences<Task>().ToArray();
            CustomElements?.ParsingFinished();

            // unlike the first one, this parse replaced a tree somebody may have looked at
            if (_isParsingWrittenText)
            {
                _isParsingWrittenText = false;
                MarkMutated();
            }

            ReadyState = DocumentReadyState.Interactive;

            while (_loadingScripts.Count > 0)
            {
                await this.WaitForReadyAsync().ConfigureAwait(false);
                await _loadingScripts.Dequeue().RunAsync(CancellationToken.None).ConfigureAwait(false);
            }

            this.FireSimpleEvent(EventNames.DomContentLoaded);
            _view.FireSimpleEvent(EventNames.DomContentLoaded);

            await Task.WhenAll(tasks).ConfigureAwait(false);

            // what started loading meanwhile (e.g. the images a renderer showed) is waited for too
            while (GetAttachedReferences<Task>().Where(static task => !task.IsCompleted).ToArray() is { Length: > 0 } pending)
            {
                await Task.WhenAll(pending.Select(static task => task.ContinueWith(static _ => { }, TaskScheduler.Default))).ConfigureAwait(false);
            }

            ReadyState = DocumentReadyState.Complete;

            Body?.FireSimpleEvent(EventNames.Load);
            this.FireSimpleEvent(EventNames.Load);
            _view.FireSimpleEvent(EventNames.Load);

            if (IsInBrowsingContext && !_shown)
            {
                _shown = true;
                this.Fire<PageTransitionEvent>(ev => ev.Init(EventNames.PageShow, false, false, false), _view);
            }

            this.QueueTask(EmptyAppCache);

            if (IsToBePrinted)
            {
                await PrintAsync().ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Potentially prompts the user to unload the document.
        /// </summary>
        /// <returns>True if unload okay, otherwise false.</returns>
        internal async Task<Boolean> PromptToUnloadAsync()
        {
            var descendants = GetAttachedReferences<IBrowsingContext>();

            if (_view.HasEventListener(EventNames.BeforeUnload))
            {
                var unloadEvent = new Event(EventNames.BeforeUnload, bubbles: false, cancelable: true);
                var shouldCancel = await this.QueueTaskAsync(_ => _view.Fire(unloadEvent)).ConfigureAwait(false);

                _salvageable = false;

                if (shouldCancel)
                {
                    var data = new
                    {
                        Document = this,
                        IsCancelled = true,
                    };
                    await _context.InteractAsync(EventNames.ConfirmUnload, data).ConfigureAwait(false);

                    if (data.IsCancelled)
                    {
                        return false;
                    }
                }
            }

            foreach (var descendant in descendants)
            {
                if (descendant.Active is Document active)
                {
                    var result = await active.PromptToUnloadAsync().ConfigureAwait(false);

                    if (!result)
                    {
                        return false;
                    }

                    _salvageable = _salvageable && active._salvageable;
                }
            }

            return true;
        }

        /// <summary>
        /// Unloads the document. For more details, see:
        /// http://www.w3.org/html/wg/drafts/html/CR/browsers.html#unload-a-document
        /// </summary>
        /// <param name="recycle">The recycle parameter.</param>
        internal async Task Unload(Boolean recycle)
        {
            var descendants = GetAttachedReferences<IBrowsingContext>();

            if (_shown)
            {
                _shown = false;
                await this.QueueTaskAsync(_ =>
                {
                    this.Fire<PageTransitionEvent>(ev => ev.Init(EventNames.PageHide, false, false, _salvageable), _view);
                }).ConfigureAwait(false);
            }

            if (_view.HasEventListener(EventNames.Unload))
            {
                if (!_firedUnload)
                {
                    await this.QueueTaskAsync(_ => _view.FireSimpleEvent(EventNames.Unload)).ConfigureAwait(false);
                    _firedUnload = true;
                }

                _salvageable = false;
            }

            CancelTasks();

            foreach (var descendant in descendants)
            {
                if (descendant.Active is Document active)
                {
                    await active.Unload(false).ConfigureAwait(false);
                    _salvageable = _salvageable && active._salvageable;
                }
            }

            if (!recycle && !_salvageable)
            {
                if (_context.Active == this)
                {
                    _context.Active = null;
                }
            }
        }

        #endregion

        #region Commands

        Boolean IDocument.ExecuteCommand(String commandId, Boolean showUserInterface, String value)
        {
            var command = _context.GetCommand(commandId);
            return command?.Execute(this, showUserInterface, value) ?? false;
        }

        Boolean IDocument.IsCommandEnabled(String commandId)
        {
            var command = _context.GetCommand(commandId);
            return command?.IsEnabled(this) ?? false;
        }

        Boolean IDocument.IsCommandIndeterminate(String commandId)
        {
            var command = _context.GetCommand(commandId);
            return command?.IsIndeterminate(this) ?? false;
        }

        Boolean IDocument.IsCommandExecuted(String commandId)
        {
            var command = _context.GetCommand(commandId);
            return command?.IsExecuted(this) ?? false;
        }

        Boolean IDocument.IsCommandSupported(String commandId)
        {
            var command = _context.GetCommand(commandId);
            return command?.IsSupported(this) ?? false;
        }

        String? IDocument.GetCommandValue(String commandId)
        {
            var command = _context.GetCommand(commandId);
            return command?.GetValue(this);
        }

        #endregion

        #region Helpers

        private void Abort(Boolean fromUser = false)
        {
            if (fromUser && Object.ReferenceEquals(_context.Active, this))
            {
                this.QueueTaskAsync(_ => _view.FireSimpleEvent(EventNames.Abort));
            }

            var childContexts = GetAttachedReferences<IBrowsingContext>();

            foreach (var childContext in childContexts)
            {
                if (childContext.Active is Document active)
                {
                    active.Abort(fromUser: false);
                    _salvageable = _salvageable && active._salvageable;
                }
            }

            var downloads = (_loader?.GetDownloads() ?? Enumerable.Empty<IDownload>()).Where(m => !m.IsCompleted);

            foreach (var download in downloads)
            {
                download.Cancel();
                _salvageable = false;
            }
        }

        private void CancelTasks()
        {
            foreach (var task in GetAttachedReferences<CancellationTokenSource>())
            {
                if (!task.IsCancellationRequested)
                {
                    task.Cancel();
                }
            }
        }

        private static Boolean IsCommand(IElement element) => element is IHtmlMenuItemElement or IHtmlButtonElement or IHtmlAnchorElement;

        private static Boolean IsLink(IElement element)
        {
            var isLinkElement = element is IHtmlAnchorElement or IHtmlAreaElement;
            return isLinkElement && element.PeekAttributes().Any(m => m.Name.Is(AttributeNames.Href));
        }

        private static Boolean IsAnchor(IHtmlAnchorElement element) => element.PeekAttributes().Any(m => m.Name.Is(AttributeNames.Name));

        private void EmptyAppCache()
        {
            //TODO
            //If the Document has any pending application cache download
            //process tasks, then queue each such task in the order they were
            //added to the list of pending application cache download process
            //tasks, and then empty the list of pending application cache
            //download process tasks. The task source for these tasks is the
            //networking task source.
        }

        private async Task PrintAsync()
        {
            await this.QueueTaskAsync(_ => this.FireSimpleEvent(EventNames.BeforePrint)).ConfigureAwait(false);
            await _context.InteractAsync(EventNames.Print, new { Document = this }).ConfigureAwait(false);
            await this.QueueTaskAsync(_ => this.FireSimpleEvent(EventNames.AfterPrint)).ConfigureAwait(false);
        }

        private async void LocationChanged(Object? sender, Location.ChangedEventArgs e)
        {
            if (e.IsHashChanged)
            {
                var ev = new HashChangedEvent();
                ev.Init(EventNames.HashChange, false, false, e.PreviousLocation, e.CurrentLocation);
                ev.IsTrusted = true;
                this.QueueTask(() => ev.Dispatch(_view));
            }
            else if (!e.IsReloaded)
            {
                var url = new Url(e.CurrentLocation);
                var request = DocumentRequest.Get(url, source: this, referer: DocumentUri);
                await _context.OpenAsync(request, CancellationToken.None).ConfigureAwait(false);
            }
            else
            {
                var url = _location.Original;
                var request = DocumentRequest.Get(url, source: this, referer: Referrer);
                await _context.OpenAsync(request, CancellationToken.None).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        protected sealed override String? LocateNamespace(String prefix)
        {
            return DocumentElement?.LocateNamespaceFor(prefix);
        }

        /// <inheritdoc />
        protected sealed override String? LocatePrefix(String namespaceUri)
        {
            return DocumentElement?.LocatePrefixFor(namespaceUri);
        }

        /// <inheritdoc />
        protected void CloneDocument(Document document, Boolean deep)
        {
            CloneNode(document, document, deep);
            document._ready = _ready;
            document.Referrer = Referrer;
            document._location.Href = _location.Href;
            document._quirksMode = _quirksMode;
            document._sandbox = _sandbox;
            document.IsScriptingDisabled = IsScriptingDisabled;
            document._async = _async;
            document.ContentType = ContentType;
            document._fallbackBaseUrl = _fallbackBaseUrl is null ? null : new Url(_fallbackBaseUrl);
            document.RefreshBaseUrl(document._activeBaseElement);
        }

        /// <inheritdoc />
        protected virtual String GetTitle() => String.Empty;

        /// <inheritdoc />
        protected abstract void SetTitle(String? value);

        /// <inheritdoc />
        public Boolean AddImportUrl(Uri uri)
        {
            if (uri is null)
            {
                return false;
            }

            IDocument? ancestor = this;

            // see if it has already been imported
            while (ancestor != null)
            {
                if (ancestor.HasImported(uri))
                {
                    return false;
                }

                ancestor = ancestor.ImportAncestor;
            }

            if (_importedUris is null)
            {
                lock (_importedUrisLock)
                {
                    _importedUris = _importedUris ?? [];
                }
            }

            return _importedUris.Add(uri);
        }

        /// <inheritdoc />
        public Boolean HasImported(Uri uri)
        {
            return _importedUris?.Contains(uri) ?? false;
        }
#endregion

        #region Construction

        TextSource IConstructableDocument.Source => _source;

        IDisposable? IConstructableDocument.Builder { get; set; }

        QuirksMode IConstructableDocument.QuirksMode
        {
            get => QuirksMode;
            set => QuirksMode = value;
        }

        IConstructableElement? IConstructableDocument.Head => DocumentElement.FindChild<HtmlHeadElement>();

        IConstructableElement IConstructableDocument.DocumentElement => this.FindChild<HtmlHtmlElement>()!;

        void IConstructableDocument.PerformMicrotaskCheckpoint()
        {
            this.PerformMicrotaskCheckpoint();
        }

        void IConstructableDocument.ProvideStableState()
        {
            this.ProvideStableState();
        }

        void IConstructableDocument.AddComment(ref StructHtmlToken token)
        {
            HtmlDomBuilderExtensions.AddComment(this, ref token);
        }

        void IConstructableDocument.TrackError(Exception exception)
        {
            Context.TrackError(exception);
        }

        Task IConstructableDocument.WaitForReadyAsync(CancellationToken cancelToken)
        {
            return this.WaitForReadyAsync();
        }

        void IConstructableDocument.ApplyManifest()
        {
            this.ApplyManifest();
        }

        Boolean IConstructableDocument.IsLoading => IsLoading;

        Task IConstructableDocument.FinishLoadingAsync()
        {
            return this.FinishLoadingAsync();
        }

        #endregion

    }
}
