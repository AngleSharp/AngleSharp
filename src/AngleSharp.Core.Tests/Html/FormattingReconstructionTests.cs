namespace AngleSharp.Core.Tests.Html
{
    using AngleSharp.Dom;
    using AngleSharp.Html.Parser;
    using NUnit.Framework;
    using System.Text;

    /// <summary>
    /// Tests for limiting how many active formatting elements a reconstruction may reopen,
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
        public void DefaultLimitBoundsPathologicalDocuments()
        {
            Assert.AreEqual(228, CountFonts(100, new HtmlParserOptions()));
        }

        [Test]
        public void DefaultDocumentLimitBoundsLongDocuments()
        {
            Assert.AreEqual(428, CountFonts(300, new HtmlParserOptions()));
        }

        [Test]
        public void MaximumReconstructedElementsLimitsEachReconstruction()
        {
            Assert.AreEqual(74, CountFonts(20, new HtmlParserOptions
            {
                MaximumReconstructedElements = 3,
            }));
        }

        [Test]
        public void MaximumReconstructedElementsPerDocumentLimitsTheTotal()
        {
            Assert.AreEqual(30, CountFonts(20, new HtmlParserOptions
            {
                MaximumReconstructedElements = 3,
                MaximumReconstructedElementsPerDocument = 10,
            }));
        }

        [Test]
        public void ZeroLimitsDisableTheDefaults()
        {
            Assert.AreEqual(5050, CountFonts(100, new HtmlParserOptions
            {
                MaximumReconstructedElements = 0,
                MaximumReconstructedElementsPerDocument = 0,
            }));
        }
    }
}
