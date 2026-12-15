namespace AngleSharp.Browser
{
    using AngleSharp.Dom;
    using AngleSharp.Html.Dom;
    using AngleSharp.Text;
    using System;
    using System.Globalization;
    using System.Threading.Tasks;

    /// <summary>
    /// Implementation of a refresh handler.
    /// </summary>
    public class RefreshMetaHandler : IMetaHandler
    {
        private readonly Predicate<Url> _shouldRefresh;

        /// <summary>
        /// Creates a new instance of the refresh meta handler.
        /// </summary>
        /// <param name="shouldRefresh">Optionally defines a predicate.</param>
        public RefreshMetaHandler(Predicate<Url>? shouldRefresh = null)
        {
            _shouldRefresh = shouldRefresh ?? AlwaysRefresh;
        }

        void IMetaHandler.HandleContent(IHtmlMetaElement element)
        {
            var metaValue = element.HttpEquivalent;

            if (metaValue.Isi("refresh"))
            {
                var document = element.Owner!;
                var content = element.Content;

                if (String.IsNullOrEmpty(content))
                {
                    return;
                }

                var baseUrl = new Url(document.DocumentUri);
                var redirectUrl = baseUrl;
                var delay = content!;
                var sepIndex = content!.IndexOf(';');

                if (sepIndex >= 0)
                {
                    delay = content.Substring(0, sepIndex);
                    var rest = content.Substring(sepIndex + 1).Trim();

                    if (rest.StartsWith("url=", StringComparison.OrdinalIgnoreCase))
                    {
                        var relativeUrl = rest.Substring(4).Trim();

                        if (relativeUrl.Length > 0)
                        {
                            redirectUrl = new Url(baseUrl, relativeUrl);
                        }
                    }
                }

                if (Int32.TryParse(delay.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var delaySeconds) &&
                    delaySeconds >= 0 &&
                    _shouldRefresh.Invoke(redirectUrl))
                {
                    var delayMilliseconds = (Int32)Math.Min((Int64)delaySeconds * 1000L, Int32.MaxValue);

                    Task.Delay(delayMilliseconds)
                        .ContinueWith(_ => document.Location.Assign(redirectUrl.Href));
                }
            }
        }

        private static Boolean AlwaysRefresh(Url url) => true;
    }
}
