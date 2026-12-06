namespace AngleSharp.Core.Tests.Library
{
    using AngleSharp.Core.Tests.Mocks;
    using AngleSharp.Dom;
    using AngleSharp.Html.Dom;
    using AngleSharp.Io;
    using NUnit.Framework;
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;

    [TestFixture]
    public class FragmentResourceLoadingTests
    {
        private static async Task<(IDocument Document, List<String> Requests)> CreateDocumentAsync()
        {
            var requests = new List<String>();
            var requester = new MockRequester { OnRequest = request => requests.Add(request.Address.Href) };
            var config = Configuration.Default.With(requester).WithDefaultLoader(new LoaderOptions { IsResourceLoadingEnabled = true });
            var document = await BrowsingContext.New(config).OpenAsync(m => m.Content("<!doctype html><body></body>").Address("https://example.com/page/"));
            return (document, requests);
        }

        [Test]
        public async Task ImageOfInnerHtmlLoadsAgainstTheDocumentAddress()
        {
            var (document, requests) = await CreateDocumentAsync();

            document.Body.InnerHtml = "<p><img src=images/logo.png></p>";
            var image = document.QuerySelector<IHtmlImageElement>("img");
            await Task.Delay(50);

            // nothing until what shows it loads it
            Assert.That(requests, Is.Empty);

            await image.LoadAsync(new Url(image.Source));

            Assert.That(requests, Is.EqualTo(new[] { "https://example.com/page/images/logo.png" }));
        }

        [Test]
        public async Task ImageOfFragmentRequestsNothingByItself()
        {
            var (document, requests) = await CreateDocumentAsync();
            var scratch = document.CreateElement("div");

            scratch.InnerHtml = "<img src=/images/a.png><img srcset=\"/images/b.png 1x\">";
            await Task.Delay(50);

            Assert.That(requests, Is.Empty);
            Assert.That(document.QuerySelectorAll("img").Length, Is.EqualTo(0));
        }

        [Test]
        public async Task AdoptingAnImageResolvesItsSourceAgain()
        {
            var (document, requests) = await CreateDocumentAsync();
            var other = await BrowsingContext.New(Configuration.Default).OpenAsync(m => m.Content("<img src=x.png>").Address("https://other.example/"));
            var image = other.QuerySelector<IHtmlImageElement>("img");

            document.Body.AppendChild(image);
            await image.LoadAsync(new Url(image.Source));

            Assert.That(requests, Does.Contain("https://example.com/page/x.png"));
        }

        [TestCase("<iframe src=frame.html></iframe>", "https://example.com/page/frame.html")]
        [TestCase("<object data=movie.swf></object>", "https://example.com/page/movie.swf")]
        [TestCase("<embed src=movie.swf>", "https://example.com/page/movie.swf")]
        [TestCase("<video src=clip.mp4></video>", "https://example.com/page/clip.mp4")]
        public async Task ResourceOfInnerHtmlLoadsAgainstTheDocumentAddress(String html, String expected)
        {
            var (document, requests) = await CreateDocumentAsync();

            document.Body.InnerHtml = "<div>" + html + "</div>";
            await Task.Delay(100);

            Assert.That(requests, Is.EqualTo(new[] { expected }));
        }

        [TestCase("<iframe src=frame.html></iframe>", "https://example.com/page/frame.html")]
        [TestCase("<object data=movie.swf></object>", "https://example.com/page/movie.swf")]
        [TestCase("<embed src=movie.swf>", "https://example.com/page/movie.swf")]
        public async Task FrameOrObjectOfDetachedFragmentLoadsOnceInTheDocument(String html, String expected)
        {
            var (document, requests) = await CreateDocumentAsync();
            var scratch = document.CreateElement("div");

            scratch.InnerHtml = "<p>" + html + "</p>";
            await Task.Delay(100);
            Assert.That(requests, Is.Empty);

            document.Body.AppendChild(scratch);
            await Task.Delay(100);
            Assert.That(requests, Is.EqualTo(new[] { expected }));
        }

        [TestCase("<iframe src=frame.html></iframe>", "https://example.com/page/frame.html")]
        [TestCase("<object data=movie.swf></object>", "https://example.com/page/movie.swf")]
        [TestCase("<embed src=movie.swf>", "https://example.com/page/movie.swf")]
        public async Task FrameOrObjectOfTemplateContentLoadsOnceInTheDocument(String html, String expected)
        {
            // Template contents belong to another document, so the document itself had none of
            // these until the move adopted them, which must not let it skip looking for them.
            var (document, requests) = await CreateDocumentAsync();
            var template = (IHtmlTemplateElement)document.CreateElement("template");
            template.InnerHtml = "<div><p>" + html + "</p></div>";
            await Task.Delay(100);
            Assert.That(requests, Is.Empty);

            document.Body.AppendChild(template.Content);
            await Task.Delay(100);
            Assert.That(requests, Is.EqualTo(new[] { expected }));
        }

        [TestCase("<iframe src=frame.html></iframe>", "src", "https://example.com/page/frame.html", "https://example.com/page/other.html")]
        [TestCase("<object data=movie.swf></object>", "data", "https://example.com/page/movie.swf", "https://example.com/page/other.html")]
        [TestCase("<embed src=movie.swf>", "src", "https://example.com/page/movie.swf", "https://example.com/page/other.html")]
        public async Task FrameOrObjectChangedWhileRemovedLoadsWhenInsertedAgain(String html, String attribute, String first, String second)
        {
            // A source set while the element is out of the document loads nothing until it is
            // inserted again: removing it must not leave its old ancestors or its own subtree
            // believing there is nothing to look for when it comes back.
            var (document, requests) = await CreateDocumentAsync();
            document.Body.InnerHtml = "<section><div><p>" + html + "</p></div></section><aside></aside>";
            await Task.Delay(100);
            Assert.That(requests, Is.EqualTo(new[] { first }));

            var div = document.QuerySelector("div");
            div.Remove();
            div.QuerySelector("p").FirstElementChild.SetAttribute(attribute, "other.html");
            await Task.Delay(100);
            Assert.That(requests, Is.EqualTo(new[] { first }));

            document.QuerySelector("aside").AppendChild(div);
            await Task.Delay(100);
            Assert.That(requests, Is.EqualTo(new[] { first, second }));
        }

        [Test]
        public async Task FrameMadeByScriptLoadsOnceAppended()
        {
            var (document, requests) = await CreateDocumentAsync();
            var frame = document.CreateElement("iframe");

            frame.SetAttribute("src", "frame.html");
            await Task.Delay(100);
            Assert.That(requests, Is.Empty);

            document.Body.AppendChild(frame);
            await Task.Delay(100);
            Assert.That(requests, Is.EqualTo(new[] { "https://example.com/page/frame.html" }));
        }

        [Test]
        public async Task FrameOfParsedDocumentLoadsOnce()
        {
            var requests = new List<String>();
            var requester = new MockRequester { OnRequest = request => requests.Add(request.Address.Href) };
            var config = Configuration.Default.With(requester).WithDefaultLoader(new LoaderOptions { IsResourceLoadingEnabled = true });

            await BrowsingContext.New(config).OpenAsync(m => m.Content("<!doctype html><body><div><iframe src=frame.html></iframe></div>").Address("https://example.com/page/"));
            await Task.Delay(100);

            Assert.That(requests, Is.EqualTo(new[] { "https://example.com/page/frame.html" }));
        }
    }
}
