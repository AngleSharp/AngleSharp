namespace AngleSharp.Core.Tests.Library
{
    using AngleSharp.Dom;
    using AngleSharp.Html.Dom;
    using NUnit.Framework;
    using System;

    [TestFixture]
    public class SelectSubmissionTests
    {
        [TestCase("", "<option value=a selected>A</option><option value=b>B</option>", true, "before=1&after=2")]
        [TestCase("multiple", "<option value=a selected>A</option><option value=b>B</option>", true, "before=1&after=2")]
        [TestCase("multiple", "<option value=a>A</option><option value=b>B</option>", false, "before=1&after=2")]
        [TestCase("size=2", "<option value=a>A</option><option value=b>B</option>", false, "before=1&after=2")]
        [TestCase("", "<option value=a selected disabled>A</option><option value=b>B</option>", false, "before=1&after=2")]
        [TestCase("", "<optgroup disabled><option value=a selected>A</option></optgroup><option value=b>B</option>", false, "before=1&after=2")]
        [TestCase("multiple", "<optgroup disabled><option value=a selected>A</option></optgroup><option value=b selected>B</option><option value=c selected>C</option>", false, "before=1&choice=b&choice=c&after=2")]
        [TestCase("", "<option value=a>A</option><option value=b>B</option>", false, "before=1&choice=a&after=2")]
        public void SubmissionIncludesOnlySelectedEnabledOptions(String attributes, String options, Boolean clearSelection, String expectedQuery)
        {
            var document = ("<form action='https://example.com/submit'><input name=before value=1>" +
                "<select name=choice " + attributes + ">" + options + "</select>" +
                "<input name=after value=2></form>").ToHtmlDocument();
            var select = document.QuerySelector<IHtmlSelectElement>("select");
            var form = document.QuerySelector<IHtmlFormElement>("form");

            if (clearSelection)
            {
                select.Value = "missing";
            }

            var request = form.GetSubmission();

            Assert.IsNotNull(request);
            Assert.AreEqual(expectedQuery, request.Target.Query);
        }

        [Test]
        public void SubmissionIncludesControlsAssociatedFromOutsideTheForm()
        {
            var document = ("<input name=before value=0 form=f>" +
                "<form id=f action='https://example.com/submit'><input name=inside value=1></form>" +
                "<input name=after value=2 form=f><input name=other value=3>" +
                "<select name=choice form=f><option value=c selected>C</option></select>").ToHtmlDocument();
            var form = document.QuerySelector<IHtmlFormElement>("form");

            var request = form.GetSubmission();

            Assert.AreEqual(4, form.Elements.Length);
            Assert.AreEqual("before=0&inside=1&after=2&choice=c", request.Target.Query);
        }

        [Test]
        public void SubmissionIncludesControlsAssociatedInsideAShadowTree()
        {
            var document = "<div id=host></div>".ToHtmlDocument();
            var shadow = document.GetElementById("host").AttachShadow();
            shadow.InnerHtml = "<form id=f action='https://example.com/submit'><input name=inside value=1></form><input name=after value=2 form=f>";
            var form = (IHtmlFormElement)shadow.FirstChild;

            var request = form.GetSubmission();

            Assert.AreSame(form, shadow.LastChild is IHtmlInputElement after ? after.Form : null);
            Assert.AreEqual("inside=1&after=2", request.Target.Query);
        }
    }
}
