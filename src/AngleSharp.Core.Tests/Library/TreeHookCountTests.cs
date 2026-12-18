namespace AngleSharp.Core.Tests.Library
{
    using AngleSharp.Dom;
    using AngleSharp.Html.Dom;
    using AngleSharp.Html.Parser;
    using NUnit.Framework;
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Reflection;

    /// <summary>
    /// Pins the per-subtree count of base, frame, object and embed elements that lets an insertion
    /// or removal skip walking a subtree holding none of them (#1431): after every kind of tree
    /// change, each node's count has to equal the real number in its subtree (capped at 255).
    /// </summary>
    [TestFixture]
    public class TreeHookCountTests
    {
        private static readonly FieldInfo CountField = typeof(Node).GetField("_treeHookCount", BindingFlags.NonPublic | BindingFlags.Instance);

        private static Int32 StoredCount(INode node) => (Byte)CountField.GetValue(node);

        private static Boolean IsHook(INode node) =>
            node is IHtmlBaseElement or HtmlFrameElementBase or IHtmlObjectElement or IHtmlEmbedElement;

        /// <summary>
        /// Checks every node of the tree under root against a fresh count, with an explicit stack
        /// so deep trees do not overflow. Shadow roots and template contents are trees of their
        /// own and are checked as roots of their own.
        /// </summary>
        private static void AssertCountsExact(INode root)
        {
            var order = new List<INode>();
            var pending = new Stack<INode>();
            pending.Push(root);

            while (pending.Count > 0)
            {
                var node = pending.Pop();
                order.Add(node);

                foreach (var child in node.ChildNodes)
                {
                    pending.Push(child);
                }

                if (node is IElement { ShadowRoot: { } shadow })
                {
                    AssertCountsExact(shadow);
                }

                if (node is IHtmlTemplateElement template)
                {
                    AssertCountsExact(template.Content);
                }
            }

            var counts = new Dictionary<INode, Int32>();

            for (var i = order.Count - 1; i >= 0; i--)
            {
                var node = order[i];
                var count = IsHook(node) ? 1 : 0;

                foreach (var child in node.ChildNodes)
                {
                    count += counts[child];
                }

                counts[node] = count;
                Assert.AreEqual(Math.Min(count, 255), StoredCount(node), $"Count of {node.NodeName}");
            }
        }

        [Test]
        public void ParsedDocumentCountsEveryHook()
        {
            var document = ("<base href='/a/'><div><p><iframe></iframe><object></object></p><embed></div>" +
                "<template><iframe></iframe></template>").ToHtmlDocument();
            AssertCountsExact(document);
            Assert.AreEqual(4, StoredCount(document));
            Assert.AreEqual(0, StoredCount(document.QuerySelector("template")));
        }

        [Test]
        public void FramesetDocumentCountsItsFrames()
        {
            var document = "<frameset><frame><frameset><frame></frameset></frameset>".ToHtmlDocument();
            AssertCountsExact(document);
            Assert.AreEqual(2, StoredCount(document));
        }

        [Test]
        public void RemovingAndInsertingAgainKeepsCountsExact()
        {
            var document = "<div id=a><section><p><iframe></iframe></p></section></div><div id=b></div>".ToHtmlDocument();
            var section = document.QuerySelector("section");

            section.Remove();
            AssertCountsExact(document);
            AssertCountsExact(section);
            Assert.AreEqual(0, StoredCount(document));
            Assert.AreEqual(1, StoredCount(section));

            document.GetElementById("b").AppendChild(section);
            AssertCountsExact(document);
            Assert.AreEqual(1, StoredCount(document.GetElementById("b")));
            Assert.AreEqual(0, StoredCount(document.GetElementById("a")));
        }

        [Test]
        public void InsertBeforeReplaceChildAndReplaceKeepCountsExact()
        {
            var document = "<div><span>x</span><embed></div>".ToHtmlDocument();
            var div = document.QuerySelector("div");
            var frame = document.CreateElement("iframe");

            div.InsertBefore(frame, div.FirstChild);
            AssertCountsExact(document);
            Assert.AreEqual(2, StoredCount(div));

            div.ReplaceChild(document.CreateElement("p"), frame);
            AssertCountsExact(document);
            Assert.AreEqual(1, StoredCount(div));

            div.QuerySelector("embed").Replace(document.CreateElement("object"), document.CreateElement("base"));
            AssertCountsExact(document);
            Assert.AreEqual(2, StoredCount(div));
        }

        [Test]
        public void InnerHtmlAndTextContentReplaceTheCount()
        {
            var document = "<div><iframe></iframe><embed></div>".ToHtmlDocument();
            var div = document.QuerySelector("div");

            div.InnerHtml = "<p>no hooks</p>";
            AssertCountsExact(document);
            Assert.AreEqual(0, StoredCount(document));

            div.InnerHtml = "<p><object></object></p>";
            AssertCountsExact(document);
            Assert.AreEqual(1, StoredCount(document));

            div.TextContent = "gone";
            AssertCountsExact(document);
            Assert.AreEqual(0, StoredCount(document));
        }

        [Test]
        public void ScriptBuiltSubtreeCountsBeforeAndAfterInsertion()
        {
            var document = "<body></body>".ToHtmlDocument();
            var outer = document.CreateElement("div");
            var inner = document.CreateElement("p");
            inner.AppendChild(document.CreateElement("iframe"));
            outer.AppendChild(inner);
            inner.AppendChild(document.CreateElement("embed"));
            AssertCountsExact(outer);
            Assert.AreEqual(2, StoredCount(outer));

            document.Body.AppendChild(outer);
            AssertCountsExact(document);
            Assert.AreEqual(2, StoredCount(document));
        }

        [Test]
        public void AdoptedImportedAndClonedSubtreesKeepCountsExact()
        {
            var source = "<div><p><iframe></iframe><base href='/x/'></p></div>".ToHtmlDocument();
            var target = "<body></body>".ToHtmlDocument();
            var div = source.QuerySelector("div");

            var clone = div.Clone(true);
            AssertCountsExact(clone);
            Assert.AreEqual(2, StoredCount(clone));

            var imported = target.Import(div, true);
            AssertCountsExact(imported);
            target.Body.AppendChild(imported);
            AssertCountsExact(target);

            target.Body.AppendChild(div);
            AssertCountsExact(source);
            AssertCountsExact(target);
            Assert.AreEqual(0, StoredCount(source));
            Assert.AreEqual(4, StoredCount(target));
        }

        [Test]
        public void FragmentsAndTemplateContentsKeepCountsExact()
        {
            var document = "<body></body>".ToHtmlDocument();
            var fragment = document.CreateDocumentFragment();
            fragment.AppendChild(document.CreateElement("iframe"));
            fragment.AppendChild(document.CreateElement("p"));
            Assert.AreEqual(1, StoredCount(fragment));

            document.Body.AppendChild(fragment);
            AssertCountsExact(document);
            Assert.AreEqual(0, StoredCount(fragment));
            Assert.AreEqual(1, StoredCount(document));

            var template = (IHtmlTemplateElement)document.CreateElement("template");
            template.InnerHtml = "<div><embed><object></object></div>";
            document.Body.AppendChild(template);
            AssertCountsExact(document);
            Assert.AreEqual(0, StoredCount(template));
            Assert.AreEqual(2, StoredCount(template.Content));

            document.Body.AppendChild(template.Content);
            AssertCountsExact(document);
            Assert.AreEqual(0, StoredCount(template.Content));
            Assert.AreEqual(3, StoredCount(document));
        }

        [Test]
        public void ShadowTreesAreCountedOnTheirOwn()
        {
            var document = "<div></div>".ToHtmlDocument();
            var host = document.QuerySelector("div");
            var shadow = host.AttachShadow();
            shadow.AppendChild(document.CreateElement("iframe"));
            AssertCountsExact(document);
            Assert.AreEqual(1, StoredCount(shadow));
            Assert.AreEqual(0, StoredCount(host));
        }

        [Test]
        public void CountsPastTheCapStayExactWhileRemoving()
        {
            // 300 hooks put the div and its ancestors past the byte's cap; every removal after
            // that has to recount them rather than subtract from a value that is not exact.
            var document = ("<div><section>" + String.Concat(Enumerable.Repeat("<embed>", 150)) + "</section>" +
                String.Concat(Enumerable.Repeat("<p><iframe></iframe></p>", 150)) + "</div>").ToHtmlDocument();
            var div = document.QuerySelector("div");
            Assert.AreEqual(255, StoredCount(div));
            AssertCountsExact(document);

            var paragraphs = div.QuerySelectorAll("p").ToArray();

            for (var i = 0; i < paragraphs.Length; i++)
            {
                paragraphs[i].Remove();

                if (i % 25 == 0)
                {
                    AssertCountsExact(document);
                }
            }

            AssertCountsExact(document);
            Assert.AreEqual(150, StoredCount(div));

            var section = document.QuerySelector("section");
            div.AppendChild(section.Clone(true));
            AssertCountsExact(document);
            Assert.AreEqual(255, StoredCount(div));

            section.Remove();
            AssertCountsExact(document);
            Assert.AreEqual(150, StoredCount(div));

            div.Remove();
            AssertCountsExact(document);
            Assert.AreEqual(0, StoredCount(document));
        }

        [Test]
        public void CappedSubtreeMovedOutLeavesItsOldAncestorsExact()
        {
            var document = ("<div id=a><span><section>" + String.Concat(Enumerable.Repeat("<embed>", 300)) +
                "</section></span><iframe></iframe></div><div id=b></div>").ToHtmlDocument();
            var section = document.QuerySelector("section");
            Assert.AreEqual(255, StoredCount(section));

            document.GetElementById("b").AppendChild(section);
            AssertCountsExact(document);
            Assert.AreEqual(1, StoredCount(document.GetElementById("a")));
            Assert.AreEqual(0, StoredCount(document.QuerySelector("span")));
            Assert.AreEqual(255, StoredCount(document.GetElementById("b")));
        }

        [TimeBound]
        [Test]
        public void UnwrappingIsLinearInADocumentThatHasHooksElsewhere()
        {
            // The subtrees moved by the unwrapping hold no hook, so they are skipped even though
            // the document has a base and an iframe of its own.
            const Int32 depth = 40_000;
            var parser = new HtmlParser(new HtmlParserOptions { MaximumDepth = Int32.MaxValue });
            var html = "<head><base href='/a/'></head><body><iframe></iframe><div>" +
                String.Concat(Enumerable.Repeat("<span>", depth)) + "x" + String.Concat(Enumerable.Repeat("</span>", depth)) + "</div>";
            var document = parser.ParseDocument(html);
            var spans = new List<IElement>(depth);

            for (var element = document.QuerySelector("div").FirstElementChild; element is not null; element = element.FirstElementChild)
            {
                spans.Add(element);
            }

            var stopwatch = Stopwatch.StartNew();

            foreach (var span in spans)
            {
                span.Replace(span.ChildNodes.ToArray());
            }

            stopwatch.Stop();
            Assert.AreEqual(depth, spans.Count);
            Assert.AreEqual("x", document.QuerySelector("div").TextContent);
            Assert.AreEqual(2, StoredCount(document));
            Assert.That(stopwatch.Elapsed, Is.LessThan(TimeSpan.FromSeconds(5)),
                $"Unwrapping {depth} nested elements took {stopwatch.Elapsed.TotalSeconds:F1}s.");
        }
    }
}
