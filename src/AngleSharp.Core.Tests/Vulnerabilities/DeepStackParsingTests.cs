namespace AngleSharp.Core.Tests.Vulnerabilities;

using System;
using System.Diagnostics;
using System.Linq;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using NUnit.Framework;

/// <summary>
/// Shapes that keep thousands of elements open, which took the tree builder time in proportion
/// to the number of tokens times the number of open elements (#1427): most block start tags
/// and every stray &lt;/p&gt; asked whether a p is in button scope by walking the whole stack of
/// open elements, and reconstructing the active formatting elements looked each entry up from
/// the bottom of it. The same goes for every other question about the stack, and for the depth
/// of elements that the adoption agency nested past the limit. These pin the trees, and bound
/// the time generously enough to stay clear of a slow machine; each took tens of seconds before.
/// </summary>
public class DeepStackParsingTests
{
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(5);

    [TimeBound]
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

    [TimeBound]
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

    [TimeBound]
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

    [TimeBound]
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

    // A tag that leaves the stack as deep as it has been, under many open elements: every one
    // of them asks for an element that is not there, or for one at the bottom of the stack
    [TimeBound]
    [TestCase("", "<span>", "</x>", 0)]
    [TestCase("", "<b>", "</i>", 0)]
    [TestCase("", "<span>", "</div>", 0)]
    [TestCase("", "<span>", "</h1>", 0)]
    [TestCase("", "<div>", "</li>", 0)]
    [TestCase("", "<div>", "</template>", 0)]
    [TestCase("", "<div>", "<button></button>", 1)]
    [TestCase("", "<div>", "<li></li>", 1)]
    [TestCase("", "<div>", "<dd></dd>", 1)]
    [TestCase("", "<div>", "<table></table>", 1)]
    [TestCase("", "<div>", "<select></select>", 1)]
    [TestCase("<ruby>", "<div>", "<rt></rt>", 1)]
    [TestCase("<table><td>", "<div>", "</thead>", 0)]
    [TestCase("<svg>", "<g>", "</x>", 0)]
    [TestCase("<p><button>", "<div>", "<div></div>", 1)]
    public void ManyTagsUnderManyOpenElements(String start, String open, String tags, Int32 added)
    {
        const Int32 count = 60_000;
        var outer = start.ToHtmlDocument().All.Length;
        var source = start + String.Concat(Enumerable.Repeat(open, count)) + String.Concat(Enumerable.Repeat(tags, count));

        var (document, elapsed) = Parse(source);

        Assert.AreEqual(outer + (1 + added) * count, document.All.Length);
        Assert.That(elapsed, Is.LessThan(Bound), $"Parsing {count} times {open} and {tags} took {elapsed.TotalSeconds:F1}s.");
    }

    // The adoption agency moves each block below the previous one, which nests them past the
    // maximum depth until the tree has been built
    [TimeBound]
    [TestCase("<a><div>", "", "div")]
    [TestCase("<a><div><div>", "", "div")]
    [TestCase("<font><div></font>", "", "div")]
    [TestCase("<font><div></font>", "<iframe></iframe>", "div")]
    [TestCase("<div>", "</b>", "div")]
    [TestCase("<div>", "</b>x<br>", "div")]
    public void ManyMisnestedBlockElements(String blocks, String tags, String block)
    {
        const Int32 count = 30_000;
        var source = "<b>" + String.Concat(Enumerable.Repeat(blocks, count)) + String.Concat(Enumerable.Repeat(tags, count));

        var (document, elapsed) = Parse(source);

        var perUnit = blocks.Split(new[] { "<" + block + ">" }, StringSplitOptions.None).Length - 1;
        Assert.AreEqual(perUnit * count, document.QuerySelectorAll(block).Length);
        Assert.That(elapsed, Is.LessThan(Bound), $"Parsing {count} times {blocks} and {tags} took {elapsed.TotalSeconds:F1}s.");
    }

    [TimeBound]
    [TestCase("<b>", "<span><div>", "</b>")]
    [TestCase("<b>", "<span><div>", "</b><br>")]
    [TestCase("<b><i>", "<span><div>", "</b></i>")]
    public void ManyElementsDroppedFromWithinTheStack(String start, String open, String tags)
    {
        // Each end tag closes the span between the formatting element and the furthest block,
        // i.e., takes it out from below all of the elements that are still open
        const Int32 count = 40_000;
        var source = start + String.Concat(Enumerable.Repeat(open, count)) + String.Concat(Enumerable.Repeat(tags, count));

        var (document, elapsed) = Parse(source);

        Assert.AreEqual(count, document.QuerySelectorAll("div").Length);
        Assert.That(elapsed, Is.LessThan(Bound), $"Parsing {count} times {open} and {tags} took {elapsed.TotalSeconds:F1}s.");
    }

    [TimeBound]
    [Test]
    public void ManyElementsMovedWithinTheChildrenOfTheirParent()
    {
        // Past the maximum depth they are all children of the same element, where the end tags
        // take them out at two places in turn
        const Int32 count = 120_000;
        var blocks = String.Concat(Enumerable.Repeat("<span><div>", count));
        var source = "<b>" + blocks + "<i>" + blocks + String.Concat(Enumerable.Repeat("</b></i>", count));

        var (document, elapsed) = Parse(source);

        Assert.AreEqual(2 * count, document.QuerySelectorAll("div").Length);
        Assert.That(elapsed, Is.LessThan(Bound), $"Parsing {count} times </b></i> took {elapsed.TotalSeconds:F1}s.");
    }

    [TimeBound]
    [TestCase("x")]
    [TestCase("<br>")]
    public void ManyFosterParentedNodesInNestedTables(String content)
    {
        // Past the maximum depth the tables follow each other, so the one that the content goes
        // in front of is further and further away from the last child
        const Int32 count = 150_000;
        var source = String.Concat(Enumerable.Repeat("<table><tr><td>", count)) + String.Concat(Enumerable.Repeat("</td>" + content + "</table>", count));

        var (document, elapsed) = Parse(source);

        Assert.AreEqual(count, document.QuerySelectorAll("table").Length);
        Assert.That(elapsed, Is.LessThan(Bound), $"Parsing {count} nested tables with {content} took {elapsed.TotalSeconds:F1}s.");
    }

    [TimeBound]
    [Test]
    public void ManyFormattingElementsUnderManyScopeMarkers()
    {
        // Every cell puts a marker on the list of active formatting elements, which is searched
        // for each b. The maximum depth only bounds the elements of that list.
        const Int32 count = 40_000;
        var source = String.Concat(Enumerable.Repeat("<table><td>", count)) + String.Concat(Enumerable.Repeat("<b></b>", count));

        var (document, elapsed) = Parse(source);

        Assert.AreEqual(count, document.QuerySelectorAll("td").Length);
        Assert.AreEqual(count, document.QuerySelectorAll("b").Length);
        Assert.That(elapsed, Is.LessThan(Bound), $"Parsing {count} b in {count} cells took {elapsed.TotalSeconds:F1}s.");
    }

    // Each end tag of an object takes back one marker, also if several of them follow each
    // other. The p closes the i, which is then reconstructed in the next one - unless it has
    // been dropped because the maximum depth also bounds the active formatting elements.
    [TestCase(512, "<head></head><body><p><i>1<object><object><b>2<object><u>3</u></object>4</b></object>5</object>6</i></p><p><i>7</i></p></body>")]
    [TestCase(2, "<head></head><body></body><p></p><i>16</i><object>5</object><object></object><b>24</b><object></object><u>3</u><p>7</p>")]
    public void FormattingStaysWithinItsScopeMarker(Int32 maximumDepth, String expected)
    {
        var parser = new HtmlParser(new HtmlParserOptions { MaximumDepth = maximumDepth });
        var document = parser.ParseDocument("<p><i>1<object><object><b>2<object><u>3</object>4</object>5</object>6</p><p>7");

        Assert.AreEqual(expected, document.DocumentElement.InnerHtml);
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

    [Test]
    public void TagsAreHandledTheSameAtAnyDepth(
        [Values(60, 63, 64, 65, 200)] Int32 depth,
        [Values(
            "<p>a<button><div>b</p>c</button>d",
            "<p>a<table><tr><td><p>b</p>c</td></tr></table>d",
            "<ul><li>a<ol><li>b</ul>c</li>d",
            "<ul><li>a<div><li>b<span><li>c",
            "<dl><dd>a<div><dt>b<button><dd>c</dl>d",
            "<li>a<button>b</li>c</button>d",
            "<span>a<div>b</span>c</div>d",
            "<h1>a<span>b</h2>c</h1>d",
            "<h1>a<button>b</h1>c</button>d",
            "<ruby>a<span><rt>b<rp>c</ruby>d",
            "<button>a<span>b<button>c</button>d</button>e",
            "<form>a<div>b</form>c</div>d",
            "<table><caption>a<div></caption><tr><td>b</tbody>c</table>d",
            "<table><td>a<table><td>b</tr>c</table>d</td></table>e",
            "<select><option>a</select>b<table><td><select>c</table>d",
            "<template>a<div></template>b</template>c",
            "<svg><g>a<desc><div>b</g>c</svg>d</desc>e</svg>f",
            "<svg><foreignObject>a<p>b</foreignobject>c</p>d</svg>e",
            "<math><mi>a<b>b</mi>c</b>d</math>e",
            "<object><b>a</object>b</b>c",
            "<b>1<i>2<u>3<s>4<em>5<p>6</b>7</i>8</p>9")] String fragment)
    {
        // What is open above the threshold is looked up instead of walked: the names, what ends
        // each kind of scope, and what the insertion mode follows from
        var expected = ("<div>" + fragment).ToHtmlDocument().QuerySelector("div").InnerHtml;
        var document = (String.Concat(Enumerable.Repeat("<div id=d>", depth)) + fragment).ToHtmlDocument();

        Assert.AreEqual(expected, document.QuerySelectorAll("#d").Last().InnerHtml);
    }

    // Trees at the limit that the adoption agency nested past it, as they have always been
    [TestCase("<a><div>1<a><div>2<a><div>3<a>4",
        "<a></a><div><a>1</a><a></a><div></div><a>2</a><div></div><a>3</a><a></a><a>4</a></div>")]
    [TestCase("<b><div>1<div>2<div>3</b>4</div>5",
        "<b></b><div><b>1</b><div>5</div><b>2</b><div>4</div><b>3</b></div>")]
    [TestCase("<b><i><div>1<span><div>2</b>3</i>4<p>5",
        "<b><i></i><span></span></b><i></i><div><i></i><b>1</b><div>4</div><i>3</i><b>2</b><p>5</p></div>")]
    [TestCase("<div><div><b><p>1<template><i>2</i></template><u>3</b>4",
        "<div><div></div><p></p><b>1</b><b></b><template></template><i>2</i><u>3</u><u>4</u></div>")]
    public void MisnestedElementsAtTheMaximumDepth(String source, String expected)
    {
        var parser = new HtmlParser(new HtmlParserOptions { MaximumDepth = 4 });
        var document = parser.ParseDocument(source);

        Assert.AreEqual(expected, document.Body.InnerHtml);
    }

    private static (IDocument Document, TimeSpan Elapsed) Parse(String source)
    {
        var stopwatch = Stopwatch.StartNew();
        var document = ("<!DOCTYPE html><body>" + source).ToHtmlDocument();
        stopwatch.Stop();
        return (document, stopwatch.Elapsed);
    }
}
