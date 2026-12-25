namespace AngleSharp.Browser
{
    using AngleSharp.Dom;
    using AngleSharp.Html.Dom;
    using AngleSharp.Text;
    using System;
    using System.Threading.Tasks;

    /// <summary>
    /// Implementation of a refresh handler.
    /// </summary>
    public class RefreshMetaHandler : IMetaHandler
    {
        // Task.Delay takes at most Int32.MaxValue milliseconds on every target
        private const Int32 MaxDelaySeconds = Int32.MaxValue / 1000;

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

            if (metaValue.Isi("refresh") && element.Content is { } content)
            {
                var document = element.Owner!;
                var baseUrl = new Url(document.DocumentUri);
                var redirectUrl = baseUrl;
                var delay = content;
                var sepIndex = content.IndexOf(';');

                if (sepIndex >= 0)
                {
                    delay = content.Substring(0, sepIndex);
                    var rest = content.Substring(sepIndex + 1).Trim();

                    if (rest.StartsWith("url=", StringComparison.OrdinalIgnoreCase))
                    {
                        var relativeUrl = rest.Substring(4);

                        if (relativeUrl.Length > 0)
                        {
                            redirectUrl = new Url(baseUrl, relativeUrl);
                        }
                    }
                }

                // a negative delay is no refresh, and one longer than a timer can wait is never due
                if (Int32.TryParse(delay, out var delaySeconds) && delaySeconds >= 0 && delaySeconds <= MaxDelaySeconds && _shouldRefresh(redirectUrl))
                {
                    var delayTime = TimeSpan.FromSeconds(delaySeconds);

                    Task.Delay(delayTime)
                        .ContinueWith(_ => document.Location.Assign(redirectUrl.Href));
                }
            }
        }

        private static Boolean AlwaysRefresh(Url url) => true;
    }
}
