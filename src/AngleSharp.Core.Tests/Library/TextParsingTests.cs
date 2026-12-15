namespace AngleSharp.Core.Tests.Library
{
    using AngleSharp.Common;
    using AngleSharp.Html.Parser;
    using AngleSharp.Text;
    using NUnit.Framework;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    using System.Threading.Tasks;

    [TestFixture]
    public class TextParsingTests
    {
        [Test]
        public void TextSourceJustIteratesOverCharacters()
        {
            var str = "img\r\n{";
            var source = new TextSource(str);

            Assert.AreEqual(0, source.Index);

            var i = source.ReadCharacter();
            var m = source.ReadCharacter();
            var g = source.ReadCharacter();
            var carriageReturn = source.ReadCharacter();
            var newline = source.ReadCharacter();
            var openBracket = source.ReadCharacter();
            var eof = source.ReadCharacter();
            var stillEof = source.ReadCharacter();

            Assert.AreEqual('i', i);
            Assert.AreEqual('m', m);
            Assert.AreEqual('g', g);
            Assert.AreEqual('\r', carriageReturn);
            Assert.AreEqual('\n', newline);
            Assert.AreEqual('{', openBracket);
            Assert.AreEqual(Symbols.EndOfFile, eof);
            Assert.AreEqual(Symbols.EndOfFile, stillEof);
        }

        [Test]
        public void TokenizerTreatsCarriageReturnNewlineAsNewline()
        {
            var str = "img\r\n{";
            var source = new TextSource(str);
            var tokenizer = new ExampleTokenizer(source);

            var i = tokenizer.Next();
            var m = tokenizer.Next();
            var g = tokenizer.Next();
            var newline = tokenizer.Next();
            var previousG = tokenizer.Previous();
            var newlineAgain = tokenizer.Next();
            var openBracket = tokenizer.Next();
            var eof = tokenizer.Next();
            var stillEof = tokenizer.Next();

            Assert.AreEqual('i', i);
            Assert.AreEqual('m', m);
            Assert.AreEqual('g', g);
            Assert.AreEqual('\n', newline);
            Assert.AreEqual('g', previousG);
            Assert.AreEqual('\n', newlineAgain);
            Assert.AreEqual('{', openBracket);
            Assert.AreEqual(Symbols.EndOfFile, eof);
            Assert.AreEqual(Symbols.EndOfFile, stillEof);
        }

        private static IEnumerable<TestCaseData> AllTextSourceFactories()
        {
            yield return new TestCaseData(new Func<String, IReadOnlyTextSource>(s => new TextSource(s))).SetName("WritableTextSource");
            yield return new TestCaseData(new Func<String, IReadOnlyTextSource>(s => new ReadOnlyMemoryTextSource(s))).SetName("ReadOnlyMemoryTextSource_String");
            yield return new TestCaseData(new Func<String, IReadOnlyTextSource>(s =>
            {
                var chars = ("**" + s + "**").ToCharArray();
                return new ReadOnlyMemoryTextSource(new ReadOnlyMemory<Char>(chars, 2, s.Length));
            })).SetName("ReadOnlyMemoryTextSource_ArraySlice");
            yield return new TestCaseData(new Func<String, IReadOnlyTextSource>(s => new ReadOnlyByteTextSource(Encoding.UTF8.GetBytes(s)))).SetName("ReadOnlyByteTextSource");
            yield return new TestCaseData(new Func<String, IReadOnlyTextSource>(s => new StreamingTextSource(new MemoryStream(Encoding.UTF8.GetBytes(s))))).SetName("StreamingTextSource");
            yield return new TestCaseData(new Func<String, IReadOnlyTextSource>(s => new CharArrayTextSource(s.ToCharArray(), s.Length))).SetName("CharArrayTextSource");
            yield return new TestCaseData(new Func<String, IReadOnlyTextSource>(s => new StringTextSource(s))).SetName("StringTextSource");
        }

        [TestCaseSource(nameof(AllTextSourceFactories))]
        public void LiteralMaxCharIsReplacedOnSingleCharacterReadAndIndexer(Func<String, IReadOnlyTextSource> createSource)
        {
            const String input = "a\uFFFFb";
            using var source = createSource(input);

            Assert.AreEqual('a', source.ReadCharacter());
            Assert.AreEqual(Symbols.Replacement, source.ReadCharacter());
            Assert.AreEqual(Symbols.Replacement, source[1]);
            Assert.AreEqual('b', source.ReadCharacter());
            Assert.AreEqual(Symbols.EndOfFile, source.ReadCharacter());
            Assert.AreEqual(Symbols.EndOfFile, source.ReadCharacter());
        }

        [TestCaseSource(nameof(AllTextSourceFactories))]
        public void ReadCharactersReadsPastLiteralMaxCharWithoutTruncating(Func<String, IReadOnlyTextSource> createSource)
        {
            const String input = "a\uFFFFb";
            using var expectedSource = new TextSource(input);
            using var actualSource = createSource(input);

            var expected = expectedSource.ReadCharacters(input.Length);
            var actual = actualSource.ReadCharacters(input.Length);

            Assert.AreEqual(expected, actual);
            Assert.AreEqual(input.Length, actual.Length);
        }

        [TestCase("<p>hello\uFFFF</p><p>after</p>", TestName = "HtmlParsingWithLiteralMaxChar_BeforeLessThan")]
        [TestCase("<p>\uFFFFhello</p><p>after</p>", TestName = "HtmlParsingWithLiteralMaxChar_AtStartOfText")]
        [TestCase("<p>a\uFFFFb</p><p>after</p>", TestName = "HtmlParsingWithLiteralMaxChar_InMiddleOfText")]
        [TestCase("<div title=\"a\uFFFFb\" data-x='c\uFFFF'><p>after</p></div>", TestName = "HtmlParsingWithLiteralMaxChar_InAttributeValues")]
        [TestCase("<!--a\uFFFF--><p>after</p>", TestName = "HtmlParsingWithLiteralMaxChar_InComment")]
        [TestCase("<x\uFFFFy a\uFFFFb=\"1\"></x\uFFFFy><p>after</p>", TestName = "HtmlParsingWithLiteralMaxChar_InTagAndAttributeNames")]
        [TestCase("<script>var s=\"\uFFFF\";</script><style>.a{/*\uFFFF*/}</style><p>after</p>", TestName = "HtmlParsingWithLiteralMaxChar_InScriptAndStyle")]
        public async Task HtmlParsingWithLiteralMaxCharMatchesWritableTextSourceAcrossAllSources(String html)
        {
            var scriptingParser = new HtmlParser(new HtmlParserOptions { IsScripting = true });
            var parser = new HtmlParser();

            using var expectedDoc = scriptingParser.ParseDocument(html);
            var expected = expectedDoc.ToHtml();
            StringAssert.Contains("<p>after</p>", expected);

            // 1. ReadOnlyMemoryTextSource (default string path when IsScripting = false)
            using var fromString = parser.ParseDocument(html);
            Assert.AreEqual(expected, fromString.ToHtml(), "ReadOnlyMemoryTextSource (string)");

            // 2. ReadOnlyMemoryTextSource (ReadOnlyMemory<Char> slice)
            var padded = ("<b>" + html + "</b>").ToCharArray();
            using var fromMemory = parser.ParseDocument(new ReadOnlyMemory<Char>(padded, 3, html.Length));
            Assert.AreEqual(expected, fromMemory.ToHtml(), "ReadOnlyMemoryTextSource (memory slice)");

            // 3. ReadOnlyByteTextSource
            var utf8Bytes = Encoding.UTF8.GetBytes(html);
            using var fromBytes = parser.ParseDocument(utf8Bytes.AsMemory());
            Assert.AreEqual(expected, fromBytes.ToHtml(), "ReadOnlyByteTextSource");

            // 4. StreamingTextSource
            using var stream = new MemoryStream(utf8Bytes);
            using var fromStream = await parser.ParseDocumentAsync(stream, HtmlStreamSourceMode.Streaming, Encoding.UTF8);
            Assert.AreEqual(expected, fromStream.ToHtml(), "StreamingTextSource");

            // 5. CharArrayTextSource
            using var fromCharArray = parser.ParseDocument(html.ToCharArray(), html.Length);
            Assert.AreEqual(expected, fromCharArray.ToHtml(), "CharArrayTextSource");

            // 6. StringTextSource
            using var fromStringTextSource = parser.ParseDocument(new TextSource(new StringTextSource(html)));
            Assert.AreEqual(expected, fromStringTextSource.ToHtml(), "StringTextSource");
        }

        class ExampleTokenizer(TextSource source) : BaseTokenizer(source)
        {
            public Char Next() => GetNext();

            public Char Previous() => GetPrevious();
        }
    }
}
