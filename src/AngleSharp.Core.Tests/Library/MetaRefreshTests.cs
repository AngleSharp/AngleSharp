namespace AngleSharp.Core.Tests.Library
{
    using AngleSharp.Dom;
    using NUnit.Framework;
    using System;
    using System.Collections.Generic;

    [TestFixture]
    public class MetaRefreshTests
    {
        private static List<Url> Parse(String html)
        {
            var asked = new List<Url>();
            var config = Configuration.Default.WithMetaRefresh(url =>
            {
                asked.Add(url);
                return false;
            });
            var context = BrowsingContext.New(config);
            context.OpenAsync(res => res.Content(html).Address("http://example.com/page")).Wait();
            return asked;
        }

        [Test]
        public void PredicateIsAskedWithTheRedirectUrl()
        {
            var asked = Parse("<meta http-equiv=refresh content='0; url=/next'>");

            Assert.AreEqual(1, asked.Count);
            Assert.AreEqual("http://example.com/next", asked[0].Href);
        }

        [Test]
        public void PredicateIsAskedWithTheDocumentUrlWithoutAnUrl()
        {
            var asked = Parse("<meta http-equiv=refresh content='5'>");

            Assert.AreEqual(1, asked.Count);
            Assert.AreEqual("http://example.com/page", asked[0].Href);
        }

        [TestCase("<meta http-equiv=refresh>")]
        [TestCase("<meta http-equiv=refresh content=''>")]
        [TestCase("<meta http-equiv=refresh content='-1'>")]
        [TestCase("<meta http-equiv=refresh content='-5; url=/next'>")]
        [TestCase("<meta http-equiv=refresh content='2147483647'>")]
        [TestCase("<meta http-equiv=refresh content='99999999999'>")]
        public void RefreshThatCannotBeScheduledIsIgnored(String html)
        {
            List<Url> asked = null;

            Assert.DoesNotThrow(() => asked = Parse(html));
            Assert.AreEqual(0, asked.Count);
        }
    }
}
