namespace AngleSharp.Core.Tests.Html
{
    using AngleSharp.Dom;
    using AngleSharp.Html.Parser;
    using NUnit.Framework;
    using System;
    using System.Diagnostics;
    using System.Text;

    /// <summary>
    /// Tests for parsing a head with many meta elements, the quadratic case from #1475.
    /// </summary>
    [TestFixture]
    public class MetaElementScalingTests
    {
        private const Int32 Count = 100_000;

        [Test]
        public void ParsingManyMetaElementsIsLinear()
        {
            var html = new StringBuilder("<!doctype html><html><head>");

            for (var i = 0; i < Count; i++)
            {
                html.Append("<meta name=x content=y>");
            }

            html.Append("</head><body><p>done</p></body></html>");
            var parser = new HtmlParser();
            var stopwatch = Stopwatch.StartNew();
            var document = parser.ParseDocument(html.ToString());
            stopwatch.Stop();

            Assert.AreEqual(Count, document.QuerySelectorAll("meta").Length);
            Assert.AreEqual("done", document.Body!.TextContent);

            // A rescan of the whole source for every meta makes this quadratic; the bound is
            // deliberately generous (a linear parse is a fraction of a second) to avoid flakiness.
            Assert.That(stopwatch.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)),
                $"Parsing {Count} meta elements took {stopwatch.Elapsed.TotalSeconds:F1}s; the per-meta source rescan has likely returned.");
        }
    }
}