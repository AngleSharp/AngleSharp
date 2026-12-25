namespace AngleSharp.Html
{
    using System;
    using System.Diagnostics;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Evaluates patterns with the regular expressions of .NET. Patterns longer
    /// than 4096 characters and patterns that take too long are ignored.
    /// </summary>
    public class DefaultPatternMatcher : IPatternMatcher
    {
        // The timeout does not cover the construction of a Regex, which takes time quadratic in
        // the length of some patterns: tens of milliseconds at this length, seconds at 64 KB.
        private const Int32 MaxPatternLength = 4096;

        private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(100);

        internal static readonly DefaultPatternMatcher Instance = new();

        /// <inheritdoc />
        public virtual Boolean IsMatch(String pattern, String value)
        {
            if (pattern.Length <= MaxPatternLength && !ClosesForeignGroup(pattern))
            {
                try
                {
                    // HTML 4.10.5.3.6 anchors the pattern at both ends. The anchor in front is also
                    // what keeps .NET from searching for a literal prefix, which it writes out for
                    // every repetition: (?:(?:a){4}){4} nested 15 times needs a billion characters.
                    var regex = new Regex($"^(?:{pattern})\\z", RegexOptions.ECMAScript | RegexOptions.CultureInvariant, Timeout);
                    return regex.IsMatch(value);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("Error while matching the pattern: {0}.", ex);
                }
            }

            return true;
        }

        /// <summary>
        /// Checks if the pattern has a closing parenthesis without an opening one. Such a pattern
        /// is invalid, but a)(b would become valid, and lose the anchors, by the group around it.
        /// </summary>
        private static Boolean ClosesForeignGroup(String pattern)
        {
            var depth = 0;

            for (var i = 0; i < pattern.Length; i++)
            {
                switch (pattern[i])
                {
                    case '\\':
                        i++;
                        break;
                    case '[':
                        i = FindEndOfClass(pattern, i);
                        break;
                    case '(':
                        depth++;
                        break;
                    case ')' when --depth < 0:
                        return true;
                }
            }

            return false;
        }

        private static Int32 FindEndOfClass(String pattern, Int32 index)
        {
            index++;

            if (index < pattern.Length && pattern[index] == '^')
            {
                index++;
            }

            // .NET takes a closing bracket right at the start as a member of the class
            for (var i = index; i < pattern.Length; i++)
            {
                if (pattern[i] == '\\')
                {
                    i++;
                }
                else if (pattern[i] == ']' && i > index)
                {
                    return i;
                }
            }

            return pattern.Length;
        }
    }
}
