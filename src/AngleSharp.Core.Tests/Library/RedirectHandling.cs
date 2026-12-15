namespace AngleSharp.Core.Tests.Library
{
    using AngleSharp.Dom;
    using AngleSharp.Io;
    using NUnit.Framework;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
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

        [Test]
        public async Task RedirectBlockedByFilterReturnsRedirectUndisposedWithoutFollowing()
        {
            var found = Redirect(HttpStatusCode.Redirect, "http://a.example/start", "http://blocked.example/secret");
            var ok = Page("http://blocked.example/secret", "<p>secret</p>");
            var requester = new ScriptedRequester("http", found, ok);
            var filteredUrls = new List<String>();
            var context = BrowsingContext.New(Configuration.Default.With(requester));
            var loader = new DefaultDocumentLoader(context, request =>
            {
                filteredUrls.Add(request.Address.Href);
                return request.Address.HostName.Equals("a.example", StringComparison.OrdinalIgnoreCase);
            });

            var response = await loader.FetchAsync(new DocumentRequest(Url.Create("http://a.example/start"))).Task;

            Assert.AreSame(found, response);
            Assert.IsFalse(found.IsDisposed);
            Assert.IsFalse(ok.IsDisposed);
            Assert.AreEqual(1, requester.Requests);
            CollectionAssert.AreEqual(
                new[] { "http://a.example/start", "http://blocked.example/secret" },
                filteredUrls);
        }

        [Test]
        public async Task RedirectAllowedByFilterInvokesFilterForEachHopAndFollows()
        {
            var found = Redirect(HttpStatusCode.Redirect, "http://a.example/start", "/middle");
            var moved = Redirect(HttpStatusCode.MovedPermanently, "http://a.example/middle", "http://a.example/end");
            var ok = Page("http://a.example/end", "<p>end</p>");
            var requester = new ScriptedRequester("http", found, moved, ok);
            var filteredUrls = new List<String>();
            var context = BrowsingContext.New(Configuration.Default.With(requester));
            var loader = new DefaultDocumentLoader(context, request =>
            {
                filteredUrls.Add(request.Address.Href);
                return true;
            });

            var response = await loader.FetchAsync(new DocumentRequest(Url.Create("http://a.example/start"))).Task;

            Assert.AreSame(ok, response);
            Assert.IsTrue(found.IsDisposed);
            Assert.IsTrue(moved.IsDisposed);
            Assert.IsFalse(ok.IsDisposed);
            Assert.AreEqual(3, requester.Requests);
            CollectionAssert.AreEqual(
                new[] { "http://a.example/start", "http://a.example/middle", "http://a.example/end" },
                filteredUrls);
        }

        [Test]
        public async Task CrossOriginRedirectStripsAuthorizationAndProxyAuthorizationHeaders()
        {
            var found = Redirect(HttpStatusCode.Redirect, "https://a.example/start", "https://b.example/target");
            var ok = Page("https://b.example/target", "<p>ok</p>");
            var requester = new ScriptedRequester(new[] { "https" }, found, ok);
            var context = BrowsingContext.New(Configuration.Default.With(requester));
            var loader = new DefaultDocumentLoader(context);
            var docRequest = new DocumentRequest(Url.Create("https://a.example/start"));
            docRequest.Headers["authorization"] = "Bearer secret";
            docRequest.Headers["proxy-authorization"] = "Basic cHJveHk=";
            docRequest.Headers["X-Custom"] = "keep";

            var response = await loader.FetchAsync(docRequest).Task;

            Assert.AreSame(ok, response);
            Assert.AreEqual(2, requester.SentRequests.Count);
            var redirected = requester.SentRequests[1];
            Assert.IsFalse(redirected.Headers.Keys.Any(k => k.Equals(HeaderNames.Authorization, StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(redirected.Headers.Keys.Any(k => k.Equals(HeaderNames.ProxyAuthorization, StringComparison.OrdinalIgnoreCase)));
            Assert.AreEqual("keep", redirected.Headers["X-Custom"]);
        }

        [Test]
        public async Task HttpsToHttpDowngradeRedirectStripsAuthorizationAndProxyAuthorizationHeaders()
        {
            var found = Redirect(HttpStatusCode.Redirect, "https://a.example/start", "http://a.example/target");
            var ok = Page("http://a.example/target", "<p>ok</p>");
            var requester = new ScriptedRequester(new[] { "https", "http" }, found, ok);
            var context = BrowsingContext.New(Configuration.Default.With(requester));
            var loader = new DefaultDocumentLoader(context);
            var docRequest = new DocumentRequest(Url.Create("https://a.example/start"));
            docRequest.Headers[HeaderNames.Authorization] = "Bearer secret";
            docRequest.Headers[HeaderNames.ProxyAuthorization] = "Basic cHJveHk=";

            var response = await loader.FetchAsync(docRequest).Task;

            Assert.AreSame(ok, response);
            Assert.AreEqual(2, requester.SentRequests.Count);
            var redirected = requester.SentRequests[1];
            Assert.IsFalse(redirected.Headers.Keys.Any(k => k.Equals(HeaderNames.Authorization, StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(redirected.Headers.Keys.Any(k => k.Equals(HeaderNames.ProxyAuthorization, StringComparison.OrdinalIgnoreCase)));
        }

        [Test]
        public async Task SameOriginRedirectPreservesAuthorizationAndProxyAuthorizationHeaders()
        {
            var found = Redirect(HttpStatusCode.Redirect, "https://a.example/start", "/next");
            var ok = Page("https://a.example/next", "<p>ok</p>");
            var requester = new ScriptedRequester(new[] { "https" }, found, ok);
            var context = BrowsingContext.New(Configuration.Default.With(requester));
            var loader = new DefaultDocumentLoader(context);
            var docRequest = new DocumentRequest(Url.Create("https://a.example/start"));
            docRequest.Headers[HeaderNames.Authorization] = "Bearer secret";
            docRequest.Headers[HeaderNames.ProxyAuthorization] = "Basic cHJveHk=";

            var response = await loader.FetchAsync(docRequest).Task;

            Assert.AreSame(ok, response);
            Assert.AreEqual(2, requester.SentRequests.Count);
            var redirected = requester.SentRequests[1];
            Assert.AreEqual("Bearer secret", redirected.Headers[HeaderNames.Authorization]);
            Assert.AreEqual("Basic cHJveHk=", redirected.Headers[HeaderNames.ProxyAuthorization]);
        }

        [Test]
        public async Task RedirectStripsLowercaseCookieAndContentTypeHeaders()
        {
            var found = Redirect(HttpStatusCode.Redirect, "http://a.example/start", "/next");
            var ok = Page("http://a.example/next", "<p>ok</p>");
            var requester = new ScriptedRequester("http", found, ok);
            var context = BrowsingContext.New(Configuration.Default.With(requester));
            var loader = new DefaultDocumentLoader(context);
            var docRequest = new DocumentRequest(Url.Create("http://a.example/start"))
            {
                Method = HttpMethod.Post,
                Body = new MemoryStream(Encoding.UTF8.GetBytes("a=1")),
            };
            docRequest.Headers["cookie"] = "session=stale";
            docRequest.Headers["content-type"] = "application/x-www-form-urlencoded";
            docRequest.Headers["X-Trace"] = "123";

            var response = await loader.FetchAsync(docRequest).Task;

            Assert.AreSame(ok, response);
            Assert.AreEqual(2, requester.SentRequests.Count);
            var redirected = requester.SentRequests[1];
            Assert.AreEqual(HttpMethod.Get, redirected.Method);
            Assert.IsFalse(redirected.Headers.Keys.Any(k => k.Equals(HeaderNames.ContentType, StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(redirected.Headers.Any(kv => kv.Key.Equals(HeaderNames.Cookie, StringComparison.OrdinalIgnoreCase) && kv.Value == "session=stale"));
            Assert.IsTrue(redirected.Headers.ContainsKey("x-trace"));
        }

        [TestCase(HttpStatusCode.Redirect, null)]
        [TestCase(HttpStatusCode.MultipleChoices, null)]
        [TestCase(HttpStatusCode.Redirect, "")]
        [TestCase(HttpStatusCode.Redirect, "   ")]
        public async Task RedirectWithoutValidLocationHeaderReturnsResponseUndisposed(HttpStatusCode status, String location)
        {
            var redirectResponse = new RecordingResponse(status, "http://a.example/start", "<p>choose</p>");

            if (location is not null)
            {
                redirectResponse.Headers[HeaderNames.Location] = location;
            }

            var requester = new ScriptedRequester("http", redirectResponse);
            var context = BrowsingContext.New(Configuration.Default.With(requester));
            var loader = new DefaultDocumentLoader(context);

            var response = await loader.FetchAsync(new DocumentRequest(Url.Create("http://a.example/start"))).Task;

            Assert.AreSame(redirectResponse, response);
            Assert.IsFalse(redirectResponse.IsDisposed);
            Assert.AreEqual(1, requester.Requests);
        }

        [Test]
        public async Task RedirectWithInvalidLocationUrlReturnsResponseUndisposed()
        {
            var found = Redirect(HttpStatusCode.Redirect, "http://a.example/start", "http://[::1");
            var requester = new ScriptedRequester("http", found);
            var context = BrowsingContext.New(Configuration.Default.With(requester));
            var loader = new DefaultDocumentLoader(context);

            var response = await loader.FetchAsync(new DocumentRequest(Url.Create("http://a.example/start"))).Task;

            Assert.AreSame(found, response);
            Assert.IsFalse(found.IsDisposed);
            Assert.AreEqual(1, requester.Requests);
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

        private sealed class CountingCookies : ICookieProvider
        {
            public Int32 Stored { get; private set; }

            public String GetCookie(Url url) => String.Empty;

            public void SetCookie(Url url, String value) => Stored++;
        }

        /// <summary>
        /// Answers with the given responses in order, for one scheme only; a null answer fails
        /// the request.
        /// </summary>
        private sealed class ScriptedRequester : BaseRequester
        {
            private readonly String[] _schemes;
            private readonly Queue<RecordingResponse> _answers;

            public ScriptedRequester(String scheme, params RecordingResponse[] answers)
                : this(new[] { scheme }, answers)
            {
            }

            public ScriptedRequester(String[] schemes, params RecordingResponse[] answers)
            {
                _schemes = schemes;
                _answers = new Queue<RecordingResponse>(answers);
            }

            public Int32 Requests { get; private set; }

            public List<Request> SentRequests { get; } = new List<Request>();

            public override Boolean SupportsProtocol(String protocol) =>
                _schemes.Any(scheme => protocol.Equals(scheme, StringComparison.OrdinalIgnoreCase));

            protected override Task<IResponse> PerformRequestAsync(Request request, CancellationToken cancel)
            {
                Requests++;
                SentRequests.Add(request);
                var answer = _answers.Dequeue();

                if (answer is null)
                {
                    throw new InvalidOperationException("The request failed.");
                }

                return Task.FromResult<IResponse>(answer);
            }
        }
    }
}
