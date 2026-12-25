namespace AngleSharp.Core.Tests.Html;

using NUnit.Framework;

/// <summary>
/// Fragments parsed with an SVG or MathML context element. Cases from web-platform-tests,
/// html/syntax/parsing/resources/foreign-fragment.dat (numbered by position in the file).
/// </summary>
[TestFixture]
public class ForeignFragmentTests
{
    [Test]
    public void ForeignEndTagPBreaksOutInSvgFragment()
    {
        // foreign-fragment.dat #62
        var source = "</p><foo>";
        var expected = new[]
        {
            "| <p>",
            "| <svg foo>",
        };

        TreeDump.AssertFragment(source, "svg svg", expected);
    }

    [Test]
    public void ForeignEndTagBrBreaksOutInSvgFragment()
    {
        // foreign-fragment.dat #63
        var source = "</br><foo>";
        var expected = new[]
        {
            "| <br>",
            "| <svg foo>",
        };

        TreeDump.AssertFragment(source, "svg svg", expected);
    }

    [Test]
    public void ForeignEndTagPBreaksOutInMathFragment()
    {
        // Same rule with a MathML context: </p> is reprocessed in body, which inserts an empty p
        var source = "</p><foo>";
        var expected = new[]
        {
            "| <p>",
            "| <math foo>",
        };

        TreeDump.AssertFragment(source, "math math", expected);
    }
}
