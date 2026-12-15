namespace AngleSharp.Core.Tests.Library;

using System;
using System.Text;
using Common;
using NUnit.Framework;

public class ArrayPoolBufferTests
{
    [Test]
    public void CanAppendString()
    {
        using var b = new ArrayPoolBuffer(128);
        b.Append("Hello World!".AsSpan());
        Assert.AreEqual("Hello World!", b.GetDataAndClear().ToString());
    }

    [Test]
    public void CanAppendMultipleTimesAndProduceStrings()
    {
        var b = new ArrayPoolBuffer(128);
        b.Append("Hello World!".AsSpan());
        b.Append('!');
        Assert.AreEqual("Hello World!!", b.GetDataAndClear().ToString());
    }

    [Test]
    public void CanProduceMultipleStrings()
    {
        var b = new ArrayPoolBuffer(1024);

        for (int i = 0; i < 5; i++)
        {
            b.Append('<');
            b.Append('s');
            b.Append('c');
            b.Append('r');
            b.Append('i');
            b.Append('p');
            b.Append('t');
            b.Append('>');
            Assert.AreEqual(b.GetDataAndClear().ToString(), "<script>");

            b.Append('<');
            b.Append('!');
            b.Append('-');
            b.Append('-');
            b.Append('.');
            b.Append('.');
            b.Append('.');
            Assert.AreEqual(b.GetDataAndClear().ToString(), "<!--...");

            b.Append('s');
            b.Append('c');
            b.Append('r');
            b.Append('i');
            b.Append('p');
            b.Append('t');
            b.Insert(0, '<');
            b.Insert(1, '/');
            b.Append('>');
            Assert.AreEqual("</script>", b.GetDataAndClear().ToString());

            b.Append('b');
            b.Append('o');
            b.Append('d');
            b.Append('y');
            b.Insert(0, '<');
            b.Insert(1, '/');
            b.Append('>');
            Assert.AreEqual("</body>", b.GetDataAndClear().ToString());

            b.Append('n');
            b.Append('o');
            b.Append('f');
            b.Append('r');
            b.Append('a');
            b.Append('m');
            b.Append('e');
            b.Append('s');
            Assert.AreEqual(b.GetDataAndClear().ToString(), "noframes");

            b.Append('h');
            b.Append('t');
            b.Append('m');
            b.Append('l');
            Assert.AreEqual(b.GetDataAndClear().ToString(), "html");
        }
    }


    [Test]
    public void CanAppendMultipleTimesWhileDiscarding()
    {
        var b = new ArrayPoolBuffer(16);
        for (int i = 0; i < 1024; i++)
        {
            b.Append('<');
            b.Append('s');
            b.Append('c');
            b.Append('r');
            b.Append('i');
            b.Append('p');
            b.Append('t');
            b.Append('>');
            Assert.True(b.HasText("<script>".AsSpan()));
            b.Discard();

            b.Append('<');
            b.Append('!');
            b.Append('-');
            b.Append('-');
            b.Append('.');
            b.Append('.');
            b.Append('.');
            Assert.True(b.HasText("<!--...".AsSpan()));
            b.Discard();

            b.Append('s');
            b.Append('c');
            b.Append('r');
            b.Append('i');
            b.Append('p');
            b.Append('t');
            b.Insert(0, '<');
            b.Insert(1, '/');
            b.Append('>');
            Assert.True(b.HasText("</script>".AsSpan()));
            b.Discard();

            b.Append('b');
            b.Append('o');
            b.Append('d');
            b.Append('y');
            b.Insert(0, '<');
            b.Insert(1, '/');
            b.Append('>');
            Assert.True(b.HasText("</body>".AsSpan()));
            b.Discard();

            b.Append('n');
            b.Append('o');
            b.Append('f');
            b.Append('r');
            b.Append('a');
            b.Append('m');
            b.Append('e');
            b.Append('s');
            Assert.True(b.HasText("noframes".AsSpan()));
            b.Discard();

            b.Append('h');
            b.Append('t');
            b.Append('m');
            b.Append('l');
            Assert.True(b.HasText("html".AsSpan()));
            b.Discard();
        }        
    }

    [Test]
    public void ShouldNotCrashForCertainInput_Issue1174()
    {
        var content = Convert.FromBase64String("PHNjcmlwdD58PCEtLTxzY3JpcHQ+AAAAAAAAAAAAAA==");
        var html = Encoding.UTF8.GetString(content);
        var parser = new AngleSharp.Html.Parser.HtmlParser();
        parser.ParseDocument(html.ToCharArray(), 0);
    }

    [Test]
    public void RemoveAtEndNearCapacityDoesNotThrow()
    {
        using var b = new ArrayPoolBuffer(16);
        var cap = b.Capacity;
        b.Append(new String('a', cap).AsSpan());

        b.Remove(cap - 8, 8);

        Assert.AreEqual(cap - 8, b.Length);
        var first = b.GetDataAndClear();
        Assert.AreEqual(new String('a', cap - 8), first.ToString());

        // Non-zero _start: fill remaining capacity to the very end and remove from the end
        b.Append("12345678".AsSpan());
        b.Remove(2, 6);

        Assert.AreEqual(2, b.Length);
        Assert.AreEqual("12", b.GetDataAndClear().ToString());
        Assert.AreEqual(new String('a', cap - 8), first.ToString());
    }

    [Test]
    public void RemoveFromMiddlePreservesTailWhenTailLongerThanRemoved()
    {
        using var b = new ArrayPoolBuffer(32);
        b.Append("abcdefghij".AsSpan());

        b.Remove(2, 2);

        Assert.AreEqual(8, b.Length);
        Assert.AreEqual("abefghij", b.GetDataAndClear().ToString());
    }

    [Test]
    public void RemoveFromMiddlePreservesTailWhenTailShorterThanRemoved()
    {
        using var b = new ArrayPoolBuffer(16);
        var cap = b.Capacity;
        b.Append((new String('a', cap - 2) + "XY").AsSpan());

        b.Remove(cap - 8, 6);

        Assert.AreEqual(cap - 6, b.Length);
        Assert.AreEqual(new String('a', cap - 8) + "XY", b.GetDataAndClear().ToString());
    }

    [Test]
    public void RemoveFromStartPreservesRemainingAndCommittedPrefix()
    {
        using var b = new ArrayPoolBuffer(32);
        b.Append("prefix".AsSpan());
        var prefix = b.GetDataAndClear();

        b.Append("0123456789".AsSpan());
        b.Remove(0, 3);

        Assert.AreEqual(7, b.Length);
        Assert.AreEqual("3456789", b.GetDataAndClear().ToString());
        Assert.AreEqual("prefix", prefix.ToString());
    }

    [Test]
    public void RemoveAllAndRemoveZero()
    {
        using var b = new ArrayPoolBuffer(16);
        b.Append("hello".AsSpan());

        b.Remove(2, 0);
        b.Remove(5, 0);
        Assert.AreEqual(5, b.Length);

        b.Remove(0, 5);
        Assert.AreEqual(0, b.Length);
        Assert.AreEqual(String.Empty, b.GetDataAndClear().ToString());

        b.Remove(0, 0);
        Assert.AreEqual(0, b.Length);
    }

    [Test]
    public void RemoveThrowsForOutOfRangeArguments()
    {
        using var b = new ArrayPoolBuffer(16);
        b.Append("abcd".AsSpan());

        Assert.Throws<ArgumentOutOfRangeException>(() => b.Remove(-1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => b.Remove(5, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => b.Remove(0, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => b.Remove(0, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => b.Remove(3, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => b.Remove(1, Int32.MaxValue));
    }

    [Test]
    public void ParseFragmentInScriptContextAroundBufferBucketBoundariesDoesNotThrow()
    {
        var parser = new AngleSharp.Html.Parser.HtmlParser();
        var doc = parser.ParseDocument(String.Empty);
        var script = doc.CreateElement("script");

        // Escaped script end tag (ScriptState.EscapedNameEndTag) around 16/1024/2048/4096 bucket boundaries
        for (var n = 1000; n <= 1025; n++)
        {
            var source = "<!--" + new String('a', n) + "</script>";
            var nodes = parser.ParseFragment(source, script);
            Assert.AreEqual(1, nodes.Length);
            Assert.AreEqual(source, nodes[0].TextContent);
        }

        foreach (var n in new[] { 0, 2, 2029, 4077 })
        {
            var source = "<!--" + new String('a', n) + "</script>";
            var nodes = parser.ParseFragment(source, script);
            Assert.AreEqual(1, nodes.Length);
            Assert.AreEqual(source, nodes[0].TextContent);
        }
    }
}