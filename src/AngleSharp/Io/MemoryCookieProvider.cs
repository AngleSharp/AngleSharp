namespace AngleSharp.Io
{
    using AngleSharp.Dom;
    using System;
    using System.Diagnostics;
    using System.Globalization;
    using System.Net;

    /// <summary>
    /// Represents the default cookie service. This class can be inherited.
    /// </summary>
    public class MemoryCookieProvider : ICookieProvider
    {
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

        private static readonly Char[] ExpiresDelimiters = [';', ','];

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
                    var middle = cookie.Substring(position, end - position);

                    if (DateTime.TryParse(middle.Replace("UTC", "GMT"), out var utc))
                    {
                        var front = cookie.Substring(0, position);
                        var back = cookie.Substring(end);
                        var time = utc.ToUniversalTime().ToString("ddd, dd MMM yyyy HH:mm:ss 'GMT'", CultureInfo.InvariantCulture);
                        cookie = $"{front}{time}{back}";
                        start = position + time.Length;
                    }
                    else
                    {
                        start = end;
                    }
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
            var end = cookie.IndexOfAny(ExpiresDelimiters, position);

            if (end != -1 && cookie[end] == ',' && IsWeekdayPrefix(cookie, position, end))
            {
                end = end + 1 < cookie.Length ? cookie.IndexOfAny(ExpiresDelimiters, end + 1) : -1;
            }

            return end == -1 ? cookie.Length : end;
        }

        private static Boolean IsWeekdayPrefix(String cookie, Int32 start, Int32 commaIndex)
        {
            while (start < commaIndex && Char.IsWhiteSpace(cookie[start]))
            {
                start++;
            }

            var length = commaIndex - start;

            if (length < 3 || length > 9)
            {
                return false;
            }

            for (var i = start; i < commaIndex; i++)
            {
                var c = cookie[i];

                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z')))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
