namespace AngleSharp.Core.Tests.Vulnerabilities;

using System;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using AngleSharp.Css.Dom;
using AngleSharp.Css.Parser;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using NUnit.Framework;

/// <summary>
/// Selector functions such as :is() or :not() take selectors as arguments, so a selector can nest
/// them without bound. Parsing and matching both recurse once per level, and a few thousand
/// levels overflowed the stack, which cannot be caught: one hostile selector or style sheet ended
/// the process. A selector nesting deeper than the limit is now invalid like any other, so
/// QuerySelector throws the usual SyntaxError and a style sheet drops the rule. Each test runs on
/// a thread with a small, fixed stack, so the depths below overflowed on every platform.
/// </summary>
public class SelectorNestingTests
{
    // Several times past where any of these overflowed on the stack below, in any JIT tier
    private const Int32 Depth = 10000;
    private const Int32 StackSize = 256 * 1024;
    private const Int32 Limit = CssSelectorConstructor.MaxNestingDepth;

    [TestCase(":is(")]
    [TestCase(":where(")]
    [TestCase(":matches(")]
    [TestCase(":not(")]
    [TestCase(":has(")]
    [TestCase(":nth-child(n of ")]
    [TestCase(":nth-last-child(n of ")]
    [TestCase(":host-context(")]
    public void DeeplyNestedFunctionIsInvalid(String function)
    {
        AssertSyntaxError(Nest(function, Depth));
    }

    [Test]
    public void DeeplyNestedMixOfFunctionsIsInvalid()
    {
        var functions = new[] { ":is(", ":where(", ":not(", ":matches(", ":has(", ":nth-child(n of " };
        var selector = String.Concat(Enumerable.Range(0, Depth).Select(i => functions[i % functions.Length])) + "p" + new String(')', Depth);

        AssertSyntaxError(selector);
    }

    [TestCase(":is(")]
    [TestCase(":where(")]
    [TestCase(":matches(")]
    [TestCase(":has(")]
    [TestCase(":nth-child(n of ")]
    public void NestingUpToTheLimitIsValid(String function)
    {
        Assert.IsNotNull(Parse(Nest(function, Limit)));
        Assert.IsNull(Parse(Nest(function, Limit + 1)));
    }

    [Test]
    public void NotWithNestingUpToTheLimitIsValid()
    {
        // A :not() directly inside another one is invalid on its own, so it nests :is() instead
        Assert.IsNotNull(Parse(":not(" + Nest(":is(", Limit - 1) + ")"));
        Assert.IsNull(Parse(":not(" + Nest(":is(", Limit) + ")"));
    }

    [Test]
    public void MixOfFunctionsUpToTheLimitMatches()
    {
        var document = new HtmlParser().ParseDocument("<div><p>x</p></div>");

        var found = RunWithSmallStack(() => document.QuerySelector(Mix(Limit)));

        Assert.AreEqual("P", found.NodeName);
        AssertSyntaxError(Mix(Limit + 1));

        static String Mix(Int32 depth)
        {
            var functions = new[] { ":is(", ":where(", ":matches(" };
            return String.Concat(Enumerable.Range(0, depth).Select(i => functions[i % functions.Length])) + "p" + new String(')', depth);
        }
    }

    [Test]
    public void FunctionWithoutSelectorArgumentCountsTowardsTheLimit()
    {
        // As in Firefox, whose limit this is, every function is a level of nesting
        Assert.IsNotNull(Parse(Nest(":is(", Limit - 1, ":lang(en)")));
        Assert.IsNull(Parse(Nest(":is(", Limit, ":lang(en)")));
    }

    [Test]
    public void RepeatedDotsDoNotOverflowTheStack()
    {
        AssertSyntaxError(new String('.', Depth));
    }

    [Test]
    public void RepeatedCommentsDoNotOverflowTheStack()
    {
        var comments = String.Concat(Enumerable.Repeat("/**/", Depth));
        var document = new HtmlParser().ParseDocument("<div><p>x</p></div>");

        var found = RunWithSmallStack(() => document.QuerySelector(comments + "p"));

        Assert.IsNotNull(found);
        Assert.AreEqual("P", found.NodeName);
        AssertSyntaxError(comments);
    }

    [Test]
    public void CommentBetweenDotAndIdentIsValid()
    {
        var comments = String.Concat(Enumerable.Repeat("/**/", Depth));
        var document = new HtmlParser().ParseDocument("<div class='other'></div><div id='a' class='foo'></div><div id='b' class='-bar'></div><div id='c' class='1'></div>");

        Assert.AreEqual("a", document.QuerySelector("./*foo*/foo")?.Id);
        Assert.AreEqual("a", document.QuerySelector("./*a*//*b*/foo")?.Id);
        Assert.AreEqual("b", document.QuerySelector("./*foo*/-bar")?.Id);
        Assert.AreEqual("c", document.QuerySelector(@"./*foo*/\31 ")?.Id);
        Assert.AreEqual("a", RunWithSmallStack(() => document.QuerySelector("." + comments + "foo"))?.Id);

        AssertSyntaxError(". /*foo*/foo");
        AssertSyntaxError("./*foo*/ foo");
        AssertSyntaxError("./*foo*/1");
        AssertSyntaxError("./*foo*/.foo");
        AssertSyntaxError("./foo");
        AssertSyntaxError("./*unclosed");
        AssertSyntaxError(String.Concat(Enumerable.Repeat("./**/", Depth)));
    }

    [Test]
    public void ClassSelectorHandlesValidAndInvalidStarts()
    {
        var document = new HtmlParser().ParseDocument("<div class='foo -bar 1 a:b'></div>");

        Assert.IsNotNull(document.QuerySelector(".foo"));
        Assert.IsNotNull(document.QuerySelector(".-bar"));
        Assert.IsNotNull(document.QuerySelector(@".\31 "));
        Assert.IsNotNull(document.QuerySelector(@".a\:b"));
        Assert.IsNull(Parse(".-1"));
        Assert.IsNull(Parse(".-"));
        Assert.IsNull(Parse(@".\"));
        Assert.IsNull(Parse("..foo"));
    }

    [Test]
    public void RepeatedNamespaceChainIsInvalidAndDoesNotOverflowStack()
    {
        var selector = String.Concat(Enumerable.Repeat("*|", Depth)) + "*";

        AssertSyntaxError(selector);
    }

    [Test]
    public void LongChildCombinatorChainDoesNotOverflowStack()
    {
        const Int32 chainLength = 5000;
        var document = new HtmlParser().ParseDocument("<div></div>");
        var current = document.QuerySelector("div")!;

        for (var i = 0; i < chainLength; i++)
        {
            var child = document.CreateElement("div");
            current.AppendChild(child);
            current = child;
        }

        var matching = String.Join(">", Enumerable.Repeat("div", chainLength + 1));
        var nonMatching = "span>" + String.Join(">", Enumerable.Repeat("div", chainLength));

        Assert.IsTrue(RunWithSmallStack(() => current.Matches(matching)));
        Assert.IsFalse(RunWithSmallStack(() => current.Matches(nonMatching)));
    }

    [Test]
    public void LongAdjacentSiblingCombinatorChainDoesNotOverflowStack()
    {
        const Int32 chainLength = 5000;
        var markup = "<div>" + String.Concat(Enumerable.Repeat("<p></p>", chainLength + 1)) + "</div>";
        var document = new HtmlParser().ParseDocument(markup);
        var last = document.QuerySelector("div")!.LastElementChild!;
        var selector = String.Join("+", Enumerable.Repeat("p", chainLength + 1));

        Assert.IsTrue(RunWithSmallStack(() => last.Matches(selector)));
    }

    [Test]
    public void LongColumnCombinatorChainDoesNotOverflowStack()
    {
        const Int32 chainLength = 5000;
        var document = new HtmlParser().ParseDocument("<table><tr><td>x</td></tr></table>");
        var cell = document.QuerySelector("td")!;
        var selector = String.Join("||", Enumerable.Repeat("td", chainLength + 1));

        Assert.IsTrue(RunWithSmallStack(() => cell.Matches(selector)));
    }

    private static String Nest(String function, Int32 depth, String innermost = "p") =>
        String.Concat(Enumerable.Repeat(function, depth)) + innermost + new String(')', depth);

    private static ISelector Parse(String selector) =>
        RunWithSmallStack(() => new CssSelectorParser().ParseSelector(selector));

    private static void AssertSyntaxError(String selector)
    {
        var document = new HtmlParser().ParseDocument("<div><p>x</p></div>");

        var error = Assert.Throws<DomException>(() => RunWithSmallStack(() => document.QuerySelector(selector)));

        Assert.AreEqual((Int32)DomError.Syntax, error.Code);
        Assert.IsNull(Parse(selector));
    }

    private static T RunWithSmallStack<T>(Func<T> function)
    {
        var result = default(T);
        var error = default(ExceptionDispatchInfo);
        var thread = new Thread(() =>
        {
            try
            {
                result = function();
            }
            catch (Exception e)
            {
                error = ExceptionDispatchInfo.Capture(e);
            }
        }, StackSize);

        thread.Start();
        thread.Join();
        error?.Throw();
        return result!;
    }
}
