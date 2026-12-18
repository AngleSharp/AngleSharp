namespace AngleSharp.Core.Tests.Library
{
    using AngleSharp.Dom;
    using NUnit.Framework;
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Text;

    /// <summary>
    /// The attribute list keeps a free region at its front, so these drive sets and removals at
    /// every position against a plain list as the reference.
    /// </summary>
    [TestFixture]
    public class AttributeListTests
    {
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void RandomSetsAndRemovalsMatchAPlainList(Int32 seed)
        {
            var document = "<body>".ToHtmlDocument();
            var element = document.CreateElement("div");
            var expected = new List<KeyValuePair<String, String>>();
            var random = new Random(seed);

            for (var step = 0; step < 3000; step++)
            {
                var operation = random.Next(10);

                if (operation < 6 || expected.Count == 0)
                {
                    // A name may come round again, which changes the value in place.
                    var name = "a" + random.Next(60);
                    var value = step.ToString();
                    var index = expected.FindIndex(entry => entry.Key == name);

                    if (index == -1)
                    {
                        expected.Add(new KeyValuePair<String, String>(name, value));
                    }
                    else
                    {
                        expected[index] = new KeyValuePair<String, String>(name, value);
                    }

                    element.SetAttribute(name, value);
                }
                else
                {
                    var index = PickPosition(random, expected.Count);
                    Assert.IsTrue(element.RemoveAttribute(expected[index].Key));
                    expected.RemoveAt(index);
                }

                AssertSame(expected, element);
            }
        }

        [Test]
        public void RemovingAttributesInOrderKeepsTheRestInOrder()
        {
            var element = CreateElementWithAttributes(100);
            var names = element.Attributes.Select(attr => attr.Name).ToList();

            while (names.Count > 0)
            {
                Assert.IsTrue(element.RemoveAttribute(names[0]));
                names.RemoveAt(0);
                Assert.AreEqual(names, element.Attributes.Select(attr => attr.Name).ToList());
            }

            element.SetAttribute("b", "1");
            Assert.AreEqual("b", element.Attributes[0].Name);
            Assert.AreEqual("1", element.GetAttribute("b"));
        }

        [Test]
        public void RemovingMoreAttributesFromTheFrontThanTheFrontRegionCountsKeepsTheRestInOrder()
        {
            // The front region is counted in a UInt16; past it the rest moves back to the front.
            const Int32 Total = UInt16.MaxValue + 1000;
            const Int32 Removed = UInt16.MaxValue + 500;
            var element = CreateElementWithAttributes(Total);
            var names = element.Attributes.Select(attr => attr.Name).ToList();

            for (var i = 0; i < Removed; i++)
            {
                Assert.IsTrue(element.RemoveAttribute(names[i]));
            }

            var rest = names.Skip(Removed).ToList();
            Assert.AreEqual(rest, element.Attributes.Select(attr => attr.Name).ToList());

            foreach (var name in rest)
            {
                Assert.AreSame(element.Attributes[name], element.Attributes.GetNamedItem(name));
            }

            element.SetAttribute("b", "1");
            Assert.AreEqual(rest.Count + 1, element.Attributes.Length);
            Assert.AreEqual("b", element.Attributes[rest.Count].Name);
        }

        [Test]
        public void RemovingAttributesInReverseKeepsTheRestInOrder()
        {
            var element = CreateElementWithAttributes(100);
            var names = element.Attributes.Select(attr => attr.Name).ToList();

            while (names.Count > 0)
            {
                Assert.IsTrue(element.RemoveAttribute(names[names.Count - 1]));
                names.RemoveAt(names.Count - 1);
                Assert.AreEqual(names, element.Attributes.Select(attr => attr.Name).ToList());
            }
        }

        [Test]
        public void RemovingAnAttributeUpdatesTheLiveMapAndDetachesIt()
        {
            var element = CreateElementWithAttributes(20);
            var attributes = element.Attributes;
            var first = attributes[0];
            var second = attributes[1];

            element.RemoveAttribute(first.Name);

            Assert.AreEqual(19, attributes.Length);
            Assert.AreSame(second, attributes[0]);
            Assert.IsNull(attributes[first.Name]);
            Assert.IsNull(first.OwnerElement);
            Assert.IsFalse(element.HasAttribute(first.Name));

            // The attribute can go onto another element once it is detached.
            var other = element.Owner.CreateElement("span");
            other.Attributes.SetNamedItem(first);
            Assert.AreSame(other, first.OwnerElement);
        }

        [Test]
        public void RemovingAttributesQueuesARecordForEach()
        {
            var element = CreateElementWithAttributes(30);
            var names = element.Attributes.Select(attr => attr.Name).ToList();
            var records = new List<IMutationRecord>();
            var observer = new MutationObserver((mutations, _) => records.AddRange(mutations));
            observer.Connect(element, attributes: true, attributeOldValue: true);

            foreach (var name in names)
            {
                element.RemoveAttribute(name);
            }

            Assert.AreEqual(names, records.Select(record => record.AttributeName).ToList());
            Assert.IsTrue(records.All(record => record.PreviousValue == "1"));
            Assert.AreEqual(0, element.Attributes.Length);
        }

        [TimeBound]
        [Test]
        public void RemovingManyAttributesOneAtATimeIsLinear()
        {
            // Each removal used to shift every attribute after it, and to scan from the front
            // with the default equality comparer to find it: removing 160,000 attributes in
            // order or in reverse took seconds before and takes milliseconds now. The bound is
            // deliberately generous to stay clear of a slow machine.
            const Int32 count = 160_000;
            var inOrder = CreateElementWithAttributes(count);
            var inReverse = CreateElementWithAttributes(count);
            var forward = inOrder.Attributes.Select(attr => attr.Name).ToArray();
            var backward = inReverse.Attributes.Select(attr => attr.Name).Reverse().ToArray();
            var stopwatch = Stopwatch.StartNew();

            foreach (var name in forward)
            {
                inOrder.RemoveAttribute(name);
            }

            foreach (var name in backward)
            {
                inReverse.RemoveAttribute(name);
            }

            stopwatch.Stop();
            Assert.AreEqual(0, inOrder.Attributes.Length);
            Assert.AreEqual(0, inReverse.Attributes.Length);
            Assert.That(stopwatch.Elapsed, Is.LessThan(TimeSpan.FromSeconds(5)),
                $"Removing {count} attributes in order and in reverse took {stopwatch.Elapsed.TotalSeconds:F1}s.");
        }

        private static IElement CreateElementWithAttributes(Int32 count)
        {
            var html = new StringBuilder("<body><div");

            for (var i = 0; i < count; i++)
            {
                html.Append(" a").Append(i).Append("=\"1\"");
            }

            html.Append("></div>");
            return html.ToString().ToHtmlDocument().Body.FirstElementChild;
        }

        private static Int32 PickPosition(Random random, Int32 count)
        {
            // Biased towards both ends, which is where the front region is used up and reclaimed.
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

        private static void AssertSame(List<KeyValuePair<String, String>> expected, IElement element)
        {
            var attributes = element.Attributes;
            Assert.AreEqual(expected.Count, attributes.Length);

            var i = 0;

            foreach (var attr in attributes)
            {
                Assert.AreEqual(expected[i].Key, attr.Name);
                Assert.AreEqual(expected[i].Value, attr.Value);
                Assert.AreSame(attr, attributes[i]);
                Assert.AreSame(attr, attributes[attr.Name]);
                Assert.AreSame(element, attr.OwnerElement);
                i++;
            }

            Assert.IsNull(attributes[expected.Count]);
        }
    }
}
