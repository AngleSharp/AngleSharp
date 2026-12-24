namespace AngleSharp.Core.Tests.Library
{
    using AngleSharp.Dom;
    using AngleSharp.Html.Dom;
    using NUnit.Framework;
    using System.Collections.Generic;

    /// <summary>
    /// Replacing children, outer and inner HTML and attributes, checked against the DOM and HTML
    /// specifications: what ends up in the tree and what a mutation observer is told.
    /// </summary>
    [TestFixture]
    public class DomReplacementTests
    {
        [Test]
        public void ReplaceChildrenWithFragmentEmptiesTheFragment()
        {
            var document = "<div id=d><span>old</span></div>".ToHtmlDocument();
            var div = document.GetElementById("d");
            var fragment = document.CreateDocumentFragment();
            var a = document.CreateElement("a");
            var b = document.CreateElement("b");
            fragment.AppendChild(a);
            fragment.AppendChild(b);

            div.ReplaceChildren(fragment);

            Assert.AreEqual(0, fragment.ChildNodes.Length);
            Assert.AreEqual(2, div.ChildNodes.Length);
            Assert.AreSame(div, a.Parent);
            Assert.AreSame(div, b.Parent);

            // reusing the fragment must not take the nodes back out of the div
            fragment.AppendChild(document.CreateElement("i"));
            div.ReplaceChildren(fragment);
            Assert.AreEqual(1, div.ChildNodes.Length);
            Assert.AreEqual("I", div.FirstElementChild.TagName);
            Assert.IsNull(a.Parent);
        }

        [Test]
        public void InnerHtmlReportsTheReplacementOnce()
        {
            var document = "<div id=d><span>old</span></div>".ToHtmlDocument();
            var div = document.GetElementById("d");
            var records = new List<IMutationRecord>();
            var observer = new MutationObserver((mut, _) => records.AddRange(mut));
            observer.Connect(div, childList: true);

            div.InnerHtml = "<a></a><b></b>";
            observer.Trigger();

            Assert.AreEqual(1, records.Count);
            Assert.AreEqual(2, records[0].Added.Length);
            Assert.AreEqual(1, records[0].Removed.Length);
        }

        [Test]
        public void DocumentAppendPrependAndReplaceChildrenWithSeveralNodes()
        {
            var document = "".ToHtmlDocument();
            var c1 = document.CreateComment("1");
            var c2 = document.CreateComment("2");
            var c3 = document.CreateComment("3");
            var c4 = document.CreateComment("4");

            document.Append(c1, c2);
            Assert.AreSame(c2, document.LastChild);
            Assert.AreSame(c1, c2.PreviousSibling);

            document.Prepend(c3, c4);
            Assert.AreSame(c3, document.FirstChild);
            Assert.AreSame(c4, c3.NextSibling);

            document.ReplaceChildren(c1, c2);
            Assert.AreEqual(2, document.ChildNodes.Length);
            Assert.AreSame(c1, document.FirstChild);
            Assert.AreSame(c2, document.LastChild);
        }

        [Test]
        public void DocumentReplaceChildrenAdoptsANodeOfAnotherDocument()
        {
            var document = "".ToHtmlDocument();
            var other = "".ToHtmlDocument();
            var comment = other.CreateComment("x");

            document.ReplaceChildren(comment);

            Assert.AreEqual(1, document.ChildNodes.Length);
            Assert.AreSame(document, comment.Owner);
        }

        [Test]
        public void ReplaceChildWithFragmentReportsTheAddedNodesAndSiblings()
        {
            var document = "<div id=d><a></a><b></b><i></i></div>".ToHtmlDocument();
            var div = document.GetElementById("d");
            var a = div.Children[0];
            var b = div.Children[1];
            var i = div.Children[2];
            var fragment = document.CreateDocumentFragment();
            var x = document.CreateElement("x");
            var y = document.CreateElement("y");
            fragment.AppendChild(x);
            fragment.AppendChild(y);
            var records = new List<IMutationRecord>();
            var observer = new MutationObserver((mut, _) => records.AddRange(mut));
            observer.Connect(div, childList: true);

            div.ReplaceChild(fragment, b);
            observer.Trigger();

            Assert.AreEqual(1, records.Count);
            Assert.AreEqual(2, records[0].Added.Length);
            Assert.AreSame(x, records[0].Added[0]);
            Assert.AreSame(y, records[0].Added[1]);
            Assert.AreEqual(1, records[0].Removed.Length);
            Assert.AreSame(b, records[0].Removed[0]);
            Assert.AreSame(a, records[0].PreviousSibling);
            Assert.AreSame(i, records[0].NextSibling);
        }

        [Test]
        public void ReplaceChildWithItsPreviousSiblingReportsTheSiblingBeforeThat()
        {
            var document = "<div id=d><a></a><b></b><i></i></div>".ToHtmlDocument();
            var div = document.GetElementById("d");
            var a = div.Children[0];
            var b = div.Children[1];
            var i = div.Children[2];
            var records = new List<IMutationRecord>();
            var observer = new MutationObserver((mut, _) => records.AddRange(mut));
            observer.Connect(div, childList: true);

            div.ReplaceChild(b, i);
            observer.Trigger();

            // adopting b removes it first, which is a record of its own (DOM 4.2.3, replace step 9)
            Assert.AreEqual(2, records.Count);
            Assert.AreSame(b, records[0].Removed[0]);
            Assert.AreSame(b, records[1].Added[0]);
            Assert.AreSame(i, records[1].Removed[0]);
            Assert.AreSame(a, records[1].PreviousSibling);
            Assert.IsNull(records[1].NextSibling);
        }

        [Test]
        public void OuterHtmlInsideDocumentFragment()
        {
            var document = "".ToHtmlDocument();
            var fragment = document.CreateDocumentFragment();
            var before = document.CreateComment("before");
            var div = document.CreateElement("div");
            var after = document.CreateComment("after");
            fragment.AppendChild(before);
            fragment.AppendChild(div);
            fragment.AppendChild(after);

            div.OuterHtml = "<p>a</p><p>b</p>";

            Assert.AreEqual(4, fragment.ChildNodes.Length);
            Assert.AreSame(before, fragment.ChildNodes[0]);
            Assert.AreEqual("P", ((IElement)fragment.ChildNodes[1]).TagName);
            Assert.AreEqual("P", ((IElement)fragment.ChildNodes[2]).TagName);
            Assert.AreSame(after, fragment.ChildNodes[3]);
            Assert.IsNull(div.Parent);
        }

        [Test]
        public void OuterHtmlInsideShadowRoot()
        {
            var document = "<div id=host></div>".ToHtmlDocument();
            var shadow = document.GetElementById("host").AttachShadow();
            shadow.InnerHtml = "<span>x</span>";
            var span = (IElement)shadow.FirstChild;

            span.OuterHtml = "<b>y</b>";

            Assert.AreEqual(1, shadow.ChildNodes.Length);
            Assert.AreEqual("<b>y</b>", shadow.InnerHtml);
        }

        [Test]
        public void OuterHtmlInsideTemplateContent()
        {
            var document = "<template><span>x</span></template>".ToHtmlDocument();
            var template = document.QuerySelector<IHtmlTemplateElement>("template");
            var span = (IElement)template.Content.FirstChild;

            span.OuterHtml = "<b>y</b><i>z</i>";

            Assert.AreEqual(2, template.Content.ChildNodes.Length);
            Assert.AreEqual("<b>y</b><i>z</i>", template.InnerHtml);
        }

        [Test]
        public void OuterHtmlOfAnElementInAnElementReportsOneReplacement()
        {
            var document = "<div id=d><a></a><span></span><i></i></div>".ToHtmlDocument();
            var div = document.GetElementById("d");
            var records = new List<IMutationRecord>();
            var observer = new MutationObserver((mut, _) => records.AddRange(mut));
            observer.Connect(div, childList: true);

            div.Children[1].OuterHtml = "<b></b>";
            observer.Trigger();

            Assert.AreEqual("<a></a><b></b><i></i>", div.InnerHtml);
            Assert.AreEqual(1, records.Count);
            Assert.AreEqual(1, records[0].Added.Length);
            Assert.AreEqual(1, records[0].Removed.Length);
        }

        [Test]
        public void TemplateInnerHtmlReplacesTheContent()
        {
            var document = "<template><span>x</span></template>".ToHtmlDocument();
            var template = document.QuerySelector<IHtmlTemplateElement>("template");

            template.InnerHtml = "<b>1</b>";
            Assert.AreEqual(1, template.Content.ChildNodes.Length);
            Assert.AreEqual("<b>1</b>", template.InnerHtml);

            template.InnerHtml = "<i>2</i><u>3</u>";
            Assert.AreEqual(2, template.Content.ChildNodes.Length);
            Assert.AreEqual("<i>2</i><u>3</u>", template.InnerHtml);
            Assert.AreEqual(0, template.ChildNodes.Length);

            template.InnerHtml = "";
            Assert.AreEqual(0, template.Content.ChildNodes.Length);
            Assert.AreEqual("", template.InnerHtml);
        }

        [Test]
        public void TemplateInnerHtmlIsReportedOnTheContent()
        {
            var document = "<template><span>x</span></template>".ToHtmlDocument();
            var template = document.QuerySelector<IHtmlTemplateElement>("template");
            var records = new List<IMutationRecord>();
            var observer = new MutationObserver((mut, _) => records.AddRange(mut));
            observer.Connect(template.Content, childList: true);

            template.InnerHtml = "<b>1</b>";
            observer.Trigger();

            Assert.AreEqual(1, records.Count);
            Assert.AreSame(template.Content, records[0].Target);
            Assert.AreEqual(1, records[0].Added.Length);
            Assert.AreEqual(1, records[0].Removed.Length);
        }

        [Test]
        public void ReplacedAttributeCanBeSetOnAnotherElement()
        {
            var document = "<div id=a title=old></div><div id=b></div>".ToHtmlDocument();
            var a = document.GetElementById("a");
            var b = document.GetElementById("b");
            var replacement = document.CreateAttribute("title");
            replacement.Value = "new";

            var old = a.Attributes.SetNamedItem(replacement);

            Assert.IsNotNull(old);
            Assert.AreEqual("old", old.Value);
            Assert.DoesNotThrow(() => b.Attributes.SetNamedItem(old));
            Assert.AreEqual("old", b.GetAttribute("title"));
            Assert.AreEqual("new", a.GetAttribute("title"));
        }

        [Test]
        public void ChangingAReplacedAttributeIsNotReportedOnItsFormerElement()
        {
            var document = "<div id=a title=old></div>".ToHtmlDocument();
            var a = document.GetElementById("a");
            var replacement = document.CreateAttribute("title");
            replacement.Value = "new";
            var old = a.Attributes.SetNamedItemWithNamespaceUri(replacement);
            var records = new List<IMutationRecord>();
            var observer = new MutationObserver((mut, _) => records.AddRange(mut));
            observer.Connect(a, attributes: true);

            old.Value = "changed";
            observer.Trigger();

            Assert.AreEqual(0, records.Count);
            Assert.AreEqual("new", a.GetAttribute("title"));
        }
    }
}
