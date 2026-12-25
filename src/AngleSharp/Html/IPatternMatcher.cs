namespace AngleSharp.Html
{
    using System;

    /// <summary>
    /// Represents the interface for evaluating the pattern attribute of an
    /// input element. Without such a service patterns are not evaluated.
    /// </summary>
    public interface IPatternMatcher
    {
        /// <summary>
        /// Checks if the pattern matches the whole value, not just a part of it.
        /// Both strings are taken from the document, i.e., they are untrusted.
        /// </summary>
        /// <param name="pattern">The pattern, a JavaScript regular expression.</param>
        /// <param name="value">The value to check.</param>
        /// <returns>
        /// False if the value does not match. A pattern that is invalid, or that
        /// the matcher refuses to evaluate, is no constraint and yields true.
        /// </returns>
        Boolean IsMatch(String pattern, String value);
    }
}
