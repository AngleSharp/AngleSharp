namespace AngleSharp.Core.Tests.Css
{
    using System;
    using System.Threading.Tasks;
    using AngleSharp.Css.Dom;
    using AngleSharp.Css.Parser;
    using AngleSharp.Dom;
    using NUnit.Framework;

    [TestFixture]
    public class CssSelectorParserTests
    {
        [Test]
        public void ParseSelector_WithSameText_ReusesCachedInstance()
        {
            var parser = new CssSelectorParser();

            var first = parser.ParseSelector("div > p");
            var second = parser.ParseSelector("div > p");

            Assert.NotNull(first);
            Assert.AreSame(first, second);
        }

        [Test]
        public void ParseSelector_WhenCacheCapacityExceeded_EvictsLeastRecentlyUsedSelector()
        {
            var parser = new CssSelectorParser();
            var first = parser.ParseSelector("div");

            Assert.NotNull(first);

            for (var i = 0; i < 300; i++)
            {
                var selector = parser.ParseSelector($"div:nth-child({i + 1})");
                Assert.NotNull(selector);
            }

            var second = parser.ParseSelector("div");

            Assert.NotNull(second);
            Assert.AreNotSame(first, second);
        }

        [TestCase(".foo\\:bar", "<p class='foo:bar'></p>")]
        [TestCase("#a\\31 b", "<p id='a1b'></p>")]
        [TestCase("#-x\\79", "<p id='-xy'></p>")]
        [TestCase("p\\.q", "<p.q></p.q>")]
        [TestCase(".-x\\79 z", "<p class='-xyz'></p>")]
        [TestCase("p:not(.a\\62 c)", "<p class='abc'></p><p></p>")]
        [TestCase("[da\\74 a-x]", "<p data-x></p>")]
        public void ParseSelector_WithEscapeAfterPlainPrefix_KeepsWholeName(String text, String html)
        {
            // Names are cut out of the selector text until an escape forces a copy, so the
            // part before the escape has to carry over into the copied name.
            var document = html.ToHtmlDocument();

            var selector = new CssSelectorParser().ParseSelector(text);

            Assert.NotNull(selector);
            Assert.AreEqual(1, document.QuerySelectorAll(text).Length);
        }

        [TestCase("div p", "div p")]
        [TestCase("div   >   p", "div>p")]
        [TestCase(" div > p", "div>p")]
        [TestCase("div >p ~ a", "div>p~a")]
        [TestCase("div\t+\np", "div+p")]
        [TestCase("div > + p", null)]
        [TestCase("div ~ > p", null)]
        [TestCase("div >> > p", "div>p")]
        [TestCase("div>>p", "div p")]
        public void ParseSelector_WithCombinatorsAndWhitespace_UsesSingleCombinator(String text, String expected)
        {
            // Whitespace around a combinator is insignificant, and so is ">>" (the descendant
            // combinator spelled out); two other combinators in a row are invalid
            var selector = new CssSelectorParser().ParseSelector(text);

            Assert.AreEqual(expected, selector?.Text);
        }

        [TestCase("p:NOT(.a)", ":not(.a)")]
        [TestCase("p:Is(.b)", ":is(.b)")]
        [TestCase("p:nth-CHILD(1)", ":nth-child(0n+1)")]
        public void ParseSelector_WithFunctionNameInOtherCase_IsStillKnown(String text, String part)
        {
            // Known function names come from a table matched exactly; any other spelling is
            // sliced from the text and still resolved case-insensitively.
            var document = "<p class='a'></p><p class='b'></p>".ToHtmlDocument();

            var selector = new CssSelectorParser().ParseSelector(text);

            Assert.NotNull(selector);
            Assert.AreEqual(1, document.QuerySelectorAll(text).Length);
            StringAssert.Contains(part, selector!.Text);
        }

        [TestCase(":not(.a, .b)")]
        [TestCase(":is(div, p).c")]
        [TestCase("li:has(:scope>a.c)")]
        [TestCase("body :has(.c):first-child")]
        [TestCase(":where(:is(nav, header) :not(.c)>a)")]
        [TestCase(":is(:not(.a), :where(.c>p))")]
        [TestCase(":host(.a)")]
        public void ParseSelector_WithFunctionalPseudoClass_SerializesArgument(String text)
        {
            // The text of a function is only built when first read, from its parsed argument
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector(text);

            Assert.NotNull(selector);
            Assert.AreEqual(text, selector!.Text);
            Assert.AreEqual(text, parser.ParseSelector(selector.Text)!.Text);
        }

        [Test]
        public void ParseSelector_WithHostPseudoClass_ReturnsSelector()
        {
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector(":host");

            Assert.NotNull(selector);
            Assert.AreEqual(":host", selector!.Text);
        }

        [Test]
        public void ParseSelector_WithHostContextFunction_ReturnsSelector()
        {
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector(":host-context(.card)");

            Assert.NotNull(selector);
            Assert.AreEqual(":host-context(.card)", selector!.Text);
        }

        [Test]
        public void ParseSelector_WithCaseInsensitiveAttributeValue_KeepsModifierInText()
        {
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector("[href$=\"B\" i]");

            Assert.NotNull(selector);
            Assert.AreEqual("[href$=\"B\" i]", selector!.Text);
        }

        [TestCase("=")]
        [TestCase("~=")]
        [TestCase("|=")]
        [TestCase("^=")]
        [TestCase("$=")]
        [TestCase("*=")]
        [TestCase("!=")]
        public void ParseSelector_WithCaseInsensitiveAttributeValue_SerializesToAnEquivalentSelector(String op)
        {
            // Text is what every consumer stores, compares and re-parses, so a modifier dropped
            // here silently turns a case-insensitive selector into a case-sensitive one.
            var text = $"[href{op}\"B\" i]";
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector(text);

            Assert.NotNull(selector);
            Assert.AreEqual(text, selector!.Text);
            Assert.AreEqual(text, parser.ParseSelector(selector.Text)!.Text);
        }

        [TestCase("type", "text")]
        [TestCase("align", "center")]
        public void ParseSelector_WithHtmlCaseInsensitiveAttribute_DoesNotAddAModifier(String name, String value)
        {
            // CSSOM appends the modifier only if the flag is present. These attributes compare
            // case-insensitively because HTML says so, not because a flag was written.
            var text = $"[{name}=\"{value}\"]";
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector(text);

            Assert.NotNull(selector);
            Assert.AreEqual(text, selector!.Text);
        }

        [TestCase("=")]
        [TestCase("~=")]
        [TestCase("|=")]
        [TestCase("^=")]
        [TestCase("$=")]
        [TestCase("*=")]
        [TestCase("!=")]
        public void ParseSelector_WithCaseSensitiveAttributeValue_KeepsModifierInText(String op)
        {
            var text = $"[align{op}\"center\" s]";

            var selector = new CssSelectorParser().ParseSelector(text);

            Assert.NotNull(selector);
            Assert.AreEqual(text, selector!.Text);
        }

        [Test]
        public void ParseSelector_WithCaseSensitiveAttributeValue_SerializedFormSelectsTheSame()
        {
            // align compares case-insensitively by default, so what the omitted "s" costs is
            // visible in what the serialized text selects.
            var document = "<div align=\"CENTER\"></div>".ToHtmlDocument();
            var text = "[align=\"center\" s]";

            var selector = new CssSelectorParser().ParseSelector(text);

            Assert.NotNull(selector);
            Assert.AreEqual(0, document.QuerySelectorAll(text).Length);
            Assert.AreEqual(0, document.QuerySelectorAll(selector!.Text).Length);
        }

        [Test]
        public void ParseSelector_WithCaseInsensitiveAttributeValue_SerializedFormSelectsTheSame()
        {
            var document = "<a href=\"X\"></a>".ToHtmlDocument();
            var text = "[href=\"x\" i]";

            var selector = new CssSelectorParser().ParseSelector(text);

            Assert.NotNull(selector);
            Assert.AreEqual(text, selector!.Text);
            Assert.AreEqual(1, document.QuerySelectorAll(text).Length);
            Assert.AreEqual(1, document.QuerySelectorAll(selector.Text).Length);
        }

        [Test]
        public void ParseSelector_WithOfClause_KeepsTheFilterInText()
        {
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector("li:nth-child(2 of .item)");

            Assert.NotNull(selector);
            Assert.AreEqual("li:nth-child(0n+2 of .item)", selector!.Text);
        }

        [TestCase("nth-child")]
        [TestCase("nth-last-child")]
        public void ParseSelector_WithOfClause_SerializesToAnEquivalentSelector(String name)
        {
            // The of-clause decides which siblings are counted at all, so losing it in Text
            // widens the selector and drops the inner selector out of the specificity with it.
            var text = $"li:{name}(2n+1 of .item)";

            var selector = new CssSelectorParser().ParseSelector(text);

            Assert.NotNull(selector);

            // A parser of its own: the one above caches by selector text and would answer a
            // re-parse of an unchanged serialization out of that cache.
            var reparsed = new CssSelectorParser().ParseSelector(selector!.Text);

            Assert.NotNull(reparsed);
            Assert.AreEqual(selector.Text, reparsed!.Text);
            Assert.AreEqual(selector.Specificity, reparsed.Specificity);
        }

        private static readonly String[] ReuseSelectors =
        [
            "div p.a",
            ":is(div, :not(p:has(> a)))",
            ":is(a, :not(b",
            "ul.toc > li.tocline2:nth-child(2n+1 of .x)",
            ":where(:is(nav, header) :not(.c) > a), p",
            "a[href",
            "li:has(+ p, ~ q)",
            ":not(:not(:not(",
            "h1 + h2 ~ h3, h4",
            "x:is()",
            "#title.c > *",
        ];

        [Test]
        public void ParseSelector_AfterInvalidSelectors_ParsesLikeAFreshParser()
        {
            // The parser reuses its constructors, so state an invalid input leaves behind
            // (an unclosed function, a pending compound) must not leak into the next one.
            var parser = new CssSelectorParser();

            for (var round = 0; round < 3; round++)
            {
                foreach (var text in ReuseSelectors)
                {
                    // A trailing space defeats the cache without changing the selector
                    var reused = parser.ParseSelector(text + new String(' ', round));
                    var fresh = new CssSelectorParser().ParseSelector(text);

                    Assert.AreEqual(fresh?.Text, reused?.Text, text);
                    Assert.AreEqual(fresh?.Specificity, reused?.Specificity, text);
                }
            }
        }

        [Test]
        public void ParseSelector_FromManyThreadsOnOneParser_ParsesEverySelector()
        {
            var parser = new CssSelectorParser();
            var texts = new String[2000];

            for (var i = 0; i < texts.Length; i++)
            {
                texts[i] = ReuseSelectors[i % ReuseSelectors.Length].Replace("div", "div.n" + i);
            }

            var results = new String[texts.Length];
            Parallel.For(0, texts.Length, i => results[i] = parser.ParseSelector(texts[i])?.Text);

            for (var i = 0; i < texts.Length; i++)
            {
                Assert.AreEqual(new CssSelectorParser().ParseSelector(texts[i])?.Text, results[i], texts[i]);
            }
        }

        [TestCase("a :is(b:has(c))", true)]
        [TestCase("a :not(:is(:has(c)))", true)]
        [TestCase("a :nth-child(2n of :has(c))", true)]
        [TestCase("a :is(b, c):hover", false)]
        [TestCase("a :not(.has):first-child", false)]
        [TestCase("a [title=':has(c)']", false)]
        public void ParseSelector_ComplexSelector_KnowsWhetherItContainsHas(String text, Boolean expected)
        {
            var selector = new CssSelectorParser().ParseSelector(text) as ComplexSelector;

            Assert.NotNull(selector);
            Assert.AreEqual(expected, selector!.ContainsHas);
        }

        [TestCase("div:has(:scope ~ p)")]
        [TestCase("div:has(:scope.x ~ p)")]
        [TestCase("div:has(:is(:scope) ~ p)")]
        [TestCase("div:has(:where(:scope.x) ~ p)")]
        [TestCase("div:has(:not(:not(:scope)) ~ p)")]
        public void ParseSelector_HasWithScopeInArgument_ReachesFollowingSiblings(String text)
        {
            // Only an argument that mentions :scope can reach outside the subtree of the anchor
            var document = "<div class=x></div><p></p>".ToHtmlDocument();

            Assert.AreEqual(1, document.QuerySelectorAll(text).Length);
        }

        [TestCase(":is(:scope) > p", "b")]
        [TestCase(":where(:scope, .other) > p", "b")]
        [TestCase(":not(:scope) > p", "c")]
        [TestCase(":is(:scope > p, .other)", "b")]
        public void QuerySelectorAll_WithScopeInsideFunction_UsesTheQueryScope(String text, String expected)
        {
            // Selectors 4: the argument of :is(), :where() and :not() has the same scoping root
            // as the selector it is in, not the document element.
            var document = "<div id=a><p id=b></p><section><p id=c></p></section></div>".ToHtmlDocument();
            var scope = document.GetElementById("a");

            var result = scope.QuerySelectorAll(text);

            Assert.AreEqual(expected, String.Join(",", System.Linq.Enumerable.Select(result, m => m.Id)));
        }

        [TestCase("p:not(:not(.a))", "a")]
        [TestCase("p:not(:not(.a, .b))", "a,b")]
        [TestCase("p:not(:not(:not(.a)))", "b,c")]
        [TestCase("p:not(.a, :not(.b))", "b")]
        [TestCase("div :not(:not(p.c))", "c")]
        public void QuerySelectorAll_WithNestedNot_MatchesLikeSelectors4(String text, String expected)
        {
            var document = "<div><p id=a class=a></p><p id=b class=b></p><p id=c class=c></p></div>".ToHtmlDocument();

            var result = document.QuerySelectorAll(text);

            Assert.AreEqual(expected, String.Join(",", System.Linq.Enumerable.Select(result, m => m.Id)));
        }

        [TestCase("p:not(:not(p))", ":not(:not(p))", 0, 0, 2)]
        [TestCase("p:not(:not(#a, .b))", ":not(:not(#a, .b))", 1, 0, 1)]
        public void ParseSelector_WithNestedNot_SerializesAndTakesMostSpecificArgument(String text, String part, Int32 ids, Int32 classes, Int32 tags)
        {
            var selector = new CssSelectorParser().ParseSelector(text);

            Assert.NotNull(selector);
            StringAssert.Contains(part, selector!.Text);
            Assert.AreEqual(new AngleSharp.Css.Priority((Byte)0, (Byte)ids, (Byte)classes, (Byte)tags), selector.Specificity);
        }

        [TestCase("p:not(::before)")]
        [TestCase("p:not(:not(::before))")]
        public void ParseSelector_WithPseudoElementInsideNot_IsInvalid(String text)
        {
            Assert.IsNull(new CssSelectorParser().ParseSelector(text));
        }
    }
}
