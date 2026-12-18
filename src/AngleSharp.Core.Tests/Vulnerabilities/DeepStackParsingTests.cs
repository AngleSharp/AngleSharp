namespace AngleSharp.Core.Tests.Vulnerabilities;

using System;
using System.Diagnostics;
using System.Linq;
using AngleSharp.Dom;
using NUnit.Framework;

/// <summary>
/// Shapes that keep thousands of elements open, which took the tree builder time in proportion
/// to the number of tokens times the number of open elements (#1427): most block start tags
/// and every stray &lt;/p&gt; asked whether a p is in button scope by walking the whole stack of
/// open elements, and reconstructing the active formatting elements looked each entry up from
/// the bottom of it. These pin the trees, and bound the time generously enough to stay clear
/// of a slow machine; each took tens of seconds before.
/// </summary>
public class DeepStackParsingTests
{
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(5);

    [Test]
    public void ManyUnclosedBlockElements()
    {
        const Int32 count = 100_000;
        var source = String.Concat(Enumerable.Repeat("<div>", count)) + "x";

        var (document, elapsed) = Parse(source);

        Assert.AreEqual(count, document.QuerySelectorAll("div").Length);
        Assert.AreEqual("x", document.Body.TextContent);
        Assert.That(elapsed, Is.LessThan(Bound), $"Parsing {count} unclosed divs took {elapsed.TotalSeconds:F1}s.");
    }

    [Test]
    public void ManyStrayParagraphEndTagsUnderManyOpenElements()
    {
        const Int32 count = 20_000;
        var source = String.Concat(Enumerable.Repeat("<div>", count)) + String.Concat(Enumerable.Repeat("</p>", count));

        var (document, elapsed) = Parse(source);

        // Each stray </p> inserts an empty p (HTML 13.2.6.4.7) where the depth limit allows.
        Assert.AreEqual(count, document.QuerySelectorAll("div").Length);
        Assert.AreEqual(count, document.QuerySelectorAll("p").Length);
        Assert.IsTrue(document.QuerySelectorAll("p").All(p => p.ChildNodes.Length == 0));
        Assert.That(elapsed, Is.LessThan(Bound), $"Parsing {count} stray </p> took {elapsed.TotalSeconds:F1}s.");
    }

    [Test]
    public void ManyFormattingElementsUnderManyOpenElements()
    {
        const Int32 count = 30_000;
        var source = String.Concat(Enumerable.Repeat("<span><b>x", count));

        var (document, elapsed) = Parse(source);

        // Every b stays open, so nothing is reconstructed and no b is cloned.
        Assert.AreEqual(count, document.QuerySelectorAll("span").Length);
        Assert.AreEqual(count, document.QuerySelectorAll("b").Length);
        Assert.AreEqual(new String('x', count), document.Body.TextContent);
        Assert.That(elapsed, Is.LessThan(Bound), $"Parsing {count} nested <span><b> took {elapsed.TotalSeconds:F1}s.");
    }

    [TestCase("<a><b>", "a", "b")]
    [TestCase("<nobr><b>", "nobr", "b")]
    [TestCase("<b><i></b>", "b", "i")]
    public void ManyMisnestedFormattingElements(String pair, String closed, String reopened)
    {
        const Int32 count = 150_000;
        var source = String.Concat(Enumerable.Repeat(pair, count)) + "x";

        var (document, elapsed) = Parse(source);

        // Each pair closes the first element, which takes the second one with it. That one is
        // reconstructed and stays open, so the stack of open elements grows with every pair,
        // and the adoption agency searched it from the bottom for an element near its top.
        var expected = pair.Contains("</") ? 2 * count : 2 * count - 1;
        Assert.AreEqual(count, document.QuerySelectorAll(closed).Length);
        Assert.AreEqual(expected, document.QuerySelectorAll(reopened).Length);
        Assert.AreEqual("x", document.Body.TextContent);
        Assert.That(elapsed, Is.LessThan(Bound), $"Parsing {count} times {pair} took {elapsed.TotalSeconds:F1}s.");
    }

    [Test]
    public void MisnestedFormattingElementsNestInTheReconstructedOnes()
    {
        // HTML 13.2.6.4.7: an a start tag with an a in the list of active formatting elements
        // runs the adoption agency for it and then reconstructs the formatting elements.
        var document = "<a><b>1<a><b>2<a><b>3".ToHtmlDocument();

        Assert.AreEqual("<a><b>1</b></a><b><a><b>2</b></a><b><a><b>3</b></a></b></b>", document.Body.InnerHtml);
    }

    [TestCase("<p>a<button><div>b</div></button>c", "<p>a<button><div>b</div></button>c</p>")]
    [TestCase("<p>a<div>b", "<p>a</p><div>b</div>")]
    [TestCase("<div><p>a</div><div>b", "<div><p>a</p></div><div>b</div>")]
    [TestCase("<p>a<svg><p>b", "<p>a<svg></svg></p><p>b</p>")]
    public void BlockStartTagsCloseOnlyAParagraphInButtonScope(String source, String expected)
    {
        // A button ends the button scope, so a block inside it leaves the p around it open:
        // knowing that a p is open does not answer the question by itself.
        var document = source.ToHtmlDocument();

        Assert.AreEqual(expected, document.Body.InnerHtml);
    }

    [Test]
    public void FormattingIsReconstructedTheSameAtAnyDepth(
        [Values(0, 60, 63, 64, 65, 66, 200)] Int32 depth,
        [Values("<b><i>x</b>y<p>z", "<b>1<p>2</b>3</p>4", "<a><b><p>x</a>y</b>z", "<a><b>1<a><b>2<a><b>3", "<i>1<table><tr><td>2</i>3</td></tr></table>4")] String fragment)
    {
        // The set of open elements is only created once the stack gets deep, so the same
        // markup is parsed below, at and above that point, also while the adoption agency
        // and the reconstruction of the active formatting elements change the stack.
        var expected = fragment.ToHtmlDocument().Body.InnerHtml;
        var document = (String.Concat(Enumerable.Repeat("<div>", depth)) + fragment).ToHtmlDocument();
        var container = depth == 0 ? document.Body : document.QuerySelectorAll("div").Last();

        Assert.AreEqual(expected, container.InnerHtml);
    }

    private static (IDocument Document, TimeSpan Elapsed) Parse(String source)
    {
        var stopwatch = Stopwatch.StartNew();
        var document = ("<!DOCTYPE html><body>" + source).ToHtmlDocument();
        stopwatch.Stop();
        return (document, stopwatch.Elapsed);
    }
}
