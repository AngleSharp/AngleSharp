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
    public void TooDeepBranchOfAForgivingListIsNotJustDropped()
    {
        AssertSyntaxError(":is(p, " + Nest(":is(", Depth) + ")");
        AssertSyntaxError(":where(" + Nest(":not(", Depth) + ", p)");
        AssertSyntaxError(":has(" + Nest(":is(", Depth) + ", p)");
    }

    [TestCase("*|*|*")]
    [TestCase("a|b|c")]
    [TestCase("|a|b")]
    [TestCase("p.c|a")]
    [TestCase("*|*|p")]
    public void RepeatedNamespacePrefixIsInvalid(String selector)
    {
        AssertSyntaxError(selector);
    }

    [Test]
    public void LongRepetitionOfNamespacePrefixesIsInvalid()
    {
        AssertSyntaxError(String.Concat(Enumerable.Repeat("*|", Depth)) + "*");
    }

    [TestCase("*|p", 1)]
    [TestCase("*|*", 2)]
    [TestCase("div *|p", 1)]
    [TestCase("div > *|p, *|div", 2)]
    public void SingleNamespacePrefixIsValid(String selector, Int32 count)
    {
        var document = new HtmlParser().ParseDocument("<div><p>x</p></div>");
        var body = document.Body;

        Assert.AreEqual(count, RunWithSmallStack(() => body.QuerySelectorAll(selector).Length));
    }

    [Test]
    public void LongChainOfChildCombinatorsMatches()
    {
        const Int32 depth = 3000;
        var source = "<body>" + String.Concat(Enumerable.Repeat("<span>", depth)) + "<i>x</i>";
        var document = new HtmlParser(new HtmlParserOptions { MaximumDepth = depth + 100 }).ParseDocument(source);
        var chain = "body > " + String.Join(" > ", Enumerable.Repeat("span", depth)) + " > i";
        var tooLong = "body > " + String.Join(" > ", Enumerable.Repeat("span", depth + 1)) + " > i";
        var descendants = String.Join(" ", Enumerable.Repeat("span", depth)) + " i";

        Assert.IsNotNull(RunWithSmallStack(() => document.QuerySelector(chain)));
        Assert.IsNull(RunWithSmallStack(() => document.QuerySelector(tooLong)));
        Assert.IsNotNull(RunWithSmallStack(() => document.QuerySelector(descendants)));
    }

    [Test]
    public void LongChainOfAdjacentSiblingCombinatorsMatches()
    {
        // only adjacent siblings: a chain of ~ that cannot match backtracks through every choice
        const Int32 count = 1500;
        var document = new HtmlParser().ParseDocument("<body>" + String.Concat(Enumerable.Repeat("<p></p>", count)));
        var adjacent = String.Join(" + ", Enumerable.Repeat("p", count));

        Assert.AreEqual(1, RunWithSmallStack(() => document.QuerySelectorAll(adjacent).Length));
    }

    [Test]
    public void LongChainsInEveryLevelOfNestedFunctionsMatch()
    {
        // The worst case for the stack: every function as deep as allowed sits in the first
        // compound of a chain that recurses as many levels as the matcher does before it loops
        const Int32 chain = 40;
        var selector = "*";

        for (var i = 0; i < Limit; i++)
        {
            selector = ":is(" + selector + String.Concat(Enumerable.Repeat(" *", chain)) + ")";
        }

        var depth = Limit * (chain + 1) + 10;
        var source = "<body>" + String.Concat(Enumerable.Repeat("<b>", depth));
        var document = new HtmlParser(new HtmlParserOptions { MaximumDepth = depth + 10 }).ParseDocument(source);

        // only the innermost element: one with too few ancestors backtracks through every choice
        var innermost = document.QuerySelectorAll("b").Last();

        Assert.IsTrue(RunWithSmallStack(() => innermost.Matches(selector)));
    }

    [Test]
    public void DeferredHasIsCheckedOnTheWayBack()
    {
        var document = new HtmlParser().ParseDocument("<div id=a><section><b></b><p id=t></p></section></div><div id=b><i></i><section><p id=u></p></section></div>");

        // the nearest div of #u has no b, so the search has to go on to the next candidate
        Assert.AreEqual("t", document.QuerySelector("div:has(b) section > p")?.Id);
        Assert.AreEqual("u", document.QuerySelector("div:has(i) > section > p")?.Id);
        Assert.AreEqual(2, document.QuerySelectorAll("div:has(section) section p").Length);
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
