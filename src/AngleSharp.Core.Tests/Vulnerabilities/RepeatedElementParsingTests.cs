namespace AngleSharp.Core.Tests.Vulnerabilities;

using System;
using System.Diagnostics;
using System.Linq;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using NUnit.Framework;

/// <summary>
/// Elements that affect others of the document, so setting up each of them used to involve a
/// search for those: a base element for the first one with a href, and a checked radio button
/// for the rest of its group, for which the form of each candidate was looked up by its id. The
/// time is bound as in <see cref="DeepStackParsingTests"/>.
/// </summary>
[TimeBound]
public class RepeatedElementParsingTests
{
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(5);

    [TestCase("", "<base>")]
    [TestCase("", "<base href=/a>")]
    [TestCase("", "<br><base href=/a>")]
    [TestCase("", "<a><div><base href=/a>")]
    [TestCase("<template>", "<base href=/a>")]
    [TestCase("", "<template><base href=/a></template>")]
    [TestCase("<table>", "<base href=/a>")]
    public void ManyBaseElements(String start, String content)
    {
        const Int32 count = 40_000;
        var (document, elapsed) = Parse(start + String.Concat(Enumerable.Repeat(content, count)));

        Assert.AreEqual(start + content is "<base href=/a>" or "<br><base href=/a>" or "<a><div><base href=/a>" or "<table><base href=/a>", document.BaseUri.EndsWith("/a"));
        Assert.That(elapsed, Is.LessThan(Bound), $"Parsing {count} times {content} took {elapsed.TotalSeconds:F1}s.");
    }

    [TestCase("", "<input type=radio name=a checked>", 1)]
    [TestCase("", "<input type=radio name=a{0} checked>", 40_000)]
    [TestCase("", "<input type=radio name=a form=none checked>", 1)]
    [TestCase("", "<form><input type=radio name=a checked></form>", 40_000)]
    [TestCase("<template>", "<form><input type=radio name=a checked></form>", 0)]
    public void ManyCheckedRadioButtons(String start, String content, Int32 remaining)
    {
        const Int32 count = 40_000;
        var (document, elapsed) = Parse(start + String.Concat(Enumerable.Range(0, count).Select(i => content.Replace("{0}", i.ToString()))));

        Assert.AreEqual(remaining, document.QuerySelectorAll<IHtmlInputElement>("input").Count(m => m.IsChecked));
        Assert.That(elapsed, Is.LessThan(Bound), $"Parsing {count} times {content} took {elapsed.TotalSeconds:F1}s.");
    }

    [TestCase("", "<form id=f{0}></form><input type=radio name=a form=f{0} checked>", 40_000)]
    [TestCase("", "<form id=f{0}></form><input type=radio name=a{0} form=f{0} checked>", 40_000)]
    [TestCase("", "<form></form><input type=radio name=a form=f{0} checked>", 1)]
    [TestCase("", "<p id=f{0}></p><form></form><input type=radio name=a form=f{0} checked>", 1)]
    [TestCase("", "<template><p id=f></p><input type=radio name=a form=g checked></template><form></form><input type=radio name=a form=f checked>", 1)]
    [TestCase("<form>", "<template><input type=radio name=a checked></template>", 0)]
    [TestCase("", "<svg a=b></svg><form><input type=radio name=a checked></form>", 40_000)]
    public void ManyCheckedRadioButtonsWithTheirForms(String start, String content, Int32 remaining) =>
        ManyCheckedRadioButtons(start, content, remaining);

    [Test]
    public void ManyClonedRadioButtons()
    {
        const Int32 count = 10_000;
        var document = "<input type=radio name=a checked>".ToHtmlDocument();
        var input = document.QuerySelector("input");
        var stopwatch = Stopwatch.StartNew();

        for (var i = 0; i < count; i++)
        {
            document.Body.AppendChild(input.Clone());
        }

        stopwatch.Stop();
        Assert.AreEqual(count + 1, document.QuerySelectorAll("input").Length);
        Assert.That(stopwatch.Elapsed, Is.LessThan(Bound), $"Cloning {count} radio buttons took {stopwatch.Elapsed.TotalSeconds:F1}s.");
    }

    [TestCase("p")]
    [TestCase("svg")]
    [TestCase("math")]
    public void ManyAttributesOfOneElement(String name)
    {
        const Int32 count = 100_000;
        var (document, elapsed) = Parse($"<{name} " + String.Join(" ", Enumerable.Range(0, count).Select(i => "a" + i)) + ">");

        Assert.AreEqual(count, document.QuerySelector(name).Attributes.Length);
        Assert.That(elapsed, Is.LessThan(Bound), $"Parsing {count} attributes took {elapsed.TotalSeconds:F1}s.");
    }

    [Test]
    public void ManyCheckedRadioButtonsOfOtherForms()
    {
        const Int32 count = 40_000;
        var forms = String.Concat(Enumerable.Range(0, count).Select(i => $"<form id=f{i}></form>"));
        var inputs = String.Concat(Enumerable.Range(0, count).Select(i => $"<input type=radio name=a form=f{i} checked>"));
        var (document, elapsed) = Parse(forms + inputs);

        Assert.AreEqual(count, document.QuerySelectorAll<IHtmlInputElement>("input").Count(m => m.IsChecked));
        Assert.That(elapsed, Is.LessThan(Bound), $"Parsing {count} radio buttons of other forms took {elapsed.TotalSeconds:F1}s.");
    }

    [TestCase("<meta>")]
    [TestCase("<meta charset=utf-8>")]
    public void ManyMetaElements(String content)
    {
        // Each meta element can change the encoding, but only a new encoding needs a new search
        // of the source for U+FFFF (#1475)
        const Int32 count = 300_000;
        var (document, elapsed) = Parse(String.Concat(Enumerable.Repeat(content, count)));

        Assert.AreEqual(count, document.Head.ChildElementCount);
        Assert.That(elapsed, Is.LessThan(Bound), $"Parsing {count} times {content} took {elapsed.TotalSeconds:F1}s.");
    }

    private static (IHtmlDocument Document, TimeSpan Elapsed) Parse(String source)
    {
        var stopwatch = Stopwatch.StartNew();
        var document = (IHtmlDocument)source.ToHtmlDocument();
        stopwatch.Stop();
        return (document, stopwatch.Elapsed);
    }
}
