namespace AngleSharp.Core.Tests.Library;

using System;
using System.Collections.Generic;
using System.Linq;
using AngleSharp.Common;
using NUnit.Framework;

[TestFixture]
public class SegmentedListTests
{
    // Segments hold up to 512 items, so this goes from a single one to several and back
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void BehavesLikeAnOrdinaryList(Int32 seed)
    {
        var random = new Random(seed);
        var expected = new List<Int32>();
        var actual = new SegmentedList<Int32>();
        var next = 0;

        for (var round = 0; round < 12; round++)
        {
            var isGrowing = round % 2 == 0;

            for (var i = random.Next(500, 3000); i > 0; i--)
            {
                if (expected.Count == 0 || random.Next(10) < (isGrowing ? 8 : 2))
                {
                    expected.Add(next);
                    actual.Add(next);
                    next += random.Next(1, 4);
                }
                else
                {
                    var index = random.Next(2) == 0 ? expected.Count - 1 : random.Next(expected.Count);
                    expected.RemoveAt(index);
                    actual.RemoveAt(index);
                }
            }

            CollectionAssert.AreEqual(expected, Enumerable.Range(0, actual.Count).Select(i => actual[i]));

            for (var value = 0; value <= next; value += 7)
            {
                Assert.AreEqual(Math.Max(expected.BinarySearch(value), -1), actual.BinarySearch(value));
            }
        }
    }

    [Test]
    public void ReplacesItemsInEverySegment()
    {
        var list = new SegmentedList<Int32>();

        for (var i = 0; i < 2000; i++)
        {
            list.Add(i);
        }

        for (var i = 0; i < 2000; i++)
        {
            list[i] = -i;
        }

        Assert.IsTrue(Enumerable.Range(0, 2000).All(i => list[i] == -i));
        list.Clear();
        Assert.AreEqual(0, list.Count);
        list.Add(5);
        Assert.AreEqual(5, list[0]);
    }

    [TestCase(0, 0)]
    [TestCase(3, 3)]
    [TestCase(3, -1)]
    [TestCase(1500, 1500)]
    [TestCase(1500, -1)]
    public void ThrowsOutsideOfItsRange(Int32 count, Int32 index)
    {
        var list = new SegmentedList<Int32>();

        for (var i = 0; i < count; i++)
        {
            list.Add(i);
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => list.RemoveAt(index));
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = list[index]);
        Assert.Throws<ArgumentOutOfRangeException>(() => list[index] = 1);
    }
}
