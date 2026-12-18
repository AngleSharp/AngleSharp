namespace AngleSharp.Core.Tests.Library
{
    using AngleSharp.Dom;
    using AngleSharp.Html.Parser;
    using NUnit.Framework;
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;

    /// <summary>
    /// The child list keeps a free region at its front as well as at its end, so these drive
    /// insertions and removals at every position against a plain list as the reference.
    /// </summary>
    [TestFixture]
    public class ChildListTests
    {
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void RandomInsertsAndRemovalsMatchAPlainList(Int32 seed)
        {
            var document = "<body>".ToHtmlDocument();
            var parent = document.CreateElement("div");
            var expected = new List<INode>();
            var random = new Random(seed);

            for (var step = 0; step < 5000; step++)
            {
                var operation = random.Next(10);

                if (operation < 6 || expected.Count == 0)
                {
                    var node = document.CreateTextNode(step.ToString());
                    var index = PickPosition(random, expected.Count + 1);

                    if (index == expected.Count)
                    {
                        parent.AppendChild(node);
                    }
                    else
                    {
                        parent.InsertBefore(node, expected[index]);
                    }

                    expected.Insert(index, node);
                }
                else
                {
                    var index = PickPosition(random, expected.Count);
                    parent.RemoveChild(expected[index]);
                    expected.RemoveAt(index);
                }

                AssertSame(expected, parent);
            }

            while (expected.Count > 0)
            {
                parent.RemoveChild(parent.FirstChild);
                expected.RemoveAt(0);
                AssertSame(expected, parent);
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void RandomChangesOfManyChildrenMatchAPlainList(Int32 seed)
        {
            // Enough changes in the middle of enough children for them to be put into segments,
            // and back into an array once only a few of them are left
            var document = "<body>".ToHtmlDocument();
            var parent = document.CreateElement("div");
            var expected = new List<INode>();
            var random = new Random(seed);

            for (var i = 0; i < 4000; i++)
            {
                expected.Add(parent.AppendChild(document.CreateTextNode(i.ToString())));
            }

            for (var step = 0; step < 12000; step++)
            {
                // First about as many come as go, later on they only go
                if (random.Next(2) == 0 && step < 6000)
                {
                    var node = document.CreateTextNode("new" + step);
                    // Often next to the last one, so a segment gets full
                    var index = step % 3000 < 1500 ? expected.Count / 3 : random.Next(expected.Count + 1);
                    parent.InsertBefore(node, index < expected.Count ? expected[index] : null);
                    expected.Insert(index, node);
                }
                else if (expected.Count > 0)
                {
                    var index = random.Next(expected.Count);
                    parent.RemoveChild(expected[index]);
                    expected.RemoveAt(index);
                }

                if (expected.Count > 1)
                {
                    var index = random.Next(expected.Count - 1);
                    Assert.AreSame(expected[index], parent.ChildNodes[index]);
                    Assert.AreSame(expected[index + 1], expected[index].NextSibling);
                }

                if (step % 500 == 0)
                {
                    AssertSame(expected, parent);
                }
            }

            AssertSame(expected, parent);
        }

        [Test]
        public void ManyChildrenAreFoundAfterBeingPutIntoAnotherList()
        {
            var document = "<body>".ToHtmlDocument();
            var parent = document.CreateElement("div");

            for (var i = 0; i < 5000; i++)
            {
                parent.AppendChild(document.CreateElement("p"));
            }

            for (var i = 0; i < 200; i++)
            {
                parent.RemoveChild(parent.ChildNodes[2500]);
            }

            var expected = parent.ChildNodes.ToArray();
            // As the records of a mutation observer do, which is where the hints then are from
            var other = new NodeList();

            // Not expected.Reverse(), which is the in-place (void) span extension on .NET Framework
            foreach (var node in Enumerable.Reverse(expected))
            {
                other.Add((Node)node);
            }

            var index = 0;

            for (var child = parent.FirstChild; child is not null; child = child.NextSibling)
            {
                Assert.AreSame(expected[index++], child);
            }

            Assert.AreEqual(4800, index);
        }

        [TimeBound]
        [Test]
        public void ChangesInTheMiddleOfManyChildrenAreFast()
        {
            const Int32 count = 300_000;
            const Int32 changes = 60_000;
            var document = "<body>".ToHtmlDocument();
            var parent = document.CreateElement("div");
            var random = new Random(1);

            for (var i = 0; i < count; i++)
            {
                parent.AppendChild(document.CreateTextNode("x"));
            }

            var stopwatch = Stopwatch.StartNew();

            for (var i = 0; i < changes; i++)
            {
                parent.InsertBefore(document.CreateTextNode("y"), parent.ChildNodes[random.Next(count)]);
                parent.RemoveChild(parent.ChildNodes[random.Next(count)]);
            }

            stopwatch.Stop();
            Assert.AreEqual(count, parent.ChildNodes.Length);
            Assert.That(stopwatch.Elapsed, Is.LessThan(TimeSpan.FromSeconds(5)),
                $"{changes} changes of {count} children took {stopwatch.Elapsed.TotalSeconds:F1}s.");
        }

        [Test]
        public void MovingAllChildrenOffTheFrontKeepsTheirOrder()
        {
            var document = ("<body>" + String.Concat(Repeat("<p></p>x", 3000))).ToHtmlDocument();
            var expected = new List<INode>(document.Body.ChildNodes);
            var target = document.CreateElement("div");

            while (document.Body.FirstChild is INode child)
            {
                target.AppendChild(child);
            }

            Assert.AreEqual(0, document.Body.ChildNodes.Length);
            AssertSame(expected, target);
        }

        [Test]
        public void PrependingManyChildrenKeepsTheirOrder()
        {
            var document = "<body>".ToHtmlDocument();
            var parent = document.CreateElement("div");
            var expected = new List<INode>();

            for (var i = 0; i < 3000; i++)
            {
                var node = document.CreateElement("span");
                parent.InsertBefore(node, parent.FirstChild);
                expected.Insert(0, node);
            }

            AssertSame(expected, parent);
        }

        [Test]
        public void InsertBeforeMovesLiveRangeBoundariesAfterTheReference()
        {
            var document = "<body><div><a></a><b></b><i></i><u></u></div>".ToHtmlDocument();
            var parent = document.QuerySelector("div");
            var range = document.CreateRange();
            range.StartWith(parent, 1);
            range.EndWith(parent, 3);

            parent.InsertBefore(document.CreateComment("x"), parent.ChildNodes[1]);

            Assert.AreEqual(1, range.Start);
            Assert.AreEqual(4, range.End);

            var fragment = document.CreateDocumentFragment();
            fragment.AppendChild(document.CreateTextNode("y"));
            fragment.AppendChild(document.CreateTextNode("z"));
            parent.InsertBefore(fragment, parent.ChildNodes[0]);

            Assert.AreEqual(3, range.Start);
            Assert.AreEqual(6, range.End);

            parent.AppendChild(document.CreateComment("end"));

            Assert.AreEqual(3, range.Start);
            Assert.AreEqual(6, range.End);
        }

        [Test]
        public void InsertBeforeAndReplaceChildQueueRecordsWithTheirSiblings()
        {
            var document = "<body><div><a></a><b></b><i></i></div>".ToHtmlDocument();
            var parent = document.QuerySelector("div");
            var a = parent.ChildNodes[0];
            var b = parent.ChildNodes[1];
            var i = parent.ChildNodes[2];
            var records = new List<IMutationRecord>();
            var observer = new MutationObserver((mutations, _) => records.AddRange(mutations));
            observer.Connect(parent, childList: true);

            var comment = document.CreateComment("x");
            parent.InsertBefore(comment, b);
            var span = document.CreateElement("span");
            parent.ReplaceChild(span, i);

            Assert.AreEqual(2, records.Count);
            Assert.AreSame(comment, records[0].Added[0]);
            Assert.AreSame(a, records[0].PreviousSibling);
            Assert.AreSame(b, records[0].NextSibling);
            Assert.AreSame(span, records[1].Added[0]);
            Assert.AreSame(i, records[1].Removed[0]);
            Assert.IsNull(records[1].NextSibling);
            AssertSame(new List<INode> { a, comment, b, span }, parent);
        }

        [Test]
        public void InsertingBeforeEveryChildKeepsOrderAndLiveCollections()
        {
            var document = ("<body>" + String.Concat(Repeat("<br>", 2000))).ToHtmlDocument();
            var body = document.Body;
            var children = body.Children;
            var expected = new List<INode>();

            foreach (var child in new List<INode>(body.ChildNodes))
            {
                var comment = document.CreateComment("");
                body.InsertBefore(comment, child);
                expected.Add(comment);
                expected.Add(child);
                Assert.AreEqual(expected.Count - 1, child.Index());
            }

            AssertSame(expected, body);
            Assert.AreEqual(2000, children.Length);
        }

        [Test]
        public void UnwrappingEveryElementKeepsTheChildrenInOrder()
        {
            var document = ("<body>" + String.Concat(Repeat("<span>x</span><!---->", 2000))).ToHtmlDocument();
            var body = document.Body;
            var spans = new List<IElement>(body.Children);
            var expected = new List<INode>();

            foreach (var node in body.ChildNodes)
            {
                expected.Add(node is IElement element ? element.FirstChild : node);
            }

            foreach (var span in spans)
            {
                span.Replace(span.ChildNodes.ToArray());
            }

            AssertSame(expected, body);
            Assert.AreEqual(0, body.Children.Length);
        }

        [TimeBound]
        [Test]
        public void UnwrappingDeeplyNestedElementsIsLinear()
        {
            // Each insert and removal used to walk the whole moved subtree looking for a <base>
            // and for frames, objects and embeds, so unwrapping the outermost of n nested
            // elements first cost a walk over all the levels below it: 40,000 levels took
            // about a minute before and take milliseconds now. The bound is deliberately
            // generous to stay clear of a slow machine.
            const Int32 depth = 40_000;
            var parser = new HtmlParser(new HtmlParserOptions { MaximumDepth = Int32.MaxValue });
            var html = "<body>" + String.Concat(Repeat("<span>", depth)) + "x" + String.Concat(Repeat("</span>", depth));
            var document = parser.ParseDocument(html);
            var spans = new List<IElement>(depth);

            for (var element = document.Body.FirstElementChild; element is not null; element = element.FirstElementChild)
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
            Assert.AreEqual(1, document.Body.ChildNodes.Length);
            Assert.AreEqual("x", document.Body.TextContent);
            Assert.That(stopwatch.Elapsed, Is.LessThan(TimeSpan.FromSeconds(5)),
                $"Unwrapping {depth} nested elements took {stopwatch.Elapsed.TotalSeconds:F1}s.");
        }

        [Test]
        public void ChangingChildrenWhileEnumeratingThrows()
        {
            var document = "<body><p></p><p></p>".ToHtmlDocument();

            Assert.Throws<InvalidOperationException>(() =>
            {
                foreach (var child in document.Body.ChildNodes)
                {
                    document.Body.RemoveChild(child);
                }
            });
        }

        [Test]
        public void IndexOutsideTheChildrenThrows()
        {
            var document = "<body><p></p>".ToHtmlDocument();
            var children = document.Body.ChildNodes;

            Assert.Throws<ArgumentOutOfRangeException>(() => _ = children[1]);
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = children[-1]);
        }

        private static Int32 PickPosition(Random random, Int32 count)
        {
            // Biased towards both ends, which is where the free regions are used up and reclaimed.
            switch (random.Next(4))
            {
                case 0:
                    return 0;
                case 1:
                    return count - 1;
                default:
                    return random.Next(count);
            }
        }

        private static IEnumerable<String> Repeat(String value, Int32 count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return value;
            }
        }

        private static void AssertSame(List<INode> expected, INode parent)
        {
            var children = parent.ChildNodes;
            Assert.AreEqual(expected.Count, children.Length);

            var i = 0;

            foreach (var child in children)
            {
                Assert.AreSame(expected[i], child);
                Assert.AreSame(expected[i], children[i]);
                Assert.AreSame(parent, child.Parent);
                i++;
            }

            if (expected.Count > 0)
            {
                Assert.AreSame(expected[0], parent.FirstChild);
                Assert.AreSame(expected[expected.Count - 1], parent.LastChild);
                Assert.IsNull(parent.FirstChild.PreviousSibling);
                Assert.IsNull(parent.LastChild.NextSibling);
            }
        }
    }
}
