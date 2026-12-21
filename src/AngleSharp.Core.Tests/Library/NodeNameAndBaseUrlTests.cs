namespace AngleSharp.Core.Tests.Library
{
    using AngleSharp.Dom;
    using NUnit.Framework;
    using System;

    /// <summary>
    /// A node no longer keeps its name or an explicit base URL in fields of its own: the name
    /// comes from its type or its class, and a base URL set below the document is kept aside.
    /// </summary>
    [TestFixture]
    public class NodeNameAndBaseUrlTests
    {
        [Test]
        public void EveryNodeTypeKeepsItsName()
        {
            var document = "<!doctype html><svg:x></svg:x><p>Text<!--c--></p>".ToHtmlDocument();
            var p = document.QuerySelector("p");

            Assert.AreEqual("#document", document.NodeName);
            Assert.AreEqual("html", document.Doctype.NodeName);
            Assert.AreEqual("P", p.NodeName);
            Assert.AreEqual("P", p.TagName);
            Assert.AreEqual("#text", p.FirstChild.NodeName);
            Assert.AreEqual("#comment", p.LastChild.NodeName);
            Assert.AreEqual("#document-fragment", document.CreateDocumentFragment().NodeName);
            Assert.AreEqual("target", document.CreateProcessingInstruction("target", "data").NodeName);
            Assert.AreEqual("svg:x", document.CreateElement("http://example.test/ns", "svg:x").NodeName);
            Assert.AreEqual("#shadow-root", document.CreateElement("div").AttachShadow().NodeName);
        }

        [Test]
        public void ClonesKeepTheirName()
        {
            var document = "<!doctype html><p>Text<!--c--></p>".ToHtmlDocument();
            var clone = (IDocument)document.Clone(true);

            Assert.AreEqual("html", clone.Doctype.NodeName);
            Assert.AreEqual("P", clone.QuerySelector("p").NodeName);
            Assert.AreEqual("#text", clone.QuerySelector("p").FirstChild.NodeName);
            Assert.AreEqual("target", document.CreateProcessingInstruction("target", "data").Clone().NodeName);
        }

        [Test]
        public void NodeTypeFromOutsideTheLibraryKeepsTheNameItGives()
        {
            var document = "<p></p>".ToHtmlDocument();

            Assert.AreEqual("custom", new NamedNode((Document)document, "custom", NodeType.Element).NodeName);
            Assert.AreEqual("#text", new NamedNode((Document)document, "#text", NodeType.Text).NodeName);
            Assert.AreEqual(String.Empty, new NamedNode((Document)document, null, NodeType.Element).NodeName);
        }

        [Test]
        public void ExplicitBaseUrlAppliesToTheSubtreeAndCanBeCleared()
        {
            var document = "<div><p><a href=x>x</a></p></div><b></b>".ToHtmlDocument();
            var div = (Node)document.QuerySelector("div");
            var a = document.QuerySelector("a");
            var b = document.QuerySelector("b");
            var original = b.BaseUri;

            div.BaseUrl = new Url("https://example.test/dir/");

            Assert.AreEqual("https://example.test/dir/", a.BaseUri);
            Assert.AreEqual("https://example.test/dir/x", ((AngleSharp.Html.Dom.IHtmlAnchorElement)a).Href);
            Assert.AreEqual(original, b.BaseUri);

            var clone = (INode)div.Clone(true);
            Assert.AreEqual("https://example.test/dir/", clone.BaseUri);

            div.BaseUrl = null;

            Assert.AreEqual(original, a.BaseUri);
            Assert.AreEqual("https://example.test/dir/", clone.BaseUri);
        }

        [Test]
        public void NearestExplicitBaseUrlWins()
        {
            var document = "<div><p><span></span></p></div>".ToHtmlDocument();
            ((Node)document.QuerySelector("div")).BaseUrl = new Url("https://example.test/outer/");
            ((Node)document.QuerySelector("p")).BaseUrl = new Url("https://example.test/inner/");

            Assert.AreEqual("https://example.test/inner/", document.QuerySelector("span").BaseUri);
            Assert.AreEqual("https://example.test/outer/", document.QuerySelector("div").BaseUri);
        }

        [Test]
        public void DocumentBaseUrlAppliesToItsTreeAheadOfBaseButNotToDetachedNodes()
        {
            var document = "<base href='https://example.test/base/'><p></p>".ToHtmlDocument();
            ((Node)document).BaseUrl = new Url("https://example.test/explicit/");
            var detached = document.CreateElement("div");

            Assert.AreEqual("https://example.test/explicit/", document.BaseUri);
            Assert.AreEqual("https://example.test/explicit/", document.QuerySelector("p").BaseUri);
            Assert.AreEqual("https://example.test/base/", detached.BaseUri);
            Assert.AreEqual("https://example.test/explicit/", ((IDocument)document.Clone(true)).BaseUri);
        }

        private sealed class NamedNode : Node
        {
            public NamedNode(Document owner, String name, NodeType type)
                : base(owner, name, type)
            {
            }

            public override Node Clone(Document newOwner, Boolean deep) => throw new NotSupportedException();
        }
    }
}
