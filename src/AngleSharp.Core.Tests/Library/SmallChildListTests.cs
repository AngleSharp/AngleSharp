namespace AngleSharp.Core.Tests.Library
{
    using AngleSharp.Dom;
    using NUnit.Framework;
    using System;
    using System.Linq;

    /// <summary>
    /// A child list starts with room for one entry and grows to four with the second, so every
    /// way of adding to a list of one has to find room.
    /// </summary>
    [TestFixture]
    public class SmallChildListTests
    {
        private static String Names(INode parent) => String.Join(",", parent.ChildNodes.Select(m => m.TextContent));

        private static IElement Single(out IDocument document)
        {
            document = "<div><b>1</b></div>".ToHtmlDocument();
            return document.QuerySelector("div");
        }

        private static IElement Bold(IDocument document, String text)
        {
            var element = document.CreateElement("b");
            element.TextContent = text;
            return element;
        }

        [Test]
        public void AppendToSingleChild()
        {
            var div = Single(out var document);

            for (var i = 2; i <= 10; i++)
            {
                div.AppendChild(Bold(document, i.ToString()));
            }

            Assert.AreEqual("1,2,3,4,5,6,7,8,9,10", Names(div));
        }

        [Test]
        public void InsertInFrontOfSingleChild()
        {
            var div = Single(out var document);

            for (var i = 2; i <= 6; i++)
            {
                div.InsertBefore(Bold(document, i.ToString()), div.FirstChild);
            }

            Assert.AreEqual("6,5,4,3,2,1", Names(div));
        }

        [Test]
        public void InsertBetweenAfterGrowing()
        {
            var div = Single(out var document);
            div.AppendChild(Bold(document, "3"));
            div.InsertBefore(Bold(document, "2"), div.LastChild);
            div.Prepend(Bold(document, "0"));

            Assert.AreEqual("0,1,2,3", Names(div));
        }

        [Test]
        public void RemoveAndReaddSingleChild()
        {
            var div = Single(out var document);
            var child = div.FirstChild;
            div.RemoveChild(child);

            Assert.AreEqual(0, div.ChildNodes.Length);

            div.AppendChild(child);
            div.AppendChild(Bold(document, "2"));

            Assert.AreEqual("1,2", Names(div));
        }

        [Test]
        public void ParsedSingleChildrenStayInOrderWhenCloned()
        {
            var document = "<p><a>x</a></p><p><i>y</i>z</p>".ToHtmlDocument();
            var clone = document.Body.Clone(true);

            Assert.AreEqual(document.Body.OuterHtml, ((IElement)clone).OuterHtml);
        }
    }
}
