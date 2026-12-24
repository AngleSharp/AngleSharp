namespace AngleSharp.Io
{
    using AngleSharp.Dom;
    using AngleSharp.Text;
    using System;
    using System.Diagnostics;
    using System.Globalization;
    using System.Net;

    /// <summary>
    /// Represents the default cookie service. This class can be inherited.
    /// </summary>
    public class MemoryCookieProvider : ICookieProvider
    {
        private static readonly Char[] Delimiters = [';', ','];

        private readonly CookieContainer _container;

        /// <summary>
        /// Creates a new cookie service for non-persistent cookies.
        /// </summary>
        public MemoryCookieProvider()
        {
            _container = new CookieContainer();
        }

        /// <summary>
        /// Creates a new cookie service with a specific <see cref="CookieContainer"/>.
        /// </summary>
        /// <param name="container">The cookie container to associate with this cookie service.</param>
        public MemoryCookieProvider(CookieContainer container)
        {
            _container = container ?? throw new ArgumentNullException(nameof(container));
        }

        /// <summary>
        /// Gets the associated cookie container.
        /// </summary>
        public CookieContainer Container => _container;

        /// <summary>
        /// Gets the cookie value of the given address.
        /// </summary>
        /// <param name="url">The origin of the cookie.</param>
        /// <returns>The value of the cookie.</returns>
        public String GetCookie(Url url)
        {
            return _container.GetCookieHeader(url);
        }

        /// <summary>
        /// Sets the cookie value for the given address.
        /// </summary>
        /// <param name="url">The origin of the cookie.</param>
        /// <param name="value">The value of the cookie.</param>
        public void SetCookie(Url url, String value)
        {
            var cookies = Sanatize(url.HostName, value);

            try
            {
                _container.SetCookies(url, cookies);
            }
            catch (CookieException ex)
            {
                Debug.WriteLine("Cookie exception, see {0} for details.", ex);
            }
        }

        private static String Sanatize(String host, String cookie)
        {
            var expires = "expires=";
            var domain = String.Concat("Domain=", host, ";");
            var start = 0;

            while (start < cookie.Length)
            {
                var index = cookie.IndexOf(expires, start, StringComparison.OrdinalIgnoreCase);

                if (index != -1)
                {
                    var position = index + expires.Length;

                    if (position >= cookie.Length)
                    {
                        break;
                    }

                    var end = FindExpiresEnd(cookie, position);
                    var front = cookie.Substring(0, position);
                    var middle = cookie.Substring(position, end - position);
                    var back = cookie.Substring(end);

                    if (DateTime.TryParse(middle.Replace("UTC", "GMT"), out var utc))
                    {
                        var time = utc.ToUniversalTime().ToString("ddd, dd MMM yyyy HH:mm:ss 'GMT'", CultureInfo.InvariantCulture);
                        cookie = $"{front}{time}{back}";
                        end = position + time.Length;
                    }

                    start = end;
                }
                else
                {
                    break;
                }
            }

            return cookie.Replace(domain, String.Empty);
        }

        private static Int32 FindExpiresEnd(String cookie, Int32 position)
        {
            var end = cookie.IndexOfAny(Delimiters, position);

            // a date such as "Wed, 09 Jun 2021" carries a comma behind its weekday, which must not
            // be taken for the separator of the next cookie
            if (end != -1 && cookie[end] == ',' && end > position && IsLetters(cookie, position, end))
            {
                end = cookie.IndexOfAny(Delimiters, end + 1);
            }

            return end == -1 ? cookie.Length : end;
        }

        private static Boolean IsLetters(String value, Int32 start, Int32 end)
        {
            for (var i = start; i < end; i++)
            {
                if (!value[i].IsLetter())
                {
                    return false;
                }
            }

            return true;
        }
    }
}
