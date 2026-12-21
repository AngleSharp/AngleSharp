namespace AngleSharp.Core.Tests.Html
{
    using AngleSharp.Dom;
    using AngleSharp.Html;
    using AngleSharp.Html.Dom.Events;
    using AngleSharp.Html.Parser;
    using AngleSharp.Html.Parser.Tokens;
    using AngleSharp.Text;
    using NUnit.Framework;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;

    /// <summary>
    /// The tokenizer takes runs of plain text - character data, raw text, attribute values,
    /// comments, names - out of a string or an array in one go, and reads every other source
    /// one character at a time. Both ways have to arrive at the same tokens, the same errors
    /// and the same positions, so each input here goes through all of them.
    /// </summary>
    [TestFixture]
    public class HtmlBulkScanningTests
    {
        private static readonly String[] Sources =
        [
            // character data with every kind of line break, a NUL and references
            "plain\r\ntext\rwith\nbreaks &amp; a\0NUL &notanentity; &#x41;<p>and\r\n\r\nmore</p>",
            // names: upper case, NUL, quotes, equals, solidus, non-ASCII
            "<DIV ID=a CLASS='B'><sPaN dAtA-X=\"1\"></SPAN><x-ä ö=ü></x-ä><a\0b c\0d=e></a\0b><p a\"b='c' d<e=f g=h/ i></p></DIV>",
            // attribute values: both quotes, unquoted, references, breaks, NUL, empty, missing
            "<a href=\"a&amp;b\r\nc\0d&notit;e&lt\" title='x\"y&#39;z\r' data-a=un&amp;quoted data-b=\"\" data-c='' data-d data-e = \"spaced\" >x</a>",
            // many attributes, duplicates, more than fit a token inline, more than the plain scan covers
            "<i a=1 b=2 c=3 d=4 e=5 A=6 f=7 g=8 h=9 i=10 b=11 j=12></i><b a=1 b=2 c=3 d=4 e=5 f=6 g=7 h=8 i=9 j=10></b>",
            // comments
            "<!-- a - b -- c --- d\r\ne\0f --><!----><!--->--><!-- unfinished - -",
            "<!-- a --!> b <!-- c --!- d --><!-x><!doctype html><?pi x?>",
            // raw text, RCDATA and their end tags
            "<style>a < b\r\n</styl></STYLE ><title>t &amp; <b>\0\r</TITLE><textarea>\r\n</textare x\r</textarea><xmp>&amp;<</xmp>",
            // script data, escaped and double escaped
            "<script>if (a < b && c > d) { '</scrip' }\r\n\0</script><script><!-- - -- <script>'</script>' --> -</script> x</script>",
            "<script><!--<script>-</script>--<x\r\n--></script><script><!-- unfinished -",
            // plain text swallows the rest
            "<p>before</p><plaintext>after </plaintext> <b>\r\n\0 &amp; all of it",
            // foreign content, CDATA
            "<svg viewBox='0 0 1 1'><foreignObject><P>x</P></foreignObject><![CDATA[a ]] b ]]> c]]></svg><math><mi xlink:href=a>&lt;</mi></math>",
            // everything that can end early
            "<", "</", "<a", "<a ", "<a b", "<a b=", "<a b='c", "<a b=\"c", "<a b=c", "<a b='c'", "<a/", "<!--", "<!-- a", "&", "&am", "a\r", "<a b\r", "<A\r\n",
        ];

        // U+FFFF, the character the tokenizer takes for the end of the file, in every kind of
        // run. Named with escapes: a test whose name holds one is dropped by the test host.
        private static readonly TestCaseData[] NonCharacterSources = Array.ConvertAll(
            new[]
            {
                "\uffff<p>\uffff a\uffff</p>\uffff<a\uffffb c\uffff=\uffff d='\uffff' e=\"x\uffff\">\r\n\uffff</a\uffffb>",
                "<!--\uffff-\uffff--><script>\uffff<\uffff</script><style>\uffff</style><title>\uffff</title><plaintext>\uffff",
                "\uffff", "a\uffff", "<\uffff", "<a \uffff", "&\uffff", "\r\uffff", "\uffff\uffff",
            },
            html => new TestCaseData(html).SetArgDisplayNames(Escape(html)));

        [TestCaseSource(nameof(Sources))]
        [TestCaseSource(nameof(NonCharacterSources))]
        public void TokensDoNotDependOnHowTheSourceIsRead(String html)
        {
            var expected = Tokenize(new TextSource(html));

            Assert.AreEqual(expected, Tokenize(new TextSource(new ReadOnlyMemoryTextSource(html.AsMemory()))), "from memory");
            Assert.AreEqual(expected, Tokenize(new TextSource(new ReadOnlyMemoryTextSource(Padded(html)))), "from a slice");
            Assert.AreEqual(expected, Tokenize(new TextSource(new CharArrayTextSource(html.ToCharArray(), html.Length))), "from an array");
            Assert.AreEqual(expected, Tokenize(new TextSource(new ReadOnlyByteTextSource(Encoding.UTF8.GetBytes(html)))), "from bytes");
        }

        [TestCaseSource(nameof(Sources))]
        [TestCaseSource(nameof(NonCharacterSources))]
        public void TreeDoesNotDependOnHowTheSourceIsRead(String html)
        {
            var expected = Parse(parser => parser.ParseDocument(new TextSource(html)));

            Assert.AreEqual(expected, Parse(parser => parser.ParseDocument(html)), "from a string");
            Assert.AreEqual(expected, Parse(parser => parser.ParseDocument(html.AsMemory())), "from memory");
            Assert.AreEqual(expected, Parse(parser => parser.ParseDocument(html.ToCharArray(), html.Length)), "from an array");
            Assert.AreEqual(expected, Parse(parser => parser.ParseDocument(new ReadOnlyMemory<Byte>(Encoding.UTF8.GetBytes(html)))), "from bytes");
            Assert.AreEqual(expected, Parse(parser => parser.ParseDocument(new MemoryStream(Encoding.UTF8.GetBytes(html)))), "from a stream");
            Assert.AreEqual(expected, Parse(parser => parser.ParseDocument(new TrickleStream(Encoding.UTF8.GetBytes(html)))), "from a stream of unknown length");
            Assert.AreEqual(expected, Parse(parser => parser.ParseDocumentAsync(new TrickleStream(Encoding.UTF8.GetBytes(html))).Result), "from a stream, asynchronously");
        }

        [Test]
        public void StreamOfUnknownLengthIsReadWhole()
        {
            // Long enough to outgrow the first buffer the stream is read into several times
            var html = "<p class=a>" + new String('x', 100000) + "</p><p>\u00e9\u00e8</p>";
            var expected = Parse(parser => parser.ParseDocument(new TextSource(html)));

            Assert.AreEqual(expected, Parse(parser => parser.ParseDocument(new TrickleStream(Encoding.UTF8.GetBytes(html)))));
        }

        [Test]
        public void HeadOfStreamIsParsedWithoutReadingItWhole()
        {
            var html = "<head><title>a</title></head><body>" + new String('x', 100000) + "</body>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(html));
            var head = new HtmlParser().ParseHead(stream);

            Assert.AreEqual("a", head.TextContent);
            Assert.Less(stream.Position, stream.Length);
        }

        [Test]
        public void NonCharacterIsReplacedInsteadOfEndingTheInput()
        {
            // U+FFFF is the end of the file to the tokenizer, so one in the input comes out as
            // U+FFFD - as it always has from a stream; from anything else, the parse stopped at
            // the first one that was not in a run read in bulk, i.e., right after a ">"
            var html = "<p id=a>\uffff</p><p id=b title=\"\uffff\">x\uffffy</p><p id=c></p>";
            var bytes = Encoding.UTF8.GetBytes(html);
            var inputs = new (String, Func<HtmlParser, IDocument>)[]
            {
                ("string", parser => parser.ParseDocument(html)),
                ("memory", parser => parser.ParseDocument(html.AsMemory())),
                ("array", parser => parser.ParseDocument(html.ToCharArray(), html.Length)),
                ("text source", parser => parser.ParseDocument(new TextSource(html))),
                ("bytes", parser => parser.ParseDocument(new ReadOnlyMemory<Byte>(bytes))),
                ("stream", parser => parser.ParseDocument(new MemoryStream(bytes))),
                ("streaming", parser => parser.ParseDocumentAsync(new MemoryStream(bytes), HtmlStreamSourceMode.Streaming, Encoding.UTF8).Result),
            };

            foreach (var (name, parse) in inputs)
            {
                var document = parse(new HtmlParser());

                Assert.AreEqual("\ufffd", document.GetElementById("a").TextContent, name);
                Assert.AreEqual("\ufffd", document.GetElementById("b").GetAttribute("title"), name);
                Assert.AreEqual("x\ufffdy", document.GetElementById("b").TextContent, name);
                Assert.IsNotNull(document.GetElementById("c"), name);
            }
        }

        [Test]
        public void TreeOfAllSourcesTogetherDoesNotDependOnHowTheSourceIsRead()
        {
            // One input after the other, so that each kind of run also starts where another ended.
            var html = String.Join("\r\n", Sources, 0, 11);
            var expected = Parse(parser => parser.ParseDocument(new TextSource(html)));

            Assert.AreEqual(expected, Parse(parser => parser.ParseDocument(html)));
            Assert.AreEqual(expected, Parse(parser => parser.ParseDocument(html.AsMemory())));
        }

        [Test]
        public void NamesAreTakenOverWithTheirCaseWhenPreserved()
        {
            var html = "<svg viewBox=a><P ID=x dataFoo=y></P></svg>";
            var options = new HtmlParserOptions { IsPreservingAttributeNames = true };
            var expected = Parse(parser => parser.ParseDocument(new TextSource(html)), options);

            Assert.AreEqual(expected, Parse(parser => parser.ParseDocument(html.AsMemory()), options));
            StringAssert.Contains("dataFoo=\"y\"", expected);
        }

        [Test]
        public void DuplicatesAreFoundInEachTagOfManyAttributesOnItsOwn()
        {
            // More than eight attributes take the set-based check, and the set is shared by all
            // tags of a document: the names of the first tag must not count against the second.
            var html = "<p a=1 b=2 c=3 d=4 e=5 f=6 g=7 h=8 i=9 a=10></p><p a=1 b=2 c=3 d=4 e=5 f=6 g=7 h=8 i=9 j=10></p>";
            var errors = 0;
            var others = 0;
            var document = html.ToHtmlDocument(onError: (_, _) => errors++);
            var paragraphs = document.QuerySelectorAll("p");
            // What a document reports that has no attribute twice, e.g., the missing doctype.
            "<p a=1 b=2 c=3 d=4 e=5 f=6 g=7 h=8 i=9 j=10></p>".ToHtmlDocument(onError: (_, _) => others++);

            Assert.AreEqual(9, paragraphs[0].Attributes.Length);
            Assert.AreEqual("1", paragraphs[0].GetAttribute("a"));
            Assert.AreEqual(10, paragraphs[1].Attributes.Length);
            Assert.AreEqual("10", paragraphs[1].GetAttribute("j"));
            Assert.AreEqual(others + 1, errors);
        }

        [Test]
        public void LongRunsOfEveryKindAreTakenOverComplete()
        {
            // Longer than any window a search is done in, with the terminator at the very end.
            var run = new String('x', 5000);
            var html = $"<p class=\"{run}\" id='{run}'>{run}</p><!--{run}--><script>{run}</script><style>{run}</style><{run} {run}={run}>";
            var document = html.ToHtmlDocument();
            var paragraph = document.QuerySelector("p");

            Assert.AreEqual(run, paragraph.GetAttribute("class"));
            Assert.AreEqual(run, paragraph.GetAttribute("id"));
            Assert.AreEqual(run, paragraph.TextContent);
            Assert.AreEqual(run, document.Body.ChildNodes[1].TextContent);
            Assert.AreEqual(run, document.QuerySelector("script").TextContent);
            Assert.AreEqual(run, document.QuerySelector("style").TextContent);
            Assert.AreEqual(run, document.Body.LastElementChild.LocalName);
            Assert.AreEqual(run, document.Body.LastElementChild.GetAttribute(run));
        }

        /// <summary>
        /// A stream that cannot seek and hands out a few bytes at a time, as one off the network
        /// does - splitting characters between reads.
        /// </summary>
        private sealed class TrickleStream(Byte[] bytes) : Stream
        {
            private readonly MemoryStream _inner = new(bytes);

            public override Boolean CanRead => true;
            public override Boolean CanSeek => false;
            public override Boolean CanWrite => false;
            public override Int64 Length => throw new NotSupportedException();
            public override Int64 Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override Int32 Read(Byte[] buffer, Int32 offset, Int32 count) => _inner.Read(buffer, offset, Math.Min(count, 7));
            public override Int64 Seek(Int64 offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(Int64 value) => throw new NotSupportedException();
            public override void Write(Byte[] buffer, Int32 offset, Int32 count) => throw new NotSupportedException();
        }

        private static ReadOnlyMemory<Char> Padded(String html)
        {
            // A slice that neither starts at the beginning of its array nor ends at its end.
            var chars = ("<b>" + html + "</b>").ToCharArray();
            return new ReadOnlyMemory<Char>(chars, 3, html.Length);
        }

        private static String Tokenize(TextSource source)
        {
            var sb = new StringBuilder();
            using var tokenizer = new HtmlTokenizer(source, HtmlEntityProvider.Resolver);
            tokenizer.Error += (_, error) => sb.Append("error ").Append(error.Code).Append(" @").Append(error.Position).Append('\n');

            while (true)
            {
                var token = tokenizer.Get();
                sb.Append(token.Type).Append(" @").Append(token.Position).Append(" [").Append(token.Data).Append(']');

                if (token is HtmlTagToken tag)
                {
                    sb.Append(tag.IsSelfClosing ? " /" : " ");

                    foreach (var attribute in tag.Attributes)
                    {
                        sb.Append(" @").Append(attribute.Position).Append(' ').Append(attribute.Name).Append("=[").Append(attribute.Value).Append(']');
                    }
                }

                sb.Append('\n');

                if (token.Type == HtmlTokenType.EndOfFile)
                {
                    return Escape(sb.ToString());
                }
            }
        }

        private static String Parse(Func<HtmlParser, IDocument> parse, HtmlParserOptions options = default)
        {
            var errors = new List<String>();
            var parser = new HtmlParser(options);
            parser.Error += (_, ev) => errors.Add(ev is HtmlErrorEvent error ? $"{error.Code} @{error.Position}" : ev.Type);
            var document = parse(parser);
            return Escape(document.ToHtml() + "\n" + String.Join("\n", errors));
        }

        // A comparison of strings may take U+FFFF and U+FFFD for equal - not of their escapes
        private static String Escape(String text)
        {
            var sb = new StringBuilder(text.Length);

            foreach (var c in text)
            {
                if (c < 128)
                {
                    sb.Append(c);
                }
                else
                {
                    sb.Append("\\u").Append(((Int32)c).ToString("x4"));
                }
            }

            return sb.ToString();
        }
    }
}
