namespace AngleSharp.Core.Tests.Html
{
    using AngleSharp.Dom;
    using NUnit.Framework;
    using System;

    /// <summary>
    /// Tests (automatically modified and adjusted originally) taken from
    /// http://w3c-test.org/html/dom/documents/dom-tree-accessors/document.body-getter.html
    /// </summary>
    [TestFixture]
    public class DomManipulationTests
    {
        private static IDocument CreateDocument()
        {
            var doc = String.Empty.ToHtmlDocument();
            doc.RemoveChild(doc.DocumentElement);
            return doc;
        }

        [Test]
        public void ChildlessDocument()
        {
            var doc = CreateDocument();
            Assert.IsNull(doc.Body);
        }

        [Test]
        public void ChildlessHtmlElement()
        {
            var doc = CreateDocument();
            doc.AppendChild(doc.CreateElement("html"));
            Assert.IsNull(doc.Body);
        }

        [Test]
        public void BodyFollowedByFramesetInsideTheHtmlElement()
        {
            var doc = CreateDocument();
            var html = doc.AppendChild(doc.CreateElement("html"));
            var b = html.AppendChild(doc.CreateElement("body"));
            html.AppendChild(doc.CreateElement("frameset"));
            Assert.AreEqual(b, doc.Body);
        }

        [Test]
        public void FramesetFollowedByBodyInsideTheHtmlElement()
        {
            var doc = CreateDocument();
            var html = doc.AppendChild(doc.CreateElement("html"));
            var f = html.AppendChild(doc.CreateElement("frameset"));
            html.AppendChild(doc.CreateElement("body"));
            Assert.AreEqual(f, doc.Body);
        }

        [Test]
        public void BodyFollowedByFramesetInsideAnonHtmlElement()
        {
            var doc = CreateDocument();
            var html = doc.AppendChild(doc.CreateElement("http://example.org/test", "html"));
            html.AppendChild(doc.CreateElement("body"));
            html.AppendChild(doc.CreateElement("frameset"));
            Assert.IsNull(doc.Body);
        }

        [Test]
        public void FramesetFollowedByBodyInsideAnonHtmlElement()
        {
            var doc = CreateDocument();
            var html = doc.AppendChild(doc.CreateElement("http://example.org/test", "html"));
            html.AppendChild(doc.CreateElement("frameset"));
            html.AppendChild(doc.CreateElement("body"));
            Assert.IsNull(doc.Body);
        }

        [Test]
        public void NonHtmlBodyFollowedByBodyInsideTheHtmlElement()
        {
            var doc = CreateDocument();
            var html = doc.AppendChild(doc.CreateElement("html"));
            html.AppendChild(doc.CreateElement("http://example.org/test", "body"));
            var b = html.AppendChild(doc.CreateElement("body"));
            Assert.AreEqual(b, doc.Body);
        }

        [Test]
        public void NonHtmlFramesetFollowedByBodyInsideTheHtmlElement()
        {
            var doc = CreateDocument();
            var html = doc.AppendChild(doc.CreateElement("html"));
            html.AppendChild(doc.CreateElement("http://example.org/test", "frameset"));
            var b = html.AppendChild(doc.CreateElement("body"));
            Assert.AreEqual(b, doc.Body);
        }

        [Test]
        public void BodyInsideAnxElementFollowedByBody()
        {
            var doc = CreateDocument();
            var html = doc.AppendChild(doc.CreateElement("html"));
            var x = html.AppendChild(doc.CreateElement("x"));
            x.AppendChild(doc.CreateElement("body"));
            var body = html.AppendChild(doc.CreateElement("body"));
            Assert.AreEqual(body, doc.Body);
        }

        [Test]
        public void FramesetInsideAnXElementFollowedByFrameset()
        {
            var doc = CreateDocument();
            var html = doc.AppendChild(doc.CreateElement("html"));
            var x = html.AppendChild(doc.CreateElement("x"));
            x.AppendChild(doc.CreateElement("frameset"));
            var frameset = html.AppendChild(doc.CreateElement("frameset"));
            Assert.AreEqual(frameset, doc.Body);
        }

        [Test]
        public void BodyAsTheRootNode()
        {
            var doc = CreateDocument();
            doc.AppendChild(doc.CreateElement("body"));
            Assert.IsNull(doc.Body);
        }

        [Test]
        public void FramesetAsTheRootNode()
        {
            var doc = CreateDocument();
            doc.AppendChild(doc.CreateElement("frameset"));
            Assert.IsNull(doc.Body);
        }

        [Test]
        public void BodyAsTheRootNodeWithAFramesetChild()
        {
            var doc = CreateDocument();
            var body = doc.AppendChild(doc.CreateElement("body"));
            body.AppendChild(doc.CreateElement("frameset"));
            Assert.IsNull(doc.Body);
        }

        [Test]
        public void FramesetAsTheRootNodeWithABodyChild()
        {
            var doc = CreateDocument();
            var frameset = doc.AppendChild(doc.CreateElement("frameset"));
            frameset.AppendChild(doc.CreateElement("body"));
            Assert.IsNull(doc.Body);
        }

        [Test]
        public void NonHtmlBodyAsTheRootNode()
        {
            var doc = CreateDocument();
            doc.AppendChild(doc.CreateElement("http://example.org/test", "body"));
            Assert.IsNull(doc.Body);
        }

        [Test]
        public void NonHtmlFramesetAsTheRootNode()
        {
            var doc = CreateDocument();
            doc.AppendChild(doc.CreateElement("http://example.org/test", "frameset"));
            Assert.IsNull(doc.Body);
        }

        [Test]
        public void DocumentTitleExactMatch()
        {
            var doc = "<title>document.title with head blown away</title>".ToHtmlDocument();
            Assert.AreEqual("document.title with head blown away", doc.Title);
        }

        [Test]
        public void DocumentRemoveHeadAndReadOutTitle()
        {
            var doc = "<title>document.title with head blown away</title>".ToHtmlDocument();
            var head = doc.GetElementsByTagName("head")[0];
            Assert.IsNotNull(head);
            head.Parent.RemoveChild(head);
            Assert.AreEqual(0, doc.GetElementsByTagName("head").Length);
            doc.Title = "FAIL";
            Assert.AreEqual("", doc.Title);
        }
        
        [Test]
        public void DocumentFreshTitleAppendedAfterHeadRemoved()
        {
            var doc = "<title>document.title with head blown away</title>".ToHtmlDocument();
            var head = doc.GetElementsByTagName("head")[0];
            Assert.IsNotNull(head);
            head.Parent.RemoveChild(head);
            var title2 = doc.CreateElement("title");
            title2.AppendChild(doc.CreateTextNode("PASS"));
            doc.Body.AppendChild(title2);
            Assert.AreEqual("PASS", doc.Title);
        }
        
        [Test]
        public void DocumentInsertTitleBeforePreviouslyInsertedTitle()
        {
            var doc = "<title>document.title with head blown away</title>".ToHtmlDocument();
            var head = doc.GetElementsByTagName("head")[0];
            Assert.IsNotNull(head);
            head.Parent.RemoveChild(head);
            var title2 = doc.CreateElement("title");
            title2.AppendChild(doc.CreateTextNode("PASS"));
            doc.Body.AppendChild(title2);
            Assert.AreEqual("PASS", doc.Title);
            var title3 = doc.CreateElement("title");
            title3.AppendChild(doc.CreateTextNode("PASS2"));
            doc.DocumentElement.InsertBefore(title3, doc.Body);
            Assert.AreEqual("PASS2", doc.Title);
        }

        [Test]
        public void RemoveAttributeWithSpecialCharacterWorks()
        {
            var document = "<TAG MÍ=\"\" />".ToHtmlDocument();
            var element = document.Body.FirstElementChild;

            Assert.AreEqual(1, element.Attributes.Length);
            element.RemoveAttribute(element.Attributes[0].Name);
            Assert.AreEqual(0, element.Attributes.Length);
        }

        [Test]
        public void RemovingAttributesFromTheFrontKeepsTheRemainingOrder()
        {
            var document = "<div></div>".ToHtmlDocument();
            var element = document.QuerySelector("div");

            for (var i = 0; i < 100; i++)
            {
                element.SetAttribute($"a{i}", i.ToString());
            }

            for (var i = 0; i < 100; i++)
            {
                element.RemoveAttribute($"a{i}");

                Assert.AreEqual(99 - i, element.Attributes.Length);

                if (i < 99)
                {
                    Assert.AreEqual($"a{i + 1}", element.Attributes[0].Name);
                }
            }

            Assert.AreEqual(0, element.Attributes.Length);
        }

        [Test]
        public void RemovingAttributesFromTheBackKeepsTheRemainingOrder()
        {
            var document = "<div></div>".ToHtmlDocument();
            var element = document.QuerySelector("div");

            for (var i = 0; i < 100; i++)
            {
                element.SetAttribute($"a{i}", i.ToString());
            }

            for (var i = 99; i >= 0; i--)
            {
                element.RemoveAttribute($"a{i}");

                Assert.AreEqual(i, element.Attributes.Length);

                if (i > 0)
                {
                    Assert.AreEqual("a0", element.Attributes[0].Name);
                }
            }

            Assert.AreEqual(0, element.Attributes.Length);
        }

        [Test]
        public void RemovingFromTheFrontAndAddingAgainKeepsTheAttributeOrder()
        {
            var document = "<div></div>".ToHtmlDocument();
            var element = document.QuerySelector("div");

            for (var i = 0; i < 40; i++)
            {
                element.SetAttribute($"a{i}", i.ToString());
            }

            element.RemoveAttribute("a0");
            element.SetAttribute("z0", "z");

            Assert.AreEqual(40, element.Attributes.Length);
            Assert.AreEqual("a1", element.Attributes[0].Name);
            Assert.AreEqual("z0", element.Attributes[element.Attributes.Length - 1].Name);

            for (var i = 1; i < 40; i++)
            {
                element.RemoveAttribute($"a{i}");
            }

            Assert.AreEqual(1, element.Attributes.Length);
            Assert.AreEqual("z0", element.Attributes[0].Name);
        }
    }
}
