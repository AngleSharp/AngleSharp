namespace AngleSharp.Core.Tests.Library
{
    using AngleSharp.Dom;
    using NUnit.Framework;
    using System.Linq;
    using System.Threading.Tasks;

    /// <summary>
    /// An element creates its attribute map on first need only, so a document whose elements
    /// mostly carry none does not keep an empty map per element.
    /// </summary>
    [TestFixture]
    public class LazyAttributeMapTests
    {
        private const string Html = "<div><p>One</p><p class=x>Two</p><a href=y>Three</a><b>Four</b></div>";

        private static Element Plain(IDocument document) => (Element)document.QuerySelector("p");

        [Test]
        public void ParsedElementWithoutAttributesHasNoMap()
        {
            var document = Html.ToHtmlDocument();

            Assert.IsNull(Plain(document).ExistingAttributes);
            Assert.IsNotNull(((Element)document.QuerySelector("a")).ExistingAttributes);
        }

        [Test]
        public void ReadingDoesNotCreateTheMap()
        {
            var document = Html.ToHtmlDocument();
            var element = Plain(document);

            Assert.IsNull(element.GetAttribute("class"));
            Assert.IsFalse(element.HasAttribute("class"));
            Assert.IsFalse(element.HasAttributes());
            Assert.AreEqual(0, element.GetAttributeNames().Length);
            Assert.IsNull(element.GetAttributeNode("class"));
            Assert.IsFalse(element.RemoveAttribute("class"));
            Assert.AreEqual(2, document.QuerySelectorAll("[class], [href]").Length);
            Assert.AreEqual("<p>One</p>", element.OuterHtml);
            Assert.IsTrue(element.Equals(element.Clone()));
            Assert.AreEqual(0, ((AngleSharp.Html.Dom.IHtmlElement)element).Dataset.Count());
            Assert.IsNull(element.ExistingAttributes);
            Assert.IsNull(((Element)element.Clone()).ExistingAttributes);
        }

        [Test]
        public void PublicMapIsCreatedOnceAndStaysLive()
        {
            var element = Plain(Html.ToHtmlDocument());
            var attributes = ((IElement)element).Attributes;

            Assert.AreEqual(0, attributes.Length);
            Assert.AreSame(attributes, ((IElement)element).Attributes);

            element.SetAttribute("title", "t");

            Assert.AreEqual(1, attributes.Length);
            Assert.AreEqual("t", attributes["title"].Value);
            Assert.AreEqual("<p title=\"t\">One</p>", element.OuterHtml);
        }

        [Test]
        public void ConcurrentFirstAccessGetsOneMap()
        {
            for (var round = 0; round < 20; round++)
            {
                var element = Plain(Html.ToHtmlDocument());
                var maps = new INamedNodeMap[16];

                Parallel.For(0, maps.Length, i => maps[i] = ((IElement)element).Attributes);

                foreach (var map in maps)
                {
                    Assert.AreSame(maps[0], map);
                }
            }
        }
    }
}
