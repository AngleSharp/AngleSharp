namespace AngleSharp.Io
{
    using AngleSharp.Common;
    using AngleSharp.Dom;
    using AngleSharp.Dom.Events;
    using AngleSharp.Text;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Represents the base class for all loaders.
    /// </summary>
    public abstract class BaseLoader : ILoader
    {
        #region Fields
        
        private readonly IBrowsingContext _context;
        private readonly Predicate<Request> _filter;
        private readonly List<IDownload> _downloads;
        
        #endregion

        #region ctor

        /// <summary>
        /// Creates a new resource loader.
        /// </summary>
        /// <param name="context">The context to use.</param>
        /// <param name="filter">The optional request filter to use.</param>
        public BaseLoader(IBrowsingContext context, Predicate<Request>? filter)
        {
            _context = context;
            _filter = filter ?? (_ => true);
            _downloads = [];
            MaxRedirects = 50;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the maximum number of redirects. By default this is 50.
        /// </summary>
        public Int32 MaxRedirects
        {
            get;
            protected set;
        }

        #endregion

        #region Methods

        /// <summary>
        /// Adds the download to the active downloads.
        /// </summary>
        /// <param name="download">The download to add.</param>
        protected virtual void Add(IDownload download)
        {
            lock (this)
            {
                _downloads.Add(download);
            }
        }

        /// <summary>
        /// Removes the download from the active downloads.
        /// </summary>
        /// <param name="download">The download to remove.</param>
        protected virtual void Remove(IDownload download)
        {
            lock (this)
            {
                _downloads.Remove(download);
            }
        }

        /// <summary>
        /// Gets the cookie string for the given URL.
        /// </summary>
        /// <param name="url">The requested URL.</param>
        /// <returns>The associated cookie string, if any.</returns>
        protected virtual String GetCookie(Url url) =>
            _context.GetCookie(url);

        /// <summary>
        /// Sets the cookie string for the given URL.
        /// </summary>
        /// <param name="url">The requested URL.</param>
        /// <param name="value">The value of the cookie.</param>
        protected virtual void SetCookie(Url url, String value) =>
            _context.SetCookie(url, value);

        /// <summary>
        /// Starts downloading the request.
        /// </summary>
        /// <param name="request">The request data.</param>
        /// <param name="originator">The request's originator.</param>
        /// <returns>The active download.</returns>
        protected virtual IDownload DownloadAsync(Request request, INode? originator)
        {
            var cancel = new CancellationTokenSource();

            if (_filter.Invoke(request))
            {
                var task = LoadAsync(request, cancel.Token);
                var download = new Download(task, cancel, request.Address!, originator);
                Add(download);
                task.ContinueWith(_ => Remove(download));
                return download;
            }
            else
            {
                var result = Task.FromResult(default(IResponse));
                return new Download(result!, cancel, request.Address!, originator);
            }
        }

        /// <summary>
        /// Gets the active downloads.
        /// </summary>
        /// <returns>The enumerable over all active downloads.</returns>
        public IEnumerable<IDownload> GetDownloads()
        {
            lock (this)
            {
                return _downloads.ToArray();
            }
        }

        /// <summary>
        /// Loads the given URI by using an asynchronous request.
        /// </summary>
        /// <param name="request">The data of the request to send.</param>
        /// <param name="cancel">The cancellation token to use..</param>
        /// <returns>
        /// The task which will eventually return the response.
        /// </returns>
        protected async Task<IResponse> LoadAsync(Request request, CancellationToken cancel)
        {
            var requesters = _context.GetServices<IRequester>();
            var response = default(IResponse);
            var redirectCount = 0;

            while (true)
            {
                if (!request.IsCookieOmitted)
                {
                    AppendCookieTo(request);
                }

                var requester = default(IRequester);

                foreach (var candidate in requesters)
                {
                    if (candidate.SupportsProtocol(request.Address.Scheme))
                    {
                        requester = candidate;
                        break;
                    }
                }

                // Nothing can follow the redirect, so its response is the result
                if (requester is null)
                {
                    return response!;
                }

                // Everything needed from the redirect is read by now; releasing it before the next
                // request frees its connection and keeps it from leaking if that request fails
                response?.Dispose();
                _context.Fire(new RequestEvent(request, null));
                response = await requester.RequestAsync(request, cancel).ConfigureAwait(false);
                _context.Fire(new RequestEvent(request, response));

                if (response is null || !response.StatusCode.IsRedirected() || redirectCount >= MaxRedirects)
                {
                    return response!;
                }

                if (!request.IsCookieOmitted)
                {
                    ExtractCookieFrom(response);
                }

                // The redirect itself is the result when the caller follows it, when it leads
                // nowhere, or when the filter would not have let its target be requested at all:
                // the filter guards every request, not only the first one.
                if (request.IsManualRedirect || !HasRedirectTarget(request, response))
                {
                    return response;
                }

                var next = CreateNewRequest(request, response);

                if (!_filter.Invoke(next))
                {
                    return response;
                }

                redirectCount++;
                request = next;
            }
        }

        /// <summary>
        /// Creates a new request based on the existing request and given response.
        /// </summary>
        /// <param name="request">The previous request.</param>
        /// <param name="response">The response to the previous request.</param>
        /// <returns>The new request to issue.</returns>
        protected static Request CreateNewRequest(Request request, IResponse response)
        {
            var method = request.Method;
            var content = request.Content ?? Stream.Null;
            var headers = new Dictionary<String, String>(StringComparer.OrdinalIgnoreCase);
            var location = GetLocation(response) ?? throw new InvalidOperationException("The response carries no location to redirect to.");
            var address = new Url(request.Address, location);

            // the headers may have been given in a dictionary of any comparer, and a later entry
            // wins over an earlier one differing only in case
            foreach (var header in request.Headers)
            {
                headers[header.Key] = header.Value;
            }

            if (response.StatusCode == HttpStatusCode.Redirect || response.StatusCode == HttpStatusCode.RedirectMethod)
            {
                method = HttpMethod.Get;
                headers.Remove(HeaderNames.ContentType);
                content = Stream.Null;
            }
            else if (content.Length > 0)
            {
                content.Position = 0;
            }

            headers.Remove(HeaderNames.Cookie);

            // credentials for one origin are not handed to another (Fetch 4.4, HTTP-redirect fetch
            // step 13), which includes a downgrade from https to http
            if (!IsSameOrigin(request.Address, address))
            {
                headers.Remove(HeaderNames.Authorization);
                headers.Remove(HeaderNames.ProxyAuthorization);
            }

            return new Request
            {
                Address = address,
                Method = method,
                Content = content,
                Headers = headers,
                IsCookieOmitted = request.IsCookieOmitted,
                IsManualRedirect = request.IsManualRedirect,
            };
        }

        #endregion

        #region Helpers

        private static Boolean HasRedirectTarget(Request request, IResponse response)
        {
            var location = GetLocation(response);
            return location is not null && !new Url(request.Address, location).IsInvalid;
        }

        private static String? GetLocation(IResponse response)
        {
            var headers = response.Headers;

            if (headers is null)
            {
                return null;
            }

            if (!headers.TryGetValue(HeaderNames.Location, out var location))
            {
                foreach (var header in headers)
                {
                    if (header.Key.Isi(HeaderNames.Location))
                    {
                        location = header.Value;
                        break;
                    }
                }
            }

            return String.IsNullOrWhiteSpace(location) ? null : location!.Trim();
        }

        private static Boolean IsSameOrigin(Url first, Url second) =>
            first.Origin is { Length: > 0 } origin && origin.Is(second.Origin);

        private void AppendCookieTo(Request request)
        {
            var cookie = GetCookie(request.Address!);

            if (cookie != null)
            {
                request.Headers[HeaderNames.Cookie] = cookie;
            }
        }

        private void ExtractCookieFrom(IResponse response)
        {
            var cookie = response.Headers.GetOrDefault(HeaderNames.SetCookie, null);

            if (cookie != null)
            {
                SetCookie(response.Address, cookie);
            }
        }

        #endregion
    }
}
