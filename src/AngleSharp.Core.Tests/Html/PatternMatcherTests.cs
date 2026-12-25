namespace AngleSharp.Core.Tests.Html;

using System;
using System.Collections.Generic;
using AngleSharp.Dom;
using AngleSharp.Html;
using AngleSharp.Html.Dom;
using NUnit.Framework;

/// <summary>
/// The evaluation of the pattern attribute. The cases of the first two tests are from
/// html/semantics/forms/constraints/form-validation-validity-patternMismatch.html in WPT.
/// </summary>
[TestFixture]
public class PatternMatcherTests
{
    private static readonly String[] Types = ["text", "search", "tel", "url", "email", "password"];

    [TestCase(null, "abc", false)]
    [TestCase("[A-Z]+", "", false)]
    [TestCase("[A-Z]{1}", "A", false)]
    [TestCase("[A-Z]+", "ABC", false)]
    [TestCase("[a-z]{3,}", "ABCD", true)]
    [TestCase("[A-Z]+", "ABC123", true)]
    [TestCase("(abc", "de", false)]
    [TestCase("a)(b", "de", false)]
    [TestCase("a\\u{10FFFF}", "a\U0010FFFF", false)]
    [TestCase("\\u1234\\cx[5-\\[]{2}", "\u1234\u0018[6", false)]
    [TestCase("\\u1234\\cx[5-\\[]{2}", "\u1234\u0018[4", true)]
    // The pattern as a whole is anchored, not only its first and last alternative
    [TestCase("a|b", "ab", true)]
    [TestCase("a|b", "b", false)]
    // A parenthesis that is no group
    [TestCase("[)]\\)", "))", false)]
    [TestCase("[)]\\)", "x", true)]
    [TestCase("[])]+", ")]", false)]
    [TestCase("[^)]", ")", true)]
    public void PatternMatchesTheWholeValue(String pattern, String value, Boolean mismatch)
    {
        foreach (var type in Types)
        {
            Assert.AreEqual(mismatch, IsMismatch(CreateInput(type, pattern, value)), type);
        }
    }

    [TestCase("[A-Z]{1}", "A,A", false)]
    [TestCase("[A-Z]+", "ABC,ABC", false)]
    [TestCase("[a-z]{3,}", "abcd,ABCD", true)]
    [TestCase("[A-Z]+", "ABCD,ABC123", true)]
    [TestCase("(abc", "de,de", false)]
    [TestCase("a)(b", "de,de", false)]
    [TestCase("a,", "a,", true)]
    [TestCase("[a-z]+@example\\.com", "a@example.com, b@example.com", false)]
    public void PatternAppliesToEveryAddress(String pattern, String value, Boolean mismatch)
    {
        var input = CreateInput("email", pattern, value);
        input.IsMultiple = true;

        Assert.AreEqual(mismatch, IsMismatch(input));
    }

    [Test]
    public void PatternOfUpTo4096CharactersIsEvaluated()
    {
        Assert.IsTrue(IsMismatch(CreateInput("text", new String('a', 4096), "x")));
        Assert.IsFalse(IsMismatch(CreateInput("text", new String('a', 4097), "x")));
    }

    [Test]
    public void ConfiguredMatcherIsUsed()
    {
        var matcher = new RecordingMatcher();
        var config = Configuration.Default.WithOnly<IPatternMatcher>(matcher);

        foreach (var type in Types)
        {
            matcher.Calls.Clear();
            Assert.IsTrue(IsMismatch(CreateInput(type, "a", "a", config)), type);
            CollectionAssert.AreEqual(new[] { "a: a" }, matcher.Calls, type);
        }

        matcher.Calls.Clear();
        Assert.IsFalse(IsMismatch(CreateInput("text", "a", "", config)));
        Assert.IsFalse(IsMismatch(CreateInput("text", "", "a", config)));
        Assert.IsFalse(IsMismatch(CreateInput("number", "a", "1", config)));
        Assert.IsEmpty(matcher.Calls);
    }

    [Test]
    public void PatternsAreIgnoredWithoutAMatcher()
    {
        var config = Configuration.Default.Without<IPatternMatcher>();

        foreach (var type in Types)
        {
            Assert.IsFalse(IsMismatch(CreateInput(type, "a", "b", config)), type);
        }
    }

    private static Boolean IsMismatch(IHtmlInputElement input) => input.Validity.IsPatternMismatch;

    private static IHtmlInputElement CreateInput(String type, String pattern, String value, IConfiguration config = null)
    {
        var input = $"<input type={type}>".ToHtmlDocument(config).QuerySelector<IHtmlInputElement>("input");
        input.Pattern = pattern;
        input.Value = value;
        return input;
    }

    private sealed class RecordingMatcher : IPatternMatcher
    {
        public List<String> Calls { get; } = [];

        public Boolean IsMatch(String pattern, String value)
        {
            Calls.Add($"{pattern}: {value}");
            return false;
        }
    }
}
