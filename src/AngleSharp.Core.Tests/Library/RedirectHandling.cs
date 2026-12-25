namespace AngleSharp.Core.Tests.Library
{
    using AngleSharp.Dom;
    using AngleSharp.Io;
    using AngleSharp.Text;
    using NUnit.Framework;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// The loader follows redirects itself, so a 3xx response is read for its headers and replaced
    /// by the next one; nothing else holds it afterwards. A requester that streams keeps the
    /// connection of a response until it is disposed.
    /// </summary>
    [TestFixture]
    public class RedirectHandling
    {
        [Test]
        public async Task FollowedRedirectsAreDisposedAndTheFinalResponseIsRead()
        {
            var found = Redirect(HttpStatusCode.Redirect, "http://a.example/start", "http://a.example/middle");
            var moved = Redirect(HttpStatusCode.MovedPermanently, "http://a.example/middle", "http://a.example/end");
            var ok = Page("http://a.example/end", "<p>end</p>");
            var requester = new ScriptedRequester("http", found, moved, ok);
            var context = BrowsingContext.New(Configuration.Default.With(requester).WithDefaultLoader());

            var document = await context.OpenAsync("http://a.example/start");

            Assert.AreEqual("end", document.QuerySelector("p").TextContent);
            Assert.AreEqual("http://a.example/end", document.Url);
            Assert.IsTrue(found.IsDisposed);
            Assert.IsTrue(moved.IsDisposed);
            Assert.IsTrue(ok.IsDisposed);
        }

        [Test]
        public async Task RedirectToAnUnsupportedSchemeIsReturnedUndisposed()
        {
            var found = Redirect(HttpStatusCode.Redirect, "http://a.example/start", "ftp://a.example/file");
            found.Headers[HeaderNames.SetCookie] = "k=v";
            var requester = new ScriptedRequester("http", found);
            var cookies = new CountingCookies();
            var context = BrowsingContext.New(Configuration.Default.With(requester).With(cookies));
            var loader = new DefaultDocumentLoader(context);

            var response = await loader.FetchAsync(new DocumentRequest(Url.Create("http://a.example/start"))).Task;

            Assert.AreSame(found, response);
            Assert.IsFalse(found.IsDisposed);
            Assert.AreEqual(1, requester.Requests);
            // Its cookie is stored once, not once for every round up to MaxRedirects
            Assert.AreEqual(1, cookies.Stored);
        }

        [Test]
        public void RedirectIsDisposedWhenTheNextRequestFails()
        {
            var found = Redirect(HttpStatusCode.Redirect, "http://a.example/start", "http://a.example/end");
            var requester = new ScriptedRequester("http", found, null);
            var context = BrowsingContext.New(Configuration.Default.With(requester));
            var loader = new DefaultDocumentLoader(context);
            var download = loader.FetchAsync(new DocumentRequest(Url.Create("http://a.example/start")));

            Assert.ThrowsAsync<InvalidOperationException>(() => download.Task);
            Assert.IsTrue(found.IsDisposed);
            Assert.AreEqual(2, requester.Requests);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("http://[invalid")]
        public async Task RedirectWithoutUsableLocationIsReturnedUndisposed(String location)
        {
            var found = new RecordingResponse(HttpStatusCode.Redirect, "http://a.example/start", String.Empty);

            if (location is not null)
            {
                found.Headers[HeaderNames.Location] = location;
            }

            var requester = new ScriptedRequester("http", found);
            var context = BrowsingContext.New(Configuration.Default.With(requester));
            var loader = new DefaultDocumentLoader(context);

            var response = await loader.FetchAsync(new DocumentRequest(Url.Create("http://a.example/start"))).Task;

            Assert.AreSame(found, response);
            Assert.IsFalse(found.IsDisposed);
            Assert.AreEqual(1, requester.Requests);
        }

        [Test]
        public async Task FilterAppliesToTheTargetOfARedirect()
        {
            var found = Redirect(HttpStatusCode.Redirect, "http://a.example/start", "http://internal.example/admin");
            var requester = new ScriptedRequester("http", found, Page("http://internal.example/admin", "secret"));
            var context = BrowsingContext.New(Configuration.Default.With(requester));
            var loader = new DefaultDocumentLoader(context, request => !request.Address.HostName.Is("internal.example"));

            var response = await loader.FetchAsync(new DocumentRequest(Url.Create("http://a.example/start"))).Task;

            Assert.AreSame(found, response);
            Assert.IsFalse(found.IsDisposed);
            Assert.AreEqual(1, requester.Requests);
        }

        [TestCase("http://a.example/end", true)]
        [TestCase("/end", true)]
        [TestCase("http://b.example/end", false)]
        [TestCase("http://a.example:8080/end", false)]
        public async Task AuthorizationIsOnlyKeptWithinTheOrigin(String location, Boolean kept)
        {
            var found = Redirect(HttpStatusCode.TemporaryRedirect, "http://a.example/start", location);
            var requester = new ScriptedRequester("http", found, Page("http://a.example/end", "<p>end</p>"));
            var context = BrowsingContext.New(Configuration.Default.With(requester));
            var loader = new DefaultDocumentLoader(context);
            var request = new DocumentRequest(Url.Create("http://a.example/start"));
            request.Headers["authorization"] = "Basic secret";
            request.Headers["Proxy-Authorization"] = "Basic proxy";

            await loader.FetchAsync(request).Task;

            Assert.AreEqual(2, requester.Received.Count);
            Assert.AreEqual(kept, requester.Received[1].ContainsKey(HeaderNames.Authorization));
            Assert.AreEqual(kept, requester.Received[1].ContainsKey(HeaderNames.ProxyAuthorization));
        }

        [Test]
        public async Task AuthorizationIsNotKeptOnADowngradeToHttp()
        {
            var found = Redirect(HttpStatusCode.TemporaryRedirect, "https://a.example/start", "http://a.example/end");
            var requester = new ScriptedRequester("http", Page("http://a.example/end", "<p>end</p>"));
            var context = BrowsingContext.New(Configuration.Default.With(requester).With(new ScriptedRequester("https", found)));
            var loader = new DefaultDocumentLoader(context);
            var request = new DocumentRequest(Url.Create("https://a.example/start"));
            request.Headers[HeaderNames.Authorization] = "Basic secret";

            await loader.FetchAsync(request).Task;

            Assert.AreEqual(1, requester.Received.Count);
            Assert.IsFalse(requester.Received[0].ContainsKey(HeaderNames.Authorization));
        }

        [Test]
        public void NewRequestDropsHeadersWhateverTheirCase()
        {
            var request = new Request
            {
                Address = Url.Create("http://a.example/form"),
                Method = HttpMethod.Post,
                Content = new MemoryStream(Encoding.UTF8.GetBytes("a=1")),
                Headers = new Dictionary<String, String>
                {
                    ["cookie"] = "k=v",
                    ["content-type"] = "application/x-www-form-urlencoded",
                    ["X-Custom"] = "kept",
                },
            };
            var response = Redirect(HttpStatusCode.RedirectMethod, "http://a.example/form", "/done");

            var next = ExposingLoader.Next(request, response);

            Assert.AreEqual("http://a.example/done", next.Address.Href);
            Assert.AreEqual(HttpMethod.Get, next.Method);
            Assert.IsFalse(next.Headers.ContainsKey("Cookie"));
            Assert.IsFalse(next.Headers.ContainsKey("Content-Type"));
            Assert.AreEqual("kept", next.Headers["x-custom"]);
        }

        [Test]
        public async Task OmittedCredentialsSendAndStoreNoCookies()
        {
            var found = Redirect(HttpStatusCode.Redirect, "http://a.example/start", "http://a.example/end");
            found.Headers[HeaderNames.SetCookie] = "k=v";
            var requester = new ScriptedRequester("http", found, Page("http://a.example/end", "x"));
            var cookies = new CountingCookies("k=v");
            var context = BrowsingContext.New(Configuration.Default.With(requester).With(cookies));
            var loader = new DefaultResourceLoader(context);
            var source = "".ToHtmlDocument().Body;

            await loader.FetchAsync(new ResourceRequest(source, Url.Create("http://a.example/start")) { IsCredentialOmitted = true }).Task;

            Assert.AreEqual(2, requester.Received.Count);
            Assert.IsFalse(requester.Received[0].ContainsKey(HeaderNames.Cookie));
            Assert.IsFalse(requester.Received[1].ContainsKey(HeaderNames.Cookie));
            Assert.AreEqual(0, cookies.Stored);
        }

        [Test]
        public async Task BlockedCookiesAreNotSent()
        {
            var requester = new ScriptedRequester("http", Page("http://a.example/x", "x"));
            var context = BrowsingContext.New(Configuration.Default.With(requester).With(new CountingCookies("k=v")));
            var loader = new DefaultResourceLoader(context);
            var source = "".ToHtmlDocument().Body;

            await loader.FetchAsync(new ResourceRequest(source, Url.Create("http://a.example/x")) { IsCookieBlocked = true }).Task;

            Assert.IsFalse(requester.Received[0].ContainsKey(HeaderNames.Cookie));
        }

        [Test]
        public async Task ManualRedirectIsHandedBack()
        {
            var found = Redirect(HttpStatusCode.Redirect, "http://a.example/start", "http://a.example/end");
            var requester = new ScriptedRequester("http", found, Page("http://a.example/end", "x"));
            var context = BrowsingContext.New(Configuration.Default.With(requester));
            var loader = new DefaultResourceLoader(context);
            var source = "".ToHtmlDocument().Body;

            var response = await loader.FetchAsync(new ResourceRequest(source, Url.Create("http://a.example/start")) { IsManualRedirectDesired = true }).Task;

            Assert.AreSame(found, response);
            Assert.AreEqual(1, requester.Requests);
        }

        [Test]
        public async Task SameOriginCorsFetchFollowsARelativeRedirectWithinTheOrigin()
        {
            var found = Redirect(HttpStatusCode.Redirect, "http://a.example/start", "/end");
            var requester = new ScriptedRequester("http", found, Page("http://a.example/end", "x"));
            var context = BrowsingContext.New(Configuration.Default.With(requester).With(new CountingCookies("k=v")));
            var loader = new DefaultResourceLoader(context);
            var target = Url.Create("http://a.example/start");

            var response = await loader.FetchWithCorsAsync(Cors(target, CorsSetting.Anonymous)).Task;

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.IsTrue(found.IsDisposed);
            Assert.AreEqual(2, requester.Received.Count);
            Assert.AreEqual("http://a.example/end", requester.Addresses[1]);
            // the same-origin request is credentialed, and the target of the request is untouched
            Assert.IsTrue(requester.Received[1].ContainsKey(HeaderNames.Cookie));
            Assert.AreEqual("http://a.example/start", target.Href);
        }

        [Test]
        public async Task SameOriginCorsFetchRedirectedToAnotherOriginBecomesACorsRequest()
        {
            var found = Redirect(HttpStatusCode.Redirect, "http://a.example/start", "http://b.example/end");
            var requester = new ScriptedRequester("http", found, Page("http://b.example/end", "x"));
            var context = BrowsingContext.New(Configuration.Default.With(requester).With(new CountingCookies("k=v")));
            var loader = new DefaultResourceLoader(context);

            var response = await loader.FetchWithCorsAsync(Cors(Url.Create("http://a.example/start"), CorsSetting.Anonymous)).Task;

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.AreEqual(2, requester.Received.Count);
            Assert.AreEqual("http://b.example/end", requester.Addresses[1]);
            // an anonymous request to another origin goes without credentials
            Assert.IsFalse(requester.Received[1].ContainsKey(HeaderNames.Cookie));
        }

        [Test]
        public void SameOriginCorsFetchStopsARedirectLoop()
        {
            var requests = 0;
            var requester = new VirtualRequesterOf(request =>
            {
                requests++;
                return Redirect(HttpStatusCode.Redirect, request.Address.Href, "/loop");
            });
            var context = BrowsingContext.New(Configuration.Default.With(requester));
            var loader = new DefaultResourceLoader(context);

            Assert.ThrowsAsync<DomException>(() => loader.FetchWithCorsAsync(Cors(Url.Create("http://a.example/loop"), CorsSetting.Anonymous)).Task);
            Assert.LessOrEqual(requests, 21);
        }

        private static CorsRequest Cors(Url target, CorsSetting setting)
        {
            var source = "".ToHtmlDocument().Body;
            return new CorsRequest(new ResourceRequest(source, target) { Origin = "http://a.example" })
            {
                Setting = setting,
                Behavior = OriginBehavior.Taint,
            };
        }

        private static RecordingResponse Redirect(HttpStatusCode status, String address, String location)
        {
            var response = new RecordingResponse(status, address, String.Empty);
            response.Headers[HeaderNames.Location] = location;
            return response;
        }

        private static RecordingResponse Page(String address, String html)
        {
            var response = new RecordingResponse(HttpStatusCode.OK, address, html);
            response.Headers[HeaderNames.ContentType] = "text/html";
            return response;
        }

        private sealed class RecordingResponse : IResponse
        {
            public RecordingResponse(HttpStatusCode status, String address, String content)
            {
                StatusCode = status;
                Address = Url.Create(address);
                Content = new MemoryStream(Encoding.UTF8.GetBytes(content));
            }

            public HttpStatusCode StatusCode { get; }

            public Url Address { get; }

            public IDictionary<String, String> Headers { get; } = new Dictionary<String, String>(StringComparer.OrdinalIgnoreCase);

            public Stream Content { get; }

            public Boolean IsDisposed { get; private set; }

            public void Dispose()
            {
                IsDisposed = true;
                Content.Dispose();
            }
        }

        private sealed class CountingCookies(String value = "") : ICookieProvider
        {
            public Int32 Stored { get; private set; }

            public String GetCookie(Url url) => value;

            public void SetCookie(Url url, String value) => Stored++;
        }

        /// <summary>
        /// Answers with the given responses in order, for one scheme only; a null answer fails
        /// the request.
        /// </summary>
        private sealed class ScriptedRequester : BaseRequester
        {
            private readonly String _scheme;
            private readonly Queue<RecordingResponse> _answers;

            public ScriptedRequester(String scheme, params RecordingResponse[] answers)
            {
                _scheme = scheme;
                _answers = new Queue<RecordingResponse>(answers);
            }

            public Int32 Requests { get; private set; }

            public List<Dictionary<String, String>> Received { get; } = [];

            public List<String> Addresses { get; } = [];

            public override Boolean SupportsProtocol(String protocol) => protocol.Equals(_scheme, StringComparison.OrdinalIgnoreCase);

            protected override Task<IResponse> PerformRequestAsync(Request request, CancellationToken cancel)
            {
                Requests++;
                Received.Add(new Dictionary<String, String>(request.Headers, StringComparer.OrdinalIgnoreCase));
                Addresses.Add(request.Address.Href);
                var answer = _answers.Dequeue();

                if (answer is null)
                {
                    throw new InvalidOperationException("The request failed.");
                }

                return Task.FromResult<IResponse>(answer);
            }
        }

        private sealed class VirtualRequesterOf(Func<Request, IResponse> answer) : BaseRequester
        {
            public override Boolean SupportsProtocol(String protocol) => true;

            protected override Task<IResponse> PerformRequestAsync(Request request, CancellationToken cancel) =>
                Task.FromResult(answer(request));
        }

        private sealed class ExposingLoader(IBrowsingContext context) : BaseLoader(context, null)
        {
            public static Request Next(Request request, IResponse response) => CreateNewRequest(request, response);
        }
    }
}
