namespace AngleSharp.Core.Tests.Library
{
    using AngleSharp.Dom;
    using AngleSharp.Html;
    using NUnit.Framework;
    using System;
    using System.Collections.Generic;

    [TestFixture]
    public class PrettyMarkupPrinter
    {
        [Test]
        public void ElementsArePrintedWithAdditionalWhitespaceInPrettyFormatter()
        {
            var output = Print("<html><head></head><body><i></i></body></html>");
            var result = @"<html>
	<head></head>
	<body>
		<i></i>
	</body>
</html>";

            Assert.AreEqual(result.Replace(Environment.NewLine, "\n"), output);
        }

        [Test]
        public void ElementsWithAttributesArePrintedLikeNormalElementsInPrettyFormatter()
        {
            var output = Print("<html><head></head><body><script src=\"//ajax.aspnetcdn.com/ajax/bootstrap/3.0.1/bootstrap.min.js\"></script><script src=\"//ajax.aspnetcdn.com/ajax/jquery/1.9.1/jquery.min.js\"></script></body></html>");
            var result = @"<html>
	<head></head>
	<body>
		<script src=""//ajax.aspnetcdn.com/ajax/bootstrap/3.0.1/bootstrap.min.js""></script>
		<script src=""//ajax.aspnetcdn.com/ajax/jquery/1.9.1/jquery.min.js""></script>
	</body>
</html>";

            Assert.AreEqual(result.Replace(Environment.NewLine, "\n"), output);
        }
        
        [Test]
        public void SelfClosedElementsArePrintedLikeNormalElementsInPrettyFormatter()
        {
            var output = Print("<html><head><meta name=\"this\" content=\"that\"><meta name=\"this\" content=\"that\"></head><body></body></html>");
            var result = @"<html>
	<head>
		<meta name=""this"" content=""that"">
		<meta name=""this"" content=""that"">
	</head>
	<body></body>
</html>";

            Assert.AreEqual(result.Replace(Environment.NewLine, "\n"), output);
        }

        [Test]
        public void StandardWhitespaceIsMergedIntoSerializationOfPrettyFormatter()
        {
            var output = Print(@"
<html>
	<head>
		<meta name=""this"" content=""that"">
		<meta name=""this"" content=""that"">
	</head>
	<body>
	</body>
</html>
");
            var result = @"<html>
	<head>
		<meta name=""this"" content=""that"">
		<meta name=""this"" content=""that"">
	</head>
	<body>
	</body>
</html>";

            Assert.AreEqual(result.Replace(Environment.NewLine, "\n"), output);
        }
        [Test]
        public void CommentsArePlacedCorrectlyInPrettyFormatter()
        {
            var output = Print("<html><head><!--First--></head><!--Second--><body><!--Third--></body></html><!--Fourth-->");
            var result = @"<html>
	<head>
		<!--First-->
	</head>
	<!--Second-->
	<body>
		<!--Third-->
	</body>
</html>
<!--Fourth-->";

            Assert.AreEqual(result.Replace(Environment.NewLine, "\n"), output);
        }

        [Test]
        public void TextAndElementsAreMixedWithTightSpacingInPrettyFormatter()
        {
            var output = Print(@"<html><head></head><body>hello <i>my</i> friend<u>!</u> How are <strong>you</strong>?</body></html>");
            var result = @"<html>
	<head></head>
	<body>hello
		<i>my</i>
		friend<u>!</u>
		How are
		<strong>you</strong>?</body>
</html>";

            Assert.AreEqual(result.Replace(Environment.NewLine, "\n"), output);
        }

        [Test]
        public void TextAndElementsAreMixedWithInsertedSpacingInPrettyFormatter()
        {
            var output = Print(@"<html><head></head><body> hello <i>my</i> friend<u>!</u> How are <strong>you</strong>? </body></html>");
            var result = @"<html>
	<head></head>
	<body>
		hello
		<i>my</i>
		friend<u>!</u>
		How are
		<strong>you</strong>?
	</body>
</html>";

            Assert.AreEqual(result.Replace(Environment.NewLine, "\n"), output);
        }

        [Test]
        public void SpacedConsecutiveAppendedTextNodesKeepSpace_Issue759()
        {
            var document = "<!DOCTYPE html><html><body></body></html>".ToHtmlDocument();
            var body = document.QuerySelector("body");
            body.AppendChild(document.CreateTextNode("To "));  // With a trailing space
            body.AppendChild(document.CreateTextNode("get ")); // With a trailing space
            body.AppendChild(document.CreateTextNode("her."));
            var output = Print(document);
            var result = @"<!DOCTYPE html>
<html>
	<head></head>
	<body>To get her.</body>
</html>";

            Assert.AreEqual(result.Replace(Environment.NewLine, "\n"), output);
        }

        [Test]
        public void SpacedConsecutivePrependedTextNodesKeepSpace()
        {
            var document = "<!DOCTYPE html><html><body></body></html>".ToHtmlDocument();
            var body = document.QuerySelector("body");
            body.AppendChild(document.CreateTextNode("To"));
            body.AppendChild(document.CreateTextNode(" get"));
            body.AppendChild(document.CreateTextNode(" her."));
            var output = Print(document);
            var result = @"<!DOCTYPE html>
<html>
	<head></head>
	<body>To get her.</body>
</html>";

            Assert.AreEqual(result.Replace(Environment.NewLine, "\n"), output);
        }

        [Test]
        public void PreservingFormatting_Issue1131()
        {
            var document = "<!DOCTYPE html><html lang=\"en\"><head><title>Some Title</title></head><body><h1>Test</h1><pre><code class=\"language-F#\">let a = \"something\"\nlet b = \"something else\"\nlet c = \"something completely different\"\n</code></pre></body></html>".ToHtmlDocument();
            IEnumerable<INode> toPreserve=new List<INode>() { document.QuerySelector("code")};
            var output = Print(document, toPreserve);
            var result = @"<!DOCTYPE html>
<html lang=""en"">
	<head>
		<title>Some Title</title>
	</head>
	<body>
		<h1>Test</h1>
		<pre>
			<code class=""language-F#"">let a = ""something""
			let b = ""something else""
			let c = ""something completely different""
			</code>
		</pre>
	</body>
</html>";

            Assert.AreEqual(result.Replace(Environment.NewLine, "\n"), output);
        }

        [Test]
        public void PreservingFormattingEscapesHtmlSpecialCharacters()
        {
            var document = "<!DOCTYPE html><html><body><pre><code>&lt;img src=x onerror=alert(1)&gt;\n&lt;script&gt;alert(1)&lt;/script&gt; &amp; a &gt; b\n</code></pre></body></html>".ToHtmlDocument();
            var toPreserve = new List<INode>() { document.QuerySelector("code") };
            var output = Print(document, toPreserve);
            var result = @"<!DOCTYPE html>
<html>
	<head></head>
	<body>
		<pre>
			<code>&lt;img src=x onerror=alert(1)&gt;
			&lt;script&gt;alert(1)&lt;/script&gt; &amp; a &gt; b
			</code>
		</pre>
	</body>
</html>";

            Assert.AreEqual(result.Replace(Environment.NewLine, "\n"), output);

            var reparsed = output.ToHtmlDocument();
            Assert.IsNull(reparsed.QuerySelector("img"));
            Assert.IsNull(reparsed.QuerySelector("script"));
        }

        [Test]
        public void PreservingFormattingAtRootIndentDoesNotThrowAndEscapesText()
        {
            var document = "<pre><code>&lt;b&gt;line1&lt;/b&gt;\nline2</code></pre>".ToHtmlDocument();
            var code = document.QuerySelector("code");
            var textNode = code.FirstChild;

            var textOutput = textNode.ToHtml(new PrettyMarkupFormatter(new[] { code }));
            Assert.AreEqual("&lt;b&gt;line1&lt;/b&gt;\nline2", textOutput);

            var fragment = document.CreateDocumentFragment();
            fragment.AppendChild(document.CreateTextNode("a < b & c > d\nline2"));

            var fragmentOutput = fragment.ToHtml(new PrettyMarkupFormatter(new INode[] { fragment }));
            Assert.AreEqual("a &lt; b &amp; c &gt; d\nline2", fragmentOutput);
        }

        [Test]
        public void PreservingFormattingEscapesNonBreakingSpaceMatchingHtmlMarkupFormatter()
        {
            var document = "<!DOCTYPE html><html><body><pre><code></code></pre></body></html>".ToHtmlDocument();
            var code = document.QuerySelector("code");
            code.AppendChild(document.CreateTextNode("line1\u00A0value & <tag>\nline2\u00A0end\n"));

            var output = Print(document, new INode[] { code });
            var result = @"<!DOCTYPE html>
<html>
	<head></head>
	<body>
		<pre>
			<code>line1&nbsp;value &amp; &lt;tag&gt;
			line2&nbsp;end
			</code>
		</pre>
	</body>
</html>";

            Assert.AreEqual(result.Replace(Environment.NewLine, "\n"), output);
        }

        private static String Print(IDocument document, IEnumerable<INode> toPreserve)
        {
            return document.ToHtml(new PrettyMarkupFormatter(toPreserve));
        }

        private static String Print(String html)
        {
            return Print(html.ToHtmlDocument());
        }

        private static String Print(IDocument document)
        {
            return document.ToHtml(new PrettyMarkupFormatter());
        }
    }
}
