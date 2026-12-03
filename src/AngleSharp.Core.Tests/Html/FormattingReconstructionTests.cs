namespace AngleSharp.Core.Tests.Html
{
    using AngleSharp.Dom;
    using AngleSharp.Html.Parser;
    using NUnit.Framework;
    using System.Text;

    /// <summary>
    /// Tests for bounding the active formatting elements by the parser's maximum depth,
    /// the quadratic case from #1428.
    /// </summary>
    [TestFixture]
    public class FormattingReconstructionTests
    {
        private static string CreateDocument(int paragraphs)
        {
            var html = new StringBuilder("<!doctype html><body>");

            for (var i = 0; i < paragraphs; i++)
            {
                html.Append("<p><font id=f").Append(i).Append(">t").Append(i);
            }

            return html.ToString();
        }

        private static int CountFonts(int paragraphs, HtmlParserOptions options)
        {
            var document = new HtmlParser(options).ParseDocument(CreateDocument(paragraphs));
            return document.QuerySelectorAll("font").Length;
        }

        [Test]
        public void DefaultReconstructsEveryFormattingElement()
        {
            Assert.AreEqual(55, CountFonts(10, new HtmlParserOptions()));
        }

        [Test]
        public void DefaultDepthLeavesDocumentsBelowTheLimitUnchanged()
        {
            Assert.AreEqual(5050, CountFonts(100, new HtmlParserOptions()));
        }

        [Test]
        public void MaximumDepthBoundsTheFormattingElements()
        {
            Assert.AreEqual(490, CountFonts(100, new HtmlParserOptions
            {
                MaximumDepth = 4,
            }));
        }

        [Test]
        public void DefaultDepthBoundsPathologicalDocuments()
        {
            Assert.AreEqual(381672, CountFonts(1000, new HtmlParserOptions()));
        }

        [Test]
        public void LiftingMaximumDepthRestoresEveryFormattingElement()
        {
            Assert.AreEqual(5050, CountFonts(100, new HtmlParserOptions
            {
                MaximumDepth = int.MaxValue,
            }));
        }
    }
}
