namespace AngleSharp.Core.Tests.Vulnerabilities;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AngleSharp.Core.Tests.Mocks;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using AngleSharp.Io;
using NUnit.Framework;

/// <summary>
/// Content of a page that made the library recurse without a limit, or do an amount of work out
/// of all proportion to its size, outside of the tokenizer and the tree builder. What used to
/// overflow runs on a thread with a small, fixed stack.
/// </summary>
[TestFixture]
public class HostileContentTests
{
    private const Int32 StackSize = 256 * 1024;

    [Test]
    public void OriginOfNestedBlobUrlsIsOpaque()
    {
        var url = new Url(Repeat("blob:", 5_000) + "https://example.com/id");

        Assert.IsNull(RunWithSmallStack(() => url.Origin));
    }

    [TestCase("blob:https://example.com/id", "https://example.com")]
    [TestCase("blob:https://example.com:8080/id", "https://example.com:8080")]
    [TestCase("blob:blob:https://example.com/id", null)]
    [TestCase("blob:id", null)]
    public void OriginOfBlobUrl(String address, String expected)
    {
        Assert.AreEqual(expected, new Url(address).Origin);
    }

    [TestCase("[b]")]
    [TestCase("[0]")]
    public void ManyStepsInTheNameOfAJsonFormField(String step)
    {
        var name = "a" + Repeat(step, 20_000);

        var body = RunWithSmallStack(() => SubmitJson(name));

        // Like for any other name that is no valid path, the whole name is the key
        Assert.AreEqual("{\"" + name + "\":\"x\"}", body);
    }

    [Test]
    public void SomeStepsInTheNameOfAJsonFormFieldAreNested()
    {
        const Int32 count = 100;

        var body = RunWithSmallStack(() => SubmitJson("a" + Repeat("[b]", count)));

        Assert.AreEqual("{\"a\":" + Repeat("{\"b\":", count) + "\"x\"" + Repeat("}", count + 1), body);
    }

    [Test]
    public void HolesInTheArraysOfAJsonFormAreBounded()
    {
        // Every step used to add 10,000 elements to the form, and 50 KB to its text
        var body = SubmitJson(Enumerable.Range(0, 10).Select(i => $"a{i}{Repeat("[10000]", 100)}").ToArray());

        Assert.That(body.Length, Is.LessThan(600_000));
        StringAssert.StartsWith("{\"a0\":[" + Repeat("null,", 10_000) + "[null,", body);
        StringAssert.EndsWith("{\"10000\":{\"10000\":\"x\"" + Repeat("}", 101), body);
    }

    [TestCase("[null,null,\"x\"]", "a[2]")]
    [TestCase("[\"x\",null,\"x\",\"x\"]", "a[2]", "a[0]", "a[]")]
    [TestCase("[\"x\",\"x\"]", "a[]", "a[]")]
    [TestCase("[null,[null,\"x\"],null,{\"b\":\"x\"}]", "a[3][b]", "a[1][1]")]
    [TestCase("[null,[\"x\",\"x\"]]", "a[1]", "a[1]")]
    [TestCase("{\"0\":\"x\",\"2\":\"x\",\"b\":\"x\"}", "a[2]", "a[0]", "a[b]")]
    public void SparseArraysOfAJsonForm(String expected, params String[] names)
    {
        Assert.AreEqual("{\"a\":" + expected + "}", SubmitJson(names));
    }

    [TimeBound]
    [Test]
    public void NestedRepetitionsInAPattern()
    {
        // .NET wrote out what such a pattern starts with: more than 4^12 characters, for 100
        AssertFast(() => CheckPattern(Repeat("(?:b", 12) + "a" + Repeat("){4}", 12), "a", true));
    }

    [TimeBound]
    [Test]
    public void VeryLongPattern()
    {
        AssertFast(() => CheckPattern(Repeat("(?!", 16_000) + "a" + Repeat(")", 16_000), "a", false));
    }

    [TimeBound]
    [Test]
    public void SlowPatternForManyAddresses()
    {
        AssertFast(() =>
        {
            var input = "<input type=email multiple pattern='(a+)+b'>".ToHtmlDocument().QuerySelector<IHtmlInputElement>("input");
            input.Value = Repeat(new String('a', 60) + ",", 1_000);
            _ = input.Validity.IsPatternMismatch;
        });
    }

    private static void CheckPattern(String pattern, String value, Boolean mismatch)
    {
        var input = $"<input pattern='{pattern}'>".ToHtmlDocument().QuerySelector<IHtmlInputElement>("input");
        input.Value = value;

        for (var i = 0; i < 30; i++)
        {
            Assert.AreEqual(mismatch, input.Validity.IsPatternMismatch);
        }
    }

    [Test]
    public void AdoptingDeeplyNestedTemplates()
    {
        const Int32 count = 5_000;
        var parser = new HtmlParser(new HtmlParserOptions { MaximumDepth = Int32.MaxValue });
        var template = (IHtmlTemplateElement)parser.ParseDocument(Repeat("<template>", count)).Head.FirstChild;
        var target = parser.ParseDocument("");

        RunWithSmallStack(() => target.Adopt(template));

        Assert.AreSame(target, template.Owner);
        var inert = template.Content.Owner;
        Assert.AreNotSame(target, inert);
        var levels = 1;

        while (template.Content.FirstChild is IHtmlTemplateElement inner)
        {
            Assert.AreSame(inert, inner.Owner);
            Assert.AreSame(inert, inner.Content.Owner);
            template = inner;
            levels++;
        }

        Assert.AreEqual(count, levels);
    }

    [Test]
    public void SlotsAssignedToOneAnotherOverManyLevels()
    {
        const Int32 count = 3_000;
        var parser = new HtmlParser(new HtmlParserOptions { MaximumDepth = Int32.MaxValue });
        // The slot of every shadow tree is the content of the host in it, the outermost gets text
        var document = parser.ParseDocument(
            Repeat("<div><template shadowrootmode=open>", count) + "<slot></slot>" +
            Repeat("</template><slot></slot></div>", count - 1) + "</template>x<b></b>y</div>");
        var host = document.QuerySelector("div");

        while (host.ShadowRoot.QuerySelector("div") is { } inner)
        {
            host = inner;
        }

        var slot = (IHtmlSlotElement)host.ShadowRoot.QuerySelector("slot");

        var distributed = RunWithSmallStack(() => slot.GetDistributedNodes().ToArray());
        var flattened = RunWithSmallStack(() => slot.AssignedNodes(new AssignedNodesOptions { Flatten = true }));

        CollectionAssert.AreEqual(new[] { "x", "B", "y" }, distributed.Select(Describe));
        CollectionAssert.AreEqual(new[] { "x", "B", "y" }, flattened.Select(Describe));
    }

    [Test]
    public void SlotsNestedInTheFallbackContentOfOneAnother()
    {
        var parser = new HtmlParser(new HtmlParserOptions { MaximumDepth = Int32.MaxValue });
        var document = parser.ParseDocument("<div><template shadowrootmode=open>" + Repeat("<slot>", 5_000) + "x<b></b>y</template></div>");
        var slot = (IHtmlSlotElement)document.QuerySelector("div").ShadowRoot.QuerySelector("slot");

        var flattened = RunWithSmallStack(() => slot.AssignedNodes(new AssignedNodesOptions { Flatten = true }));

        CollectionAssert.AreEqual(new[] { "x", "B", "y" }, flattened.Select(Describe));
    }

    [Test]
    public void NestedSelectsDoNotMultiplyTheirContent()
    {
        const String unit = "<select><selectedcontent></selectedcontent><option selected><table><td>";

        // HTML 4.10.17: a selectedcontent of a nested select is disabled. It used to be filled,
        // and everything in it cloned again for the select around: twice as much at every level.
        var some = Repeat(unit, 5).ToHtmlDocument().All.Length;
        var more = Repeat(unit, 10).ToHtmlDocument().All.Length;

        Assert.That(more, Is.LessThan(3 * some));
    }

    [TestCase("<select><selectedcontent></selectedcontent><option>a<option selected>b</select>", "b")]
    [TestCase("<select><selectedcontent></selectedcontent><optgroup><option>a</select>", "a")]
    [TestCase("<select><selectedcontent></selectedcontent><div><option>a</div></select>", "a")]
    [TestCase("<select><selectedcontent></selectedcontent><option>a<div><option selected>b</div></select>", "ab")]
    [TestCase("<select><option>a<selectedcontent></selectedcontent></select>", "")]
    [TestCase("<select><selectedcontent><selectedcontent></selectedcontent></selectedcontent><option selected>a</select>", "a")]
    [TestCase("<select><option>a<selectedcontent></selectedcontent></option><selectedcontent id=x></selectedcontent><option selected>b</select>", "", "b")]
    public void SelectedContentMirrorsTheOptionOfItsOwnSelect(String source, params String[] expected)
    {
        var document = source.ToHtmlDocument();

        CollectionAssert.AreEqual(expected, document.QuerySelectorAll("selectedcontent").Select(m => m.TextContent));
    }

    [TimeBound]
    [Test]
    public void ManyOptionsNestedInOneAnother()
    {
        const Int32 count = 20_000;

        AssertFast(() =>
        {
            var document = ("<select><selectedcontent></selectedcontent>" + Repeat("<option selected><div>", count)).ToHtmlDocument();
            Assert.That(document.QuerySelectorAll("option").Length, Is.EqualTo(2 * count - 1));
        });
    }

    [TimeBound]
    [TestCase("video", "<hr>")]
    [TestCase("audio", "<source>")]
    [TestCase("video", "<source src=a type=b>")]
    public void ManyChildrenOfAMediaElement(String name, String child)
    {
        AssertFast(() =>
        {
            var element = $"<{name}>{Repeat(child, 50_000)}".ToHtmlDocument().QuerySelector<IHtmlMediaElement>(name);
            Assert.AreEqual(50_000, element.ChildNodes.Length);
            _ = element.CurrentSource;
        });
    }

    [TimeBound]
    [TestCase("<iframe></iframe>")]
    [TestCase("<table></table>")]
    [TestCase("<template></template>")]
    public void ManyElementsSetAsInnerHtml(String element)
    {
        var body = "<body>".ToHtmlDocument().Body;
        var source = Repeat(element, 40_000);

        AssertFast(() =>
        {
            body.InnerHtml = source;
            body.InnerHtml = String.Empty;
        });
    }

    [TestCase("<video><hr><source><source src=http://a/b><source src=http://a/c></video>", "http://a/b")]
    [TestCase("<video src=http://a/d><source src=http://a/b></video>", "http://a/d")]
    public void CurrentSourceIsTheFirstOne(String source, String expected)
    {
        Assert.AreEqual(expected, source.ToHtmlDocument().QuerySelector<IHtmlMediaElement>("video").CurrentSource);
    }

    [Test]
    public void PagesFramingOneAnotherLoadOnce()
    {
        // HTML 4.8.5: a frame does not load the address of a document around it
        var requests = Load(address => address.EndsWith("/a") ? "<iframe src=/b></iframe>" : "<iframe src=/a#x></iframe>");

        CollectionAssert.AreEqual(new[] { "http://localhost/a", "http://localhost/b" }, requests);
    }

    [Test]
    public void SiblingFramesOfTheSamePageAllLoad()
    {
        var requests = Load(address => address.EndsWith("/a") ? "<iframe src=/b></iframe><iframe src=/b></iframe>" : "");

        Assert.AreEqual(3, requests.Count);
    }

    [Test]
    public void FrameWithContentLoadsItOnce()
    {
        var requests = Load(address => address.EndsWith("/a") ? "<iframe srcdoc=\"<iframe src=/b></iframe>\"></iframe>" : "");

        CollectionAssert.AreEqual(new[] { "http://localhost/a", "http://localhost/b" }, requests);
    }

    [TestCase("<iframe src='/{0}'></iframe>")]
    [TestCase("<iframe srcdoc=\"<iframe src='/{0}'></iframe>\"></iframe>")]
    [TestCase("<link rel=import href='/{0}'>")]
    [TestCase("<iframe srcdoc=\"<link rel=import href='/{0}'>\"></iframe>")]
    public void EndlessChainOfEmbeddedDocumentsIsCut(String content)
    {
        var count = 0;
        var requests = Load(_ => String.Format(content, ++count));

        Assert.That(requests.Count, Is.InRange(2, 11));
    }

    private static List<String> Load(Func<String, String> site)
    {
        var requests = new List<String>();
        var config = Configuration.Default.With(new VirtualRequester(request =>
        {
            requests.Add(request.Address.Href);

            // Fails the test instead of ending the process, if there is no end otherwise
            if (requests.Count > 15)
            {
                throw new InvalidOperationException("Too many requests.");
            }

            return new DefaultResponse
            {
                Address = request.Address,
                StatusCode = HttpStatusCode.OK,
                Content = new MemoryStream(Encoding.UTF8.GetBytes("<!doctype html><body>" + site(request.Address.Href))),
                Headers = new Dictionary<String, String> { ["Content-Type"] = "text/html" },
            };
        })).WithDefaultLoader(new LoaderOptions { IsResourceLoadingEnabled = true });

        var task = Task.Run(() => BrowsingContext.New(config).OpenAsync("http://localhost/a"));
        Assert.IsTrue(task.Wait(TimeSpan.FromSeconds(20)), "The page did not finish loading.");
        return requests;
    }

    private static String SubmitJson(params String[] names)
    {
        var inputs = String.Concat(names.Select(name => $"<input name=\"{name}\" value=x>"));
        var document = $"<form method=post enctype=application/json action=http://localhost>{inputs}</form>".ToHtmlDocument();
        using var reader = new StreamReader(document.Forms[0].GetSubmission().Body);
        return reader.ReadToEnd();
    }

    private static String Describe(INode node) => node is IText text ? text.Data : node.NodeName;

    private static String Repeat(String value, Int32 count) => String.Concat(Enumerable.Repeat(value, count));

    private static void AssertFast(Action action)
    {
        var stopwatch = Stopwatch.StartNew();
        action();
        Assert.That(stopwatch.Elapsed, Is.LessThan(TimeSpan.FromSeconds(5)));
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
