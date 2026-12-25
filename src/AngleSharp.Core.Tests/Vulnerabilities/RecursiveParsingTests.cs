namespace AngleSharp.Core.Tests.Vulnerabilities;

using System;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Threading;
using AngleSharp.Dom;
using AngleSharp.Html.Construction;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using AngleSharp.Html.Parser.Tokens.Struct;
using AngleSharp.Text;
using NUnit.Framework;

/// <summary>
/// Sequences that made the parser call itself once per repetition: a pre or listing start tag
/// handled the token after it, and the tokenizer went from one state into the next by a call for
/// &lt;/&gt; and for --! in a comment. No depth limit applies to that, and the resulting stack
/// overflow cannot be caught. Each test runs on a thread with a small, fixed stack, far past the
/// number of repetitions that overflowed it.
/// </summary>
[TestFixture]
public class RecursiveParsingTests
{
    private const Int32 Count = 20_000;
    private const Int32 StackSize = 256 * 1024;

    public enum Input
    {
        Text,
        Stream,
        Async,
    }

    [Test]
    public void ManyConsecutivePreformattedStartTags([Values("pre", "listing")] String name, [Values] Input input)
    {
        var document = RunWithSmallStack(() => Parse(Repeat($"<{name}>") + "\nx", input));

        Assert.AreEqual(Count, document.QuerySelectorAll(name).Length);
        Assert.AreEqual("x", document.Body.TextContent);
    }

    [Test]
    public void ManyConsecutivePreformattedStartTagsInFragment()
    {
        var context = "<div></div>".ToHtmlDocument().QuerySelector("div");
        var source = Repeat("<pre>");

        var nodes = RunWithSmallStack(() => new HtmlParser().ParseFragment(source, context));

        Assert.AreEqual(Count, nodes.QuerySelectorAll("pre").Count());
    }

    [Test]
    public void ManyEmptyEndTags([Values] Input input)
    {
        var document = RunWithSmallStack(() => Parse("a" + Repeat("</>") + "b<i>c</i>", input));

        Assert.AreEqual("ab<i>c</i>", document.Body.InnerHtml);
    }

    [Test]
    public void ManyCommentEndBangs([Values("<!--", "<!---")] String start, [Values] Input input)
    {
        var bangs = Repeat("--!");
        var document = RunWithSmallStack(() => Parse(start + bangs + "-->x", input));

        // "<!---" only contributes a dash of its own to the first "--!"
        var data = start.Substring("<!--".Length) + bangs;
        Assert.AreEqual(data, ((IComment)document.FirstChild).Data);
        Assert.AreEqual("x", document.Body.TextContent);
    }

    [TestCase("<!--a--!-->", "a--!")]
    [TestCase("<!--a--!--!>", "a--!")]
    [TestCase("<!--a--!-b-->", "a--!-b")]
    [TestCase("<!--a--!--b-->", "a--!--b")]
    [TestCase("<!--a--!b-->", "a--!b")]
    [TestCase("<!--a--!--->", "a--!-")]
    [TestCase("<!--a--!-", "a--!")]
    [TestCase("<!--a--!--", "a--!")]
    [TestCase("<!--a--!", "a")]
    public void CommentEndBangKeepsItsData(String source, String expected)
    {
        var document = source.ToHtmlDocument();

        Assert.AreEqual(expected, ((IComment)document.FirstChild).Data);
    }

    [TestCase("<pre>\nx", "<pre>x</pre>")]
    // The serializer writes a newline for the parser to drop if the text starts with one
    [TestCase("<pre>\n\nx", "<pre>\n\nx</pre>")]
    [TestCase("<pre>&#10;x", "<pre>x</pre>")]
    [TestCase("<pre></>\nx", "<pre>x</pre>")]
    [TestCase("<pre><pre>\nx", "<pre><pre>x</pre></pre>")]
    [TestCase("<pre><b>\nx", "<pre><b>\nx</b></pre>")]
    [TestCase("<pre><!---->\nx", "<pre><!---->\nx</pre>")]
    [TestCase("<pre></pre>\nx", "<pre></pre>\nx")]
    [TestCase("<listing>\nx", "<listing>x</listing>")]
    [TestCase("<textarea>\nx</textarea>\ny", "<textarea>x</textarea>\ny")]
    [TestCase("<textarea></textarea>\ny", "<textarea></textarea>\ny")]
    [TestCase("<textarea>", "<textarea></textarea>")]
    public void OnlyTheNewLineRightAfterTheStartTagIsDropped(String source, String expected)
    {
        foreach (var input in new[] { Input.Text, Input.Stream, Input.Async })
        {
            Assert.AreEqual(expected, Parse(source, input).Body.InnerHtml, input.ToString());
        }
    }

    [TestCase("<table><pre><td>x", "<pre></pre><table><tbody><tr><td>x</td></tr></tbody></table>")]
    [TestCase("<table><listing><tr><td>x", "<listing></listing><table><tbody><tr><td>x</td></tr></tbody></table>")]
    public void OnlyThePreformattedElementIsFosterParented(String source, String expected)
    {
        // HTML 13.2.6.4.9: foster parenting is enabled for the misplaced token alone. The token
        // after it was handled within that step, so the parts of the table left the table too.
        foreach (var input in new[] { Input.Text, Input.Stream, Input.Async })
        {
            Assert.AreEqual(expected, Parse(source, input).Body.InnerHtml, input.ToString());
        }
    }

    [Test]
    public void MiddlewareSeesTheTokenAfterAPreformattedStartTag()
    {
        var parser = new HtmlParser();
        var names = new StringBuilder();

        // The b used to be handled along with the pre, hence without asking the middleware
        TokenConsumptionResult Middleware(ref StructHtmlToken token, TokenConsumer next)
        {
            names.Append(token.Name.ToString()).Append(';');
            next(ref token);
            return TokenConsumptionResult.Continue;
        }

        parser.ParseDocument<Document, Element>(new TextSource("<pre><b><i>"), Middleware);

        StringAssert.StartsWith("pre;b;i;", names.ToString());
    }

    private static String Repeat(String value) => String.Concat(Enumerable.Repeat(value, Count));

    private static IHtmlDocument Parse(String source, Input input)
    {
        var parser = new HtmlParser();

        return input switch
        {
            Input.Stream => parser.ParseDocument(new MemoryStream(Encoding.UTF8.GetBytes(source))),
            Input.Async => parser.ParseDocumentAsync(source, CancellationToken.None).GetAwaiter().GetResult(),
            _ => (IHtmlDocument)source.ToHtmlDocument(),
        };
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
