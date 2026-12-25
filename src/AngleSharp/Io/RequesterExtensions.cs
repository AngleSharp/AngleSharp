namespace AngleSharp.Io
{
    using AngleSharp.Common;
    using AngleSharp.Dom;
    using AngleSharp.Text;
    using System;
    using System.IO;
    using System.Net;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Useful extensions for IRequester objects.
    /// </summary>
    public static class RequesterExtensions
    {
        #region Methods

        /// <summary>
        /// Checks if the status code corresponds to a redirected response.
        /// </summary>
        /// <param name="status">The given status code.</param>
        /// <returns>True if the status code hints redirection, otherwise false.</returns>
        public static Boolean IsRedirected(this HttpStatusCode status) =>
            status == HttpStatusCode.Redirect ||
            status == HttpStatusCode.RedirectKeepVerb ||
            status == HttpStatusCode.RedirectMethod ||
            status == HttpStatusCode.TemporaryRedirect ||
            status == HttpStatusCode.MovedPermanently ||
            status == PermanentRedirect ||
            status == HttpStatusCode.MultipleChoices;

        // HttpStatusCode.PermanentRedirect is missing in .NET Standard 2.0
        private const HttpStatusCode PermanentRedirect = (HttpStatusCode)308;

        // the redirect limit of a fetch (Fetch 4.4, HTTP-redirect fetch step 5)
        private const Int32 MaxRedirects = 20;

        /// <summary>
        /// Performs a potentially CORS-enabled fetch from the given URI by
        /// using an asynchronous GET request. For more information see:
        /// http://www.w3.org/TR/html5/infrastructure.html#potentially-cors-enabled-fetch
        /// </summary>
        /// <param name="loader">The resource loader to use.</param>
        /// <param name="cors">The CORS request to issue.</param>
        /// <returns>
        /// The active download.
        /// </returns>
        public static IDownload FetchWithCorsAsync(this IResourceLoader loader, CorsRequest cors)
        {
            var request = cors.Request;
            var setting = cors.Setting;
            var url = request.Target;

            if (request.Origin == url.Origin || url.Scheme == ProtocolNames.Data || url.Href is "about:blank")
            {
                return loader.FetchFromSameOriginAsync(url, cors);
            }
            else if (setting == CorsSetting.Anonymous || setting == CorsSetting.UseCredentials)
            {
                return loader.FetchFromDifferentOriginAsync(cors);
            }
            else if (setting == CorsSetting.None)
            {
                return loader.FetchWithoutCorsAsync(request, cors.Behavior);
            }

            throw new DomException(DomError.Network);
        }

        #endregion

        #region Fetching

        private static IDownload FetchFromSameOriginAsync(this IResourceLoader loader, Url url, CorsRequest cors, Int32 redirectCount = 0)
        {
            var request = cors.Request;
            var download = loader.FetchAsync(new ResourceRequest(request.Source, url)
            {
                Origin = request.Origin,
                IsManualRedirectDesired = true,
                IsCookieBlocked = request.IsCookieBlocked,
                IsCredentialOmitted = request.IsCredentialOmitted,
                IsSameOriginForced = request.IsSameOriginForced,
            });

            return download.Wrap(response =>
            {
                if (response.IsRedirected())
                {
                    var location = response.Headers.GetOrDefault(HeaderNames.Location, null);
                    response.Dispose();

                    // the redirect is checked here, so its limit is kept here as well (Fetch 4.4)
                    if (String.IsNullOrWhiteSpace(location) || redirectCount >= MaxRedirects)
                    {
                        throw new DomException(DomError.Network);
                    }

                    var target = new Url(url, location!.Trim());

                    if (target.IsInvalid)
                    {
                        throw new DomException(DomError.Network);
                    }

                    // a redirect within the origin is followed as before; one to another origin
                    // becomes a CORS request of its own
                    return request.Origin.Is(target.Origin) ?
                        loader.FetchFromSameOriginAsync(target, cors, redirectCount + 1) :
                        loader.FetchWithCorsAsync(cors.RedirectTo(target));
                }

                return cors.CheckIntegrity(download);
            });
        }

        private static IDownload FetchFromDifferentOriginAsync(this IResourceLoader loader, CorsRequest cors)
        {
            var request = cors.Request;
            request.IsCredentialOmitted = cors.IsAnonymous();
            var download = loader.FetchAsync(request);
            return download.Wrap(response =>
            {
                if (response?.StatusCode != HttpStatusCode.OK)
                {
                    response?.Dispose();
                    throw new DomException(DomError.Network);
                }

                return cors.CheckIntegrity(download);
            });
        }

        private static IDownload FetchWithoutCorsAsync(this IResourceLoader loader, ResourceRequest request, OriginBehavior behavior)
        {
            if (behavior == OriginBehavior.Fail)
            {
                throw new DomException(DomError.Network);
            }

            return loader.FetchAsync(request);
        }

        #endregion

        #region Helpers

        private static Boolean IsAnonymous(this CorsRequest cors) =>
            cors.Setting == CorsSetting.Anonymous;

        private static IDownload Wrap(this IDownload download, Func<IResponse, IDownload> callback)
        {
            var cts = new CancellationTokenSource();
            var task = download.Task.Wrap(callback);
            return new Download(task, cts, download.Target, download.Source);
        }

        private static IDownload Wrap(this IDownload download, IResponse response)
        {
            var cts = new CancellationTokenSource();
            var task = Task.FromResult(response);
            return new Download(task, cts, download.Target, download.Source);
        }

        private static async Task<IResponse> Wrap(this Task<IResponse> task, Func<IResponse, IDownload> callback)
        {
            var response = await task.ConfigureAwait(false);
            var download = callback(response);
            return await download.Task.ConfigureAwait(false);
        }

        private static Boolean IsRedirected(this IResponse response) =>
            (response?.StatusCode ?? HttpStatusCode.NotFound).IsRedirected();

        private static CorsRequest RedirectTo(this CorsRequest cors, Url url)
        {
            var oldRequest = cors.Request;
            var newRequest = new ResourceRequest(oldRequest.Source, url)
            {
                IsCookieBlocked = oldRequest.IsCookieBlocked,
                IsSameOriginForced = oldRequest.IsSameOriginForced,
                Origin = oldRequest.Origin
            };
            return new CorsRequest(newRequest)
            {
                Setting = cors.Setting,
                Behavior = cors.Behavior,
                Integrity = cors.Integrity
            };
        }

        private static IDownload CheckIntegrity(this CorsRequest cors, IDownload download)
        {
            var response = download.Task.Result;
            var value = cors.Request.Source?.GetAttribute(AttributeNames.Integrity);
            var integrity = cors.Integrity;

            if (value is { Length: > 0 } && integrity != null && response != null)
            {
                var content = new MemoryStream();
                response.Content.CopyTo(content);
                content.Position = 0;

                if (!integrity.IsSatisfied(content.ToArray(), value))
                {
                    response.Dispose();
                    throw new DomException(DomError.Security);
                }

                return download.Wrap(new DefaultResponse
                {
                    Address = response.Address,
                    Content = content,
                    Headers = response.Headers,
                    StatusCode = response.StatusCode
                });
            }

            return download;
        }

        #endregion
    }
}
