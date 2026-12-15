namespace AngleSharp.Core.Tests.Css
{
    using AngleSharp.Css;
    using AngleSharp.Css.Dom;
    using AngleSharp.Css.Parser;
    using AngleSharp.Dom;
    using NUnit.Framework;
    using System;
    using System.Linq;

    [TestFixture]
    public class CssSelectorTests
    {
        private static IHtmlCollection<IElement> RunQuery(IDocument document, String query)
        {
            return document.QuerySelectorAll(query);
        }

        private static IHtmlCollection<IElement> RunQuery(String query)
        {
            var document = Assets.selectors.ToHtmlDocument();
            return RunQuery(document, query);
        }

        [Test]
        public void PseudoSelectorFirstChild()
        {
            Assert.AreEqual(7, RunQuery("*:first-child").Length);
            Assert.AreEqual(1, RunQuery("p:first-child").Length);
        }

        [Test]
        public void PseudoSelectorHostDoesNotMatchInDocumentQuery()
        {
            var document = "<div id='host'></div><div id='other'></div>".ToHtmlDocument();
            var host = document.QuerySelector("#host");

            host.AttachShadow(mode: ShadowRootMode.Open);

            var result = document.QuerySelectorAll(":host");

            Assert.AreEqual(0, result.Length);
        }

        [Test]
        public void PseudoSelectorHostMatchesWhenHostIsScope()
        {
            var document = "<div id='host'></div>".ToHtmlDocument();
            var host = document.QuerySelector("#host");
            var parser = new CssSelectorParser();

            host.AttachShadow(mode: ShadowRootMode.Open);

            var selector = parser.ParseSelector(":host");

            Assert.NotNull(selector);
            Assert.IsTrue(selector!.Match(host, host));
        }

        [Test]
        public void DeepCombinatorCrossesTheShadowBoundary()
        {
            var document = "<div id='host'></div><div id='other'></div>".ToHtmlDocument();
            var host = document.QuerySelector("#host");
            var shadowRoot = host.AttachShadow(mode: ShadowRootMode.Open);

            shadowRoot.InnerHtml = "<p id='inner'>text</p>";

            Assert.AreEqual(1, shadowRoot.QuerySelectorAll("#host >>> p").Length);
            Assert.AreEqual("inner", shadowRoot.QuerySelectorAll("#host >>> p")[0].GetAttribute("id"));
            Assert.AreEqual(0, shadowRoot.QuerySelectorAll("#other >>> p").Length);
        }

        [Test]
        public void StrangeDashSelector()
        {
            var source = @"<ul>
  <li id=""-a-b-c-"">The background of this list item should be green</li>
  <li>The background of this second list item should be also green</li>
</ul>";
            var doc = source.ToHtmlDocument();

            var selector = doc.QuerySelectorAll("#-a-b-c-");
            Assert.AreEqual(1, selector.Length);
        }

        [Test]
        public void PseudoSelectorLastChild()
        {
            Assert.AreEqual(7, RunQuery("*:last-child").Length);
            Assert.AreEqual(2, RunQuery("p:last-child").Length);
        }

        [Test]
        public void PseudoSelectorOnlyChild()
        {
            Assert.AreEqual(3, RunQuery("*:only-child").Length);
            Assert.AreEqual(1, RunQuery("p:only-child").Length);
        }

        [TestCase("a:is(:modal)")]
        [TestCase("a:is(:totally-bogus)")]
        [TestCase("a:matches(:modal)")]
        [TestCase("a:where(:modal)")]
        [TestCase(":is()")]
        [TestCase(":matches()")]
        [TestCase(":where()")]
        [TestCase("a:has(:modal)")]
        public void UnsupportedPseudoClassOrEmptyForgivingSelectorMatchesNothing(String selector)
        {
            var document = "<a>one</a><a>two</a><p>three</p>".ToHtmlDocument();
            var result = RunQuery(document, selector);

            Assert.AreEqual(0, result.Length);
        }

        [Test]
        public void EmptyHasSelectorIsInvalid()
        {
            var document = "<div></div>".ToHtmlDocument();

            Assert.Catch<DomException>(() => RunQuery(document, ":has()"));
        }

        [Test]
        public void PseudoSelectorEmpty()
        {
            var results = RunQuery("*:empty");
            Assert.AreEqual(2, results.Length);
            Assert.AreEqual("head", results[0].GetTagName());
            Assert.AreEqual("input", results[1].GetTagName());
        }

        [Test]
        public void NthChildNoPrefixWithDigit()
        {
            var result = RunQuery(":nth-child(2)");

            Assert.AreEqual(4, result.Length);
            Assert.AreEqual("body", result[0].GetTagName());
            Assert.AreEqual("p", result[1].GetTagName());
            Assert.AreEqual("span", result[2].GetTagName());
            Assert.AreEqual("p", result[3].GetTagName());
        }

        [TestCase("2n - 1")]
        [TestCase("2n + 1")]
        public void NthChildWithWhitespaceAroundOffsetSign(String formula)
        {
            var document = "<ul><li>1</li><li>2</li><li>3</li></ul>".ToHtmlDocument();
            var result = RunQuery(document, $"li:nth-child({formula})");

            Assert.AreEqual(2, result.Length);
        }

        [Test]
        public void NthChildWithOfSyntax()
        {
            var document = Assets.moreselectors.ToHtmlDocument();
            var highlightClassThatIsSecondChild = RunQuery(document, ".highlight:nth-child(2)");
            var secondChildThatHasHighlight = RunQuery(document, ":nth-child(2 of .highlight)");

            Assert.AreEqual(1, highlightClassThatIsSecondChild.Length);
            Assert.AreEqual(1, secondChildThatHasHighlight.Length);
            Assert.AreNotEqual(highlightClassThatIsSecondChild[0], secondChildThatHasHighlight[0]);
            Assert.AreEqual("li", secondChildThatHasHighlight[0].GetTagName());
            Assert.AreEqual("highlight", secondChildThatHasHighlight[0].ClassName);
        }

        [Test]
        public void NthChildStarPrefixWithDigit()
        {
            var result = RunQuery("*:nth-child(2)");

            Assert.AreEqual(4, result.Length);
            Assert.AreEqual("body", result[0].GetTagName());
            Assert.AreEqual("p", result[1].GetTagName());
            Assert.AreEqual("span", result[2].GetTagName());
            Assert.AreEqual("p", result[3].GetTagName());
        }

        [Test]
        public void NthChildElementPrefixWithDigit()
        {
            var result = RunQuery("p:nth-child(2)");

            Assert.AreEqual(2, result.Length);
            Assert.AreEqual("p", result[0].GetTagName());
            Assert.AreEqual("p", result[1].GetTagName());
        }

        [Test]
        public void NthLastChildNoPrefixWithDigit()
        {
            var result = RunQuery(":nth-last-child(2)");

            Assert.AreEqual(4, result.Length);
            Assert.AreEqual("head", result[0].GetTagName());
            Assert.AreEqual("div", result[1].GetTagName());
            Assert.AreEqual("span", result[2].GetTagName());
            Assert.AreEqual("div", result[3].GetTagName());
        }

        [Test]
        public void NthLastChildIdPrefixWithDigit()
        {
            var result = RunQuery("#myDiv :nth-last-child(2)");

            Assert.AreEqual(2, result.Length);
            Assert.AreEqual("div", result[0].GetTagName());
            Assert.AreEqual("span", result[1].GetTagName());
        }

        [Test]
        public void NthLastChildElementPrefixWithDigit()
        {
            var result = RunQuery("span:nth-last-child(3)");

            Assert.AreEqual(0, result.Length);
        }

        [Test]
        public void NthLastChildElementPrefixWithDigit2()
        {
            var result = RunQuery("span:nth-last-child(2)");

            Assert.AreEqual(1, result.Length);
            Assert.AreEqual("span", result[0].GetTagName());
        }

        [Test]
        public void MultipleSelectorsCommaSupportWithNoSpace()
        {
            var result = RunQuery("p.hiclass,a");

            Assert.AreEqual(3, result.Length);
            Assert.AreEqual("a", result[0].GetTagName());
            Assert.AreEqual("p", result[1].GetTagName());
        }

        [Test]
        public void MultipleSelectorsCommaSupportWithPostPendedSpace()
        {
            var result = RunQuery("p.hiclass, a");

            Assert.AreEqual(3, result.Length);
            Assert.AreEqual("a", result[0].GetTagName());
            Assert.AreEqual("p", result[1].GetTagName());
        }

        [Test]
        public void MultipleSelectorsCommaSupportWithPrepostpendedSpace()
        {
            var result = RunQuery("p.hiclass , a");

            Assert.AreEqual(3, result.Length);
            Assert.AreEqual("a", result[0].GetTagName());
            Assert.AreEqual("p", result[1].GetTagName());
        }

        [Test]
        public void MultipleSelectorsCommaSupportWithPrependedSpace()
        {
            var result = RunQuery("p.hiclass ,a");

            Assert.AreEqual(3, result.Length);
            Assert.AreEqual("a", result[0].GetTagName());
            Assert.AreEqual("p", result[1].GetTagName());
        }

        [Test]
        public void IdSelectorBasicSelector()
        {
            var result = RunQuery("#myDiv");

            Assert.AreEqual(1, result.Length);
            Assert.AreEqual("div", result[0].GetTagName());
        }

        [Test]
        public void IdSelectorWithElement()
        {
            var result = RunQuery("div#myDiv");

            Assert.AreEqual(1, result.Length);
            Assert.AreEqual("div", result[0].GetTagName());
        }

        [Test]
        public void IdSelectorWithExistingIdDescendant()
        {
            var result = RunQuery("#theBody #myDiv");

            Assert.AreEqual(1, result.Length);
            Assert.AreEqual("div", result[0].GetTagName());
        }

        [Test]
        public void IdSelectorWithNonExistantIdDescendant()
        {
            var result = RunQuery("#theBody #whatwhatwhat");

            Assert.AreEqual(0, result.Length);
        }

        [Test]
        public void IdSelectorWithNonExistantIdAncestor()
        {
            var result = RunQuery("#whatwhatwhat #someOtherDiv");

            Assert.AreEqual(0, result.Length);
        }

        [Test]
        public void IdSelectorAllDescendantsOfId()
        {
            var result = RunQuery("#myDiv *");

            Assert.AreEqual(5, result.Length);
            Assert.AreEqual("div", result[0].GetTagName());
            Assert.AreEqual("p", result[1].GetTagName());
        }

        [Test]
        public void IdSelectorChildId()
        {
            var result = RunQuery("#theBody>#myDiv");

            Assert.AreEqual(1, result.Length);
            Assert.AreEqual("div", result[0].GetTagName());
        }

        [Test]
        public void IdSelectorNotAChildId()
        {
            var result = RunQuery("#theBody>#someOtherDiv");

            Assert.AreEqual(0, result.Length);
        }

        [Test]
        public void IdSelectorAllChildrenOfId()
        {
            var result = RunQuery("#myDiv>*");

            Assert.AreEqual(2, result.Length);
            Assert.AreEqual("div", result[0].GetTagName());
            Assert.AreEqual("p", result[1].GetTagName());
        }

        [Test]
        public void IdSelectorAllChildrenofIdWithNoChildren()
        {
            var result = RunQuery("#someOtherDiv>*");

            Assert.AreEqual(0, result.Length);
        }

        [Test]
        public void ElementSelectorStar()
        {
            Assert.AreEqual(16, RunQuery("*").Length);
        }

        [Test]
        public void ElementSelectorSingleTagName()
        {
            Assert.AreEqual(1, RunQuery("body").Length);
            Assert.AreEqual("body", RunQuery("body")[0].GetTagName());
        }

        [Test]
        public void ElementSelectorSingleTagNameMatchingMultipleElements()
        {
            Assert.AreEqual(3, RunQuery("p").Length);
            Assert.AreEqual("p", RunQuery("p")[0].GetTagName());
            Assert.AreEqual("p", RunQuery("p")[1].GetTagName());
            Assert.AreEqual("p", RunQuery("p")[2].GetTagName());
        }

        [Test]
        public void ElementSelectorBasicNegativePrecedence()
        {
            Assert.AreEqual(0, RunQuery("head p").Length);
        }

        [Test]
        public void ElementSelectorBasicPositivePrecedenceTwoTags()
        {
            Assert.AreEqual(2, RunQuery("div p").Length);
        }

        [Test]
        public void ElementSelectorBasicPositivePrecedenceTwoTagsWithGrandchildDescendant()
        {
            Assert.AreEqual(2, RunQuery("div a").Length);
        }

        [Test]
        public void ElementSelectorBasicPositivePrecedenceThreeTags()
        {
            Assert.AreEqual(1, RunQuery("div p a").Length);
            Assert.AreEqual("a", RunQuery("div p a")[0].GetTagName());
        }

        [Test]
        public void ElementSelectorBasicPositivePrecedenceWithSameTags()
        {
            Assert.AreEqual(1, RunQuery("div div").Length);
        }

        [Test]
        public void ElementSelectorBasicPositivePrecedenceWithinForm()
        {
            Assert.AreEqual(1, RunQuery("form input").Length);
        }

        [Test]
        public void ClassSelectorBasic()
        {
            var result = RunQuery(".checkit");

            Assert.AreEqual(2, result.Length);
            Assert.AreEqual("div", result[0].GetTagName());
            Assert.AreEqual("div", result[1].GetTagName());
        }

        [Test]
        public void ClassSelectorChained()
        {
            var result = RunQuery(".omg.ohyeah");

            Assert.AreEqual(1, result.Length);
            Assert.AreEqual("p", result[0].GetTagName());
            Assert.AreEqual("eeeee", result[0].TextContent);
        }

        [Test]
        public void ClassSelectorWithElement()
        {
            var result = RunQuery("p.ohyeah");

            Assert.AreEqual(1, result.Length);
            Assert.AreEqual("p", result[0].GetTagName());
            Assert.AreEqual("eeeee", result[0].TextContent);
        }

        [Test]
        public void ClassSelectorParentClassSelector()
        {
            var result = RunQuery("div .ohyeah");

            Assert.AreEqual(1, result.Length);
            Assert.AreEqual("p", result[0].GetTagName());
            Assert.AreEqual("eeeee", result[0].TextContent);
        }

        [Test]
        public void ComplexSelectorChildWithPreAndPostSpace()
        {
            Assert.AreEqual(2, RunQuery("div > p").Length);
        }

        [Test]
        public void ComplexSelectorChildWithPostSpace()
        {
            Assert.AreEqual(2, RunQuery("div> p").Length);
        }

        [Test]
        public void ComplexSelectorChildWithPreSpace()
        {
            Assert.AreEqual(2, RunQuery("div >p").Length);
        }

        [Test]
        public void ComplexSelectorChildWithNoSpace()
        {
            Assert.AreEqual(2, RunQuery("div>p").Length);
        }

        [Test]
        public void ComplexSelectorChildWithClass()
        {
            Assert.AreEqual(1, RunQuery("div > p.ohyeah").Length);
        }

        [Test]
        public void ComplexSelectorAllChildren()
        {
            Assert.AreEqual(3, RunQuery("p > *").Length);
        }

        [Test]
        public void ComplexSelectorAllGrandChildren()
        {
            Assert.AreEqual(3, RunQuery("div > * > *").Length);
        }

        [Test]
        public void ComplexSelectorAdjacentWithPreAndPostSpace()
        {
            Assert.AreEqual(1, RunQuery("a + span").Length);
        }

        [Test]
        public void ComplexSelectorAdjacentWithPostSpace()
        {
            Assert.AreEqual(1, RunQuery("a+ span").Length);
        }

        [Test]
        public void ComplexSelectorAdjacentWithPreSpace()
        {
            Assert.AreEqual(1, RunQuery("a +span").Length);
        }

        [Test]
        public void ComplexSelectorAdjacentWithNoSpace()
        {
            Assert.AreEqual(1, RunQuery("a+span").Length);
        }

        [Test]
        public void ComplexSelectorCommaChildAndAdjacent()
        {
            Assert.AreEqual(3, RunQuery("a + span, div > p").Length);
        }

        [Test]
        public void ComplexSelectorGeneralSiblingCombinator()
        {
            var result = RunQuery("div ~ form");
            Assert.AreEqual(1, result.Length);
            Assert.AreEqual("form", result[0].GetTagName());
        }

        [Test]
        public void AttributeSelectorElementAttrExists()
        {
            var results = RunQuery("div[id]");

            Assert.AreEqual(2, results.Length);
            Assert.AreEqual("div", results[0].GetTagName());
            Assert.AreEqual("div", results[1].GetTagName());
        }

        [Test]
        public void AttributeSelectorElementAttrEqualsWithDoubleQuotes()
        {
            var results = RunQuery("div[id=\"someOtherDiv\"]");

            Assert.AreEqual(1, results.Length);
            Assert.AreEqual("div", results[0].GetTagName());
        }

        [Test]
        public void AttributeSelectorElementAttrSpaceSeparatedWithDoubleQuotes()
        {
            var results = RunQuery("p[class~=\"ohyeah\"]");

            Assert.AreEqual(1, results.Length);
            Assert.AreEqual("p", results[0].GetTagName());
            Assert.AreEqual("eeeee", results[0].TextContent);
        }

        [Test]
        public void AttributeSelectorElementAttrSpaceSeparatedWithEmptyValue()
        {
            Assert.AreEqual(0, RunQuery("p[class~='']").Length);
        }

        [Test]
        public void AttributeSelectorElementAttrHyphenSeparatedWithDoubleQuotes()
        {
            var results = RunQuery("span[class|=\"separated\"]");
            Assert.AreEqual(0, results.Length);
        }

        [Test]
        public void AttributeSelectorImplicitStarAttrExactWithDoubleQuotes()
        {
            var results = RunQuery("[class=\"checkit\"]");

            Assert.AreEqual(2, results.Length);
            Assert.AreEqual("div", results[0].GetTagName());
            Assert.AreEqual("woooeeeee", results[0].TextContent);
            Assert.AreEqual("div", results[1].GetTagName());
            Assert.AreEqual("woootooowe", results[1].TextContent);
        }

        [Test]
        public void AttributeSelectorStarAttrExactWithDoubleQuotes()
        {
            var results = RunQuery("*[class=\"checkit\"]");

            Assert.AreEqual(2, results.Length);
            Assert.AreEqual("div", results[0].GetTagName());
            Assert.AreEqual("woooeeeee", results[0].TextContent);
            Assert.AreEqual("div", results[1].GetTagName());
            Assert.AreEqual("woootooowe", results[1].TextContent);
        }

        [Test]
        public void AttributeSelectorStarAttrPrefix()
        {
            var results = RunQuery("*[class^=check]");

            Assert.AreEqual(2, results.Length);
            Assert.AreEqual("div", results[0].GetTagName());
            Assert.AreEqual("woooeeeee", results[0].TextContent);
            Assert.AreEqual("div", results[1].GetTagName());
            Assert.AreEqual("woootooowe", results[1].TextContent);
        }

        [Test]
        public void AttributeSelectorStarAttrPrefixWithEmptyValue()
        {
            Assert.AreEqual(0, RunQuery("*[class^='']").Length);
        }

        [Test]
        public void AttributeSelectorStarAttrSuffix()
        {
            var results = RunQuery("*[class$=it]");

            Assert.AreEqual(2, results.Length);
            Assert.AreEqual("div", results[0].GetTagName());
            Assert.AreEqual("woooeeeee", results[0].TextContent);
            Assert.AreEqual("div", results[1].GetTagName());
            Assert.AreEqual("woootooowe", results[1].TextContent);
        }

        [Test]
        public void AttributeSelectorStarAttrSuffixWithEmptyValue()
        {
            Assert.AreEqual(0, RunQuery("*[class$='']").Length);
        }

        [Test]
        public void AttributeSelectorStarAttrSubstring()
        {
            var results = RunQuery("*[class*=heck]");

            Assert.AreEqual(2, results.Length);
            Assert.AreEqual("div", results[0].GetTagName());
            Assert.AreEqual("woooeeeee", results[0].TextContent);
            Assert.AreEqual("div", results[1].GetTagName());
            Assert.AreEqual("woootooowe", results[1].TextContent);
        }

        [Test]
        public void AttributeSelectorStarAttrSubstringWithEmptyValue()
        {
            Assert.AreEqual(0, RunQuery("*[class*='']").Length);
        }

        [Test]
        public void AttributeSelectorElementAttrNotEqual()
        {
            var results = RunQuery("p[class!='hiclass']");
            Assert.AreEqual(2, results.Length);
            var value = results[0].GetAttribute("class");
            Assert.IsNull(value);
            Assert.AreEqual("eeeee", results[1].TextContent);
        }

        [Test]
        public void ScopeSelectorChild()
        {
            var source = @"<p>First paragraph</p><div><p>Hello in a paragraph</p></div>";

            var document = source.ToHtmlDocument();
            var selector = ":scope > p";
            var result = document.Body.Children[1].QuerySelectorAll(selector);
            Assert.AreEqual(1, result.Length);
            Assert.AreEqual(document.Body.ChildNodes[1].ChildNodes[0], result[0]);
        }

        [Test]
        public void HasSelectorSimple()
        {
            var source = @"<div><p>Hello in a paragraph</p></div>
<div>Hello again! (with no paragraph)</div>";

            var document = source.ToHtmlDocument();
            var selector = "div:has(p)";
            var result = document.QuerySelectorAll(selector);
            Assert.AreEqual(1, result.Length);
            Assert.AreEqual(document.Body.ChildNodes[0], result[0]);
        }

        [Test]
        public void HasSelectorChild()
        {
            var source = @"<div><div><p>Hello in a paragraph</p></div></div>";

            var document = source.ToHtmlDocument();
            var selector = "div:has(> p)";
            var result = document.QuerySelectorAll(selector);
            Assert.AreEqual(1, result.Length);
            Assert.AreEqual(document.Body.ChildNodes[0].ChildNodes[0], result[0]);
        }

        [Test]
        public void HasSelectorFollowing()
        {
            var source = @"<div><div><p>Hello in a paragraph</p><p>Another paragraph</p></div></div>";

            var document = source.ToHtmlDocument();
            var selector = "p:has(+ p)";
            var result = document.QuerySelectorAll(selector);
            Assert.AreEqual(1, result.Length);
            Assert.AreEqual(document.Body.ChildNodes[0].ChildNodes[0].ChildNodes[0], result[0]);
        }

        [Test]
        public void HasSelectorFollowingWithoutRelative()
        {
            var source = @"<div></div><div><p>Hello in a paragraph</p><p>Another paragraph</p></div>";

            var document = source.ToHtmlDocument();
            var selector = "div:has(p + p)";
            var result = document.QuerySelectorAll(selector);
            Assert.AreEqual(1, result.Length);
            Assert.AreEqual(document.Body.ChildNodes[1], result[0]);
        }

        [Test]
        public void HasSelectorNegated()
        {
            var source = @"<div><section id=first><div><h1></h1></div></section><section id=second></section><section><h5></h5></section></div>";

            var document = source.ToHtmlDocument();
            var selector = "section:not(:has(h1, h2, h3, h4, h5, h6))";
            var result = document.QuerySelectorAll(selector);
            Assert.AreEqual(1, result.Length);
            Assert.AreEqual("second", result[0].Id);
        }

        [Test]
        public void HasSelectorNegatedSwapped()
        {
            var source = @"<div><section id=first><div><h1></h1></div></section><section id=second></section><section><h5></h5></section></div>";

            var document = source.ToHtmlDocument();
            var selector = "section:has(:not(h1, h2, h3, h4, h5, h6))";
            var result = document.QuerySelectorAll(selector);
            Assert.AreEqual(1, result.Length);
            Assert.AreEqual("first", result[0].Id);
        }

        // Fixture and expectations from WPT css/selectors/has-basic.html.
        private const String HasBasicFixture = @"<main id=main>
  <div id=a class=ancestor>
    <div id=b class='parent ancestor'>
      <div id=c class='sibling descendant'>
        <div id=d class=descendant></div>
      </div>
      <div id=e class='target descendant'></div>
    </div>
    <div id=f class='parent ancestor'>
      <div id=g class='target descendant'></div>
    </div>
    <div id=h class='parent ancestor'>
      <div id=i class='target descendant'></div>
      <div id=j class='sibling descendant'>
        <div id=k class=descendant></div>
      </div>
    </div>
  </div>
</main>";

        [TestCase(":has(#a)", "")]
        [TestCase(":has(.ancestor)", "a")]
        [TestCase(":has(.target)", "a,b,f,h")]
        [TestCase(":has(.descendant)", "a,b,c,f,h,j")]
        [TestCase(".parent:has(.target)", "b,f,h")]
        [TestCase(":has(.sibling ~ .target)", "a,b")]
        [TestCase(".parent:has(.sibling ~ .target)", "b")]
        [TestCase(":has(:is(.target ~ .sibling .descendant))", "a,h,j")]
        [TestCase(".parent:has(:is(.target ~ .sibling .descendant))", "h")]
        [TestCase(".sibling:has(.descendant) ~ .target", "e")]
        [TestCase(":has(> .parent)", "a")]
        [TestCase(":has(> .target)", "b,f,h")]
        [TestCase(":has(> .parent > .target)", "a")]
        [TestCase(":has(> .parent .descendant)", "a")]
        [TestCase(":has(+ #h)", "f")]
        [TestCase(".parent:has(~ #h)", "b,f")]
        [TestCase(":has(~ .parent > .target)", "b,f")]
        [TestCase(":has(+ .target)", "c")]
        [TestCase(":has(+ .sibling > .descendant)", "i")]
        [TestCase(":has(:scope > .target)", "b,f,h")]
        [TestCase(".ancestor :has(> .descendant)", "b,c,f,h,j")]
        [TestCase(":has(.descendant).sibling", "c,j")]
        [TestCase(":has(> .target):has(+ .parent)", "b,f")]
        [TestCase("#a :has(.target) > .target", "e,g,i")]
        [TestCase(":not(:has(.descendant)).ancestor", "")]
        public void HasSelectorBasic(String selector, String expected)
        {
            var document = HasBasicFixture.ToHtmlDocument();
            var main = document.GetElementById("main");
            var result = main.QuerySelectorAll(selector);
            var ids = String.Join(",", result.Select(m => m.Id));
            Assert.AreEqual(expected, ids);
        }

        [TestCase("is")]
        [TestCase("matches")]
        public void MatchesWithTwoElements(string variant)
        {
            var source = @"<div><h1></h1></div><main><h1></h1></main><section><h1></h1></section><footer><h1></h1></footer>";

            var document = source.ToHtmlDocument();
            var selector = $":{variant}(div, section) > h1";
            var result = document.QuerySelectorAll(selector);
            Assert.AreEqual(2, result.Length);
            Assert.AreEqual("h1", result[0].GetTagName());
            Assert.AreEqual("h1", result[1].GetTagName());
            Assert.AreEqual("div", result[0].Parent.GetTagName());
            Assert.AreEqual("section", result[1].Parent.GetTagName());
        }

        [TestCase("is")]
        [TestCase("matches")]
        public void MatchesWithClasses(string variant)
        {
            var source = @"<span>1</span><span class=italic>2</span><span class=this>3</span><span>4</span><span class=that>5</span><span class=this>6</span>";

            var document = source.ToHtmlDocument();
            var selector = $"span:{variant}(.this, .that)";
            var result = document.QuerySelectorAll(selector);
            Assert.AreEqual(3, result.Length);
            Assert.AreEqual("span", result[0].GetTagName());
            Assert.AreEqual("span", result[1].GetTagName());
            Assert.AreEqual("span", result[2].GetTagName());
            Assert.AreEqual("this", result[0].ClassName);
            Assert.AreEqual("that", result[1].ClassName);
            Assert.AreEqual("this", result[2].ClassName);
            Assert.AreEqual("3", result[0].TextContent);
            Assert.AreEqual("5", result[1].TextContent);
            Assert.AreEqual("6", result[2].TextContent);
        }

        [TestCase("is")]
        [TestCase("matches")]
        public void MatchesDoubleElements(string variant)
        {
            var source = @"<div><h1></h1></div><article><h2></h2></article><section><h2></h2><article><h3></h3></article></section><aside><h3></h3><h3></h3></aside><nav><div><h4></h4></div></nav>";
            var selector = $@":{variant}(section, article, aside, nav) :{variant}(h1, h2, h3, h4, h5, h6)";
            var equivalent = @"section h1, section h2, section h3, section h4, section h5, section h6,
article h1, article h2, article h3, article h4, article h5, article h6,
aside h1, aside h2, aside h3, aside h4, aside h5, aside h6,
nav h1, nav h2, nav h3, nav h4, nav h5, nav h6";

            var document = source.ToHtmlDocument();
            var actual = document.QuerySelectorAll(selector);
            var expected = document.QuerySelectorAll(equivalent);
            Assert.AreEqual(6, actual.Length);
            Assert.AreEqual(expected.Length, actual.Length);

            for (int i = 0; i < 6; i++)
            {
                Assert.AreSame(expected[i], actual[i]);
            }
        }

        [Test]
        public void NthChildEvenWorking()
        {
            var source = @"<span>1</span><span class=italic>2</span><span class=this>3</span><span>4</span><span class=that>5</span><span class=this>6</span>";

            var document = source.ToHtmlDocument();
            var selector = "span:nth-child(even)";
            var result = document.QuerySelectorAll(selector);
            Assert.AreEqual(3, result.Length);
            Assert.AreEqual("span", result[0].GetTagName());
            Assert.AreEqual("span", result[1].GetTagName());
            Assert.AreEqual("span", result[2].GetTagName());
            Assert.AreEqual("italic", result[0].ClassName);
            // A missing class attribute reflects as the empty string, not null.
            Assert.AreEqual("", result[1].ClassName);
            Assert.AreEqual("this", result[2].ClassName);
            Assert.AreEqual("2", result[0].TextContent);
            Assert.AreEqual("4", result[1].TextContent);
            Assert.AreEqual("6", result[2].TextContent);
        }

        [Test]
        public void NthChildNegativeOffsetLargeSlopeWorking()
        {
            var source = @"<span>1</span><span class=italic>2</span><span class=this>3</span><span>4</span><span class=that>5</span><span class=this>6</span>";

            var document = source.ToHtmlDocument();
            var selector = "span:nth-child(10n-1) ";
            var result = document.QuerySelectorAll(selector);
            Assert.AreEqual(0, result.Length);
        }

        [Test]
        public void NthChildPositiveOffsetLargeSlopeWorking()
        {
            var source = @"<span>1</span><span class=italic>2</span><span class=this>3</span><span>4</span><span class=that>5</span><span class=this>6</span>";

            var document = source.ToHtmlDocument();
            var selector = "span:nth-child(10n+1) ";
            var result = document.QuerySelectorAll(selector);
            Assert.AreEqual(1, result.Length);
            Assert.AreEqual("span", result[0].GetTagName());
            // A missing class attribute reflects as the empty string, not null.
            Assert.AreEqual("", result[0].ClassName);
            Assert.AreEqual("1", result[0].TextContent);
        }

        [Test]
        public void NthChildInvalidSelector()
        {
            var source = @"<span>1</span><span class=italic>2</span><span class=this>3</span><span>4</span><span class=that>5</span><span class=this>6</span>";

            var document = source.ToHtmlDocument();
            var selector = "span:nth-child(10n+-1) ";

            Assert.Catch<DomException>(() => document.QuerySelectorAll(selector));
        }

        [Test]
        public void NthChildAllNegativeN()
        {
            var source = @"<span>1</span><span class=italic>2</span><span class=this>3</span><span>4</span><span class=that>5</span><span class=this>6</span>";

            var document = source.ToHtmlDocument();
            var selector = "*:nth-child(-n+3)";
            var result = document.QuerySelectorAll(selector);
            Assert.AreEqual(5, result.Length);
            Assert.AreEqual("head", result[0].GetTagName());
            Assert.AreEqual("body", result[1].GetTagName());
            Assert.AreEqual("span", result[2].GetTagName());
            Assert.AreEqual("span", result[3].GetTagName());
            Assert.AreEqual("span", result[4].GetTagName());
            Assert.AreEqual("1", result[2].TextContent);
            Assert.AreEqual("2", result[3].TextContent);
            Assert.AreEqual("3", result[4].TextContent);
        }

        [Test]
        public void NthChildOfSpanThis()
        {
            var source = @"<span>1</span><span class=italic>2</span><span class=this>3</span><span>4</span><span class=that>5</span><span class=this>6</span>";

            var document = source.ToHtmlDocument();
            var selector = "*:nth-child(-n+3 of span.this)";
            var result = document.QuerySelectorAll(selector);
            Assert.AreEqual(2, result.Length);
            Assert.AreEqual("span", result[0].GetTagName());
            Assert.AreEqual("this", result[0].ClassName);
            Assert.AreEqual("3", result[0].TextContent);

            Assert.AreEqual("span", result[1].GetTagName());
            Assert.AreEqual("this", result[1].ClassName);
            Assert.AreEqual("6", result[1].TextContent);
        }

        [Test]
        public void NthChildSpanThisApplied()
        {
            var source = @"<span>1</span><span class=italic>2</span><span class=this>3</span><span>4</span><span class=that>5</span><span class=this>6</span>";

            var document = source.ToHtmlDocument();
            var selector = "span.this:nth-child(-n+3)";
            var result = document.QuerySelectorAll(selector);
            Assert.AreEqual(1, result.Length);
            Assert.AreEqual("span", result[0].GetTagName());
            Assert.AreEqual("this", result[0].ClassName);
            Assert.AreEqual("3", result[0].TextContent);
        }

        [Test]
        public void FindDeepElement()
        {
            var count = 10000;
            var doc = String.Empty.ToHtmlDocument();

            var node = (IElement)doc.Body;
            for (var i = 0; i < count; i++)
            {
                var newNode = doc.CreateElement("div");
                node.AppendChild(newNode);
                node = newNode;
            }
            node.AppendChild(doc.CreateElement("a"));

            var result = doc.QuerySelector("a");
            Assert.NotNull(result);
        }

        [Test]
        public void FindDeepElements()
        {
            var count = 10000;
            var doc = String.Empty.ToHtmlDocument();

            var node = (IElement)doc.Body;
            for (var i = 0; i < count; i++)
            {
                var newNode = doc.CreateElement("div");
                node.AppendChild(newNode);
                node = newNode;
            }
            node.AppendChild(doc.CreateElement("a"));
            node.AppendChild(doc.CreateElement("a"));

            var result = doc.QuerySelectorAll("a");
            Assert.AreEqual(result.Length, 2);
        }

        public void EmptySelectorShouldThrow()
        {
            var source = @"";

            var document = source.ToHtmlDocument();
            var selector = String.Empty;

            Assert.Throws<DomException>(() => document.QuerySelectorAll(selector));
        }

        [Test]
        public void CaseInsensitiveSelector_Issue666()
        {
            var source = @"<span style='display: none'>foo</span>";

            var document = source.ToHtmlDocument();
            var hiddens = document.QuerySelectorAll("*[style*='display: none' i],*[style*='display:none' i]");

            Assert.AreEqual(1, hiddens.Length);
        }

        [Test]
        public void CaseInsensitiveSelector_WithUppercaseFlag_ShouldBeAccepted()
        {
            var source = @"<span style='display: none'>foo</span>";

            var document = source.ToHtmlDocument();
            var hiddens = document.QuerySelectorAll("*[style*='display: none' I]");

            Assert.AreEqual(1, hiddens.Length);
        }

        [Test]
        public void CaseSensitiveSelector_WithSFlag_ShouldOverrideDefaultInsensitiveTypeMatching()
        {
            var source = @"<input type='teXt'><input type='text'>";

            var document = source.ToHtmlDocument();
            var exact = document.QuerySelectorAll("input[type='text' s]");

            Assert.AreEqual(1, exact.Length);
            Assert.AreEqual("text", exact[0].GetAttribute("type"));
        }

        [Test]
        public void MaximumRecursionDepth_Issue763()
        {
            var depth = 10000;
            var open = String.Join("", Enumerable.Repeat("<div>", depth));
            var inner = String.Join("", Enumerable.Repeat("<a></a>", depth));
            var close = String.Join("", Enumerable.Repeat("</div", depth));
            var source = $"{open}{inner}{close}";
            var document = source.ToHtmlDocument();
            var result = document.All;
            Assert.AreEqual(2 * depth + 3, result.Length);
        }

        [Test]
        public void DivNthChildSelectorUseSelector_Issue835()
        {
            var html = @"<dd>
<span>
    <span>Sub1</span>
</span>
<div>First</div>
<div>
    <div>
        <a>Second</a>
    </div>
</div>
<div>Third</div>
<div>Fourth</div>
<div>
    <span>Fifth</span>
</div>
</dd>";
            var document = html.ToHtmlDocument();
            var link = document.Body.QuerySelector("dd:nth-child(1)>div:nth-child(3)>div:nth-child(1)>a");
            Assert.IsNotNull(link);
            Assert.AreEqual("Second", link.TextContent);
        }

        [Test]
        public void DivNthChildSelectorGetSelector_Issue835()
        {
            var html = @"<dd>
<span>
    <span>Sub1</span>
</span>
<div>First</div>
<div>
    <div>
        <a>Second</a>
    </div>
</div>
<div>Third</div>
<div>Fourth</div>
<div>
    <span>Fifth</span>
</div>
</dd>";
            var document = html.ToHtmlDocument();
            var link = document.Body.QuerySelector("dd:nth-child(1)>div:nth-child(3)>div:nth-child(1)>a");
            var selector = link.GetSelector();
            Assert.AreEqual("body>dd>div:nth-child(3)>div>a", selector);
        }

        [Test]
        public void AlwaysCaseInsensitiveInValueOfTypeAttribute_Issue864()
        {
            var html = @"<input type='teXt'>";
            var document = html.ToHtmlDocument();
            var input1 = document.Body.QuerySelector("input[type='text']");
            var input2 = document.Body.QuerySelector("input[type='TEXT']");
            Assert.IsNotNull(input1);
            Assert.IsNotNull(input2);
        }

        [Test]
        public void UsuallyCaseSensitiveInValueOfIdAttribute_Issue864()
        {
            var html = @"<input id='teXt'>";
            var document = html.ToHtmlDocument();
            var input1 = document.Body.QuerySelector("input[id='text']");
            var input2 = document.Body.QuerySelector("input[id='TEXT']");
            Assert.IsNull(input1);
            Assert.IsNull(input2);
        }

        [Test]
        public void GetSelector_Issue910_ShouldReturnUniqueSelectorsForDivAndSpanWithSameId()
        {
            var html = @"<dd>
                        <div id=""first"">First</div>
                        <div>
                            <div id=""second"">
                                <a>Second</a>
                            </div>
                        </div>
                        <span>
                            <span id=""second"">Sub1</span>
                        </span>
                        </dd>";
            var document = html.ToHtmlDocument();

            var bothMatchingElements = document.QuerySelectorAll("#second").ToList();
            Assert.AreEqual(bothMatchingElements?.Count(), 2);

            var div = bothMatchingElements[0];
            var span = bothMatchingElements[1];
            var divSelector = div.GetSelector();
            var spanSelector = span.GetSelector();

            Assert.AreNotEqual(spanSelector, divSelector);
            Assert.AreEqual("body>dd>div:nth-child(2)>div", divSelector);
            Assert.AreEqual("body>dd>span>span", spanSelector);
        }

        [Test]
        public void GetSelector_Issue909_DivNumericLeadingDigitIdSelector()
        {
            var html = @"<dd>
                        <span>
                            <span>Sub1</span>
                        </span>
                        <div id=""first"">First</div>
                        <div id=""2nd"">
                            <div>
                                <a>Second</a>
                            </div>
                        </div>
                        <div id=""3"">Third</div>
                        <div>Fourth</div>
                        <div>
                            <span>Fifth</span>
                        </div>
                        </dd>";
            var document = html.ToHtmlDocument();
            var linkParentDiv = document.QuerySelector("[id='2nd']"); //valid css selector
            var selector = linkParentDiv?.GetSelector();

            Assert.AreEqual("#\\32 nd", selector);
        }

        [Test]
        public void GetSelector_Issue909_DivNumericLeadingDigitIdChildSelector()
        {
            var html = @"<dd>
                        <span>
                            <span>Sub1</span>
                        </span>
                        <div id=""first"">First</div>
                        <div id=""2nd"">
                            <div>
                                <a>Second</a>
                            </div>
                        </div>
                        </dd>";
            var document = html.ToHtmlDocument();

            var link = document.QuerySelector("[id='2nd']>div>a");
            var selector = link?.GetSelector();

            Assert.AreEqual("#\\32 nd>div>a", selector);
        }

        [Test]
        public void GetSelector_Issue909_DivPlaintextIdTagSelector()
        {
            var html = @"<dd>
                        <span>
                            <span>Sub1</span>
                        </span>
                        <div id=""first"">First</div>
                        <div id=""2nd"">
                            <div>
                                <a>Second</a>
                            </div>
                        </div>
                        </dd>";
            var document = html.ToHtmlDocument();

            var div = document.QuerySelector("#first");
            var selector = div?.GetSelector();

            Assert.AreEqual("#first", selector);
        }

        [Test]
        public void GetSelector_Issue909_DivPlaintextIdAttributeSelector()
        {
            var html = @"<dd>
                        <span>
                            <span>Sub1</span>
                        </span>
                        <div id=""first"">First</div>
                        <div id=""2nd"">
                            <div>
                                <a>Second</a>
                            </div>
                        </div>
                        </dd>";
            var document = html.ToHtmlDocument();

            var div = document.QuerySelector("[id='first']");
            var selector = div?.GetSelector();

            Assert.AreEqual("#first", selector);
        }

        // The following characters have a special meaning in CSS: !, ", #, $, %, &, ', (, ), *, +, ,, -, ., /, :, ;, <, =, >, ?, @, [, \, ], ^, `, {, |, }, and ~.
        [Test] // mathiasbynens.be/notes/css-escapes
        public void GetSelector_Issue909_SomeCharactersNeedToBeEscaped()
        {
            var html = @"<dd>
                        <span id=""something"">
                            <span>Sub1</span>
                        </span>
                        <div id=""some!thing"">First</div>
                        <div id=""some+thing"">
                            <div>
                                <a>Second</a>
                            </div>
                        </div>
                        </dd>";
            var document = html.ToHtmlDocument();

            var invalidSelectorDiv = document.QuerySelector("#some+thing");
            var validSelectorDiv = document.QuerySelector("[id='some+thing']");

            Assert.Null(invalidSelectorDiv);
            Assert.NotNull(validSelectorDiv);
        }

        [Test]
        public void GetSelector_Issue909_SpecialCharacterDivIdSelector()
        {
            var html = @"<dd>
                        <span id=""something"">
                            <span>Sub1</span>
                        </span>
                        <div id=""some!thing"">First</div>
                        <div id=""some+thing"">
                            <div>
                                <a>Second</a>
                            </div>
                        </div>
                        </dd>";
            var document = html.ToHtmlDocument();

            var div = document.QuerySelector("[id='some+thing']");
            var selector = div?.GetSelector();

            Assert.AreEqual("#some\\+thing", selector);
        }

        [Test]
        public void GetSelector_Issue909_SpecialCharacterDivIdChildSelector()
        {
            var html = @"<dd>
                        <span id=""something"">
                            <span>Sub1</span>
                        </span>
                        <div id=""some!thing"">First</div>
                        <div id=""some+thing"">
                            <div>
                                <a>Second</a>
                            </div>
                        </div>
                        </dd>";
            var document = html.ToHtmlDocument();

            var link = document.QuerySelector(@"[id='some+thing']>div>a");
            var selector = link?.GetSelector();

            Assert.AreEqual("#some\\+thing>div>a", selector);
        }

        [Test]
        public void GetSelector_Issue909_SpecialCharacterDivIdExclaim()
        {
            var html = @"<dd>
                        <span id=""something"">
                            <span>Sub1</span>
                        </span>
                        <div id=""some!thing"">First</div>
                        <div id=""some+thing"">
                            <div>
                                <a>Second</a>
                            </div>
                        </div>
                        </dd>";
            var document = html.ToHtmlDocument();

            var div = document.QuerySelector(@"[id='some!thing']");
            var selector = div?.GetSelector();

            Assert.AreEqual("#some\\!thing", selector);
        }

        [Test]
        public void GetSelector_Issue909_SpecialCharacterDivIdNegativeNumber()
        {
            var html = @"<dd>
                        <span id=""something"">
                            <span>Sub1</span>
                        </span>
                        <div id=""1"">First</div>
                        <div id=""-1"">
                            <div>
                                <a>Second</a>
                            </div>
                        </div>
                        </dd>";
            var document = html.ToHtmlDocument();

            var div = document.QuerySelector(@"[id='-1']");
            var selector = div?.GetSelector();

            Assert.AreEqual("#-\\31 ", selector);
        }

        [Test]
        public void SelectorText_EscapeCssSpecialCharacters_ClassSelector()
        {
            var selectorText = @".\@\$\!\.\%";
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector(selectorText);

            Assert.IsInstanceOf<ClassSelector>(selector);
            Assert.NotNull(selector);
            Assert.AreEqual(selectorText, selector.Text);
        }

        [Test]
        public void SelectorText_EscapeCssSpecialCharacters_IdSelector()
        {
            var selectorText = @"#\@\$\!\.\%";
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector(selectorText);

            Assert.IsInstanceOf<IdSelector>(selector);
            Assert.NotNull(selector);
            Assert.AreEqual(selectorText, selector.Text);
        }

        [Test]
        public void SelectorText_EscapeCssSpecialCharacters_AttrAvailableSelector()
        {
            var selectorText = @"[\@\$\!\.\%]";
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector(selectorText);

            Assert.IsInstanceOf<AttrAvailableSelector>(selector);
            Assert.NotNull(selector);
            Assert.AreEqual(selectorText, selector.Text);
        }

        [Test]
        public void SelectorText_EscapeCssSpecialCharacters_AttrMatchSelector()
        {
            var selectorText = @"[\@\$\!\.\%=""some text""]";
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector(selectorText);

            Assert.IsInstanceOf<AttrMatchSelector>(selector);
            Assert.NotNull(selector);
            Assert.AreEqual(selectorText, selector.Text);
        }

        [Test]
        public void SelectorText_EscapeCssSpecialCharacters_AttrContainsSelector()
        {
            var selectorText = @"[\@\$\!\.\%*=""some text""]";
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector(selectorText);

            Assert.IsInstanceOf<AttrContainsSelector>(selector);
            Assert.NotNull(selector);
            Assert.AreEqual(selectorText, selector.Text);
        }

        [Test]
        public void SelectorText_EscapeCssSpecialCharacters_AttrInListSelector()
        {
            var selectorText = @"[\@\$\!\.\%~=""some text""]";
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector(selectorText);

            Assert.IsInstanceOf<AttrInListSelector>(selector);
            Assert.NotNull(selector);
            Assert.AreEqual(selectorText, selector.Text);
        }

        [Test]
        public void SelectorText_EscapeCssSpecialCharacters_NamespaceSelector()
        {
            var selectorText = @"\@\$\!\.\%|node";
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector(selectorText);

            Assert.IsInstanceOf<ComplexSelector>(selector);
            Assert.NotNull(selector);
            Assert.AreEqual(selectorText, selector.Text);
        }

        // https://drafts.csswg.org/css-syntax/#consume-escaped-code-point - a surrogate escape yields U+FFFD.
        [TestCase(@"\D800")]
        [TestCase(@"\DBFF")]
        [TestCase(@"\DC00")]
        [TestCase(@"\DFFF")]
        public void EscapedSurrogateCodePointBecomesReplacementCharacter(String escape)
        {
            var document = "<div class='\uFFFD'></div>".ToHtmlDocument();

            var result = document.QuerySelectorAll("." + escape + " ");

            Assert.AreEqual(1, result.Length);
        }

        [TestCase(@"\D7FF", '\uD7FF')]
        [TestCase(@"\E000", '\uE000')]
        public void EscapedCodePointNextToSurrogateRangeIsPreserved(String escape, Char expected)
        {
            var document = $"<div class='{expected}'></div>".ToHtmlDocument();

            var result = document.QuerySelectorAll("." + escape + " ");

            Assert.AreEqual(1, result.Length);
        }

        [TestCase("nth-child")]
        [TestCase("nth-last-child")]
        public void PseudoClassSpecificityExceptions_NthChild_ContributesSpecificity(String pseudoClass)
        {
            var selectorText = $@"foo:{pseudoClass}(even of .bar, #bar)";
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector(selectorText);

            var expected = new Priority(0, 1, 1, 1);

            Assert.AreEqual(expected, selector.Specificity);
        }

        [TestCase("nth-child")]
        [TestCase("nth-last-child")]
        public void PseudoClassSpecificityExceptions_EmptyNthChild_ContributesSingleClassSpecificity(String pseudoClass)
        {
            var selectorText = $@"foo:{pseudoClass}(even)";
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector(selectorText);

            var expected = new Priority(0, 0, 1, 1);

            Assert.AreEqual(expected, selector.Specificity);
        }

        [TestCase("has")]
        [TestCase("matches")]
        [TestCase("is")]
        [TestCase("not")]
        public void PseudoClassSpecificityExceptions_Matchers_ContributesSpecificity(String pseudoClass)
        {
            var selectorText = $@"foo:{pseudoClass}(.bar, #bar)";
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector(selectorText);

            var expected = new Priority(0, 1, 0, 1);

            Assert.AreEqual(expected, selector.Specificity);
        }

        [Test]
        public void PseudoClassSpecificityExceptions_Where_DoesNotContributeSpecificity()
        {
            var selectorText = $@"foo:where(.bar, #bar)";
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector(selectorText);

            var expected = new Priority(0, 0, 0, 1);

            Assert.AreEqual("foo:where(.bar, #bar)", selector.Text);
            Assert.AreEqual(expected, selector.Specificity);
        }

        [Test]
        public void PseudoClassFocusVisible_Issue1121()
        {
            var selectorText = $@"foo:focus-visible";
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector(selectorText);

            var expected = new Priority(0, 0, 1, 1);

            Assert.AreEqual("foo:focus-visible", selector.Text);
            Assert.AreEqual(expected, selector.Specificity);
        }

        [Test]
        public void PseudoClassFocusWithin_Issue1121()
        {
            var selectorText = $@"foo:focus-within";
            var parser = new CssSelectorParser();

            var selector = parser.ParseSelector(selectorText);

            var expected = new Priority(0, 0, 1, 1);

            Assert.AreEqual("foo:focus-within", selector.Text);
            Assert.AreEqual(expected, selector.Specificity);
        }

        [Test]
        public void ColumnCombinator_BasicTableSelection()
        {
            var html = @"<table>
                <tr>
                    <td id='cell-1-1'>A1</td>
                    <td id='cell-1-2'>B1</td>
                    <td id='cell-1-3'>C1</td>
                </tr>
                <tr>
                    <td id='cell-2-1'>A2</td>
                    <td id='cell-2-2'>B2</td>
                    <td id='cell-2-3'>C2</td>
                </tr>
                <tr>
                    <td id='cell-3-1'>A3</td>
                    <td id='cell-3-2'>B3</td>
                    <td id='cell-3-3'>C3</td>
                </tr>
            </table>";
            var document = html.ToHtmlDocument();

            var result = RunQuery(document, "td:nth-child(2) || td");
            Assert.AreEqual(3, result.Length);
            Assert.AreEqual("cell-1-2", result[0].GetAttribute("id"));
            Assert.AreEqual("cell-2-2", result[1].GetAttribute("id"));
            Assert.AreEqual("cell-3-2", result[2].GetAttribute("id"));
        }

        [Test]
        public void ColumnCombinator_FirstColumn()
        {
            var html = @"<table>
                <tr>
                    <td id='cell-1-1'>A1</td>
                    <td id='cell-1-2'>B1</td>
                </tr>
                <tr>
                    <td id='cell-2-1'>A2</td>
                    <td id='cell-2-2'>B2</td>
                </tr>
            </table>";
            var document = html.ToHtmlDocument();

            var result = RunQuery(document, "td:first-child || td");
            Assert.AreEqual(2, result.Length);
            Assert.AreEqual("cell-1-1", result[0].GetAttribute("id"));
            Assert.AreEqual("cell-2-1", result[1].GetAttribute("id"));
        }

        [Test]
        public void ColumnCombinator_LastColumn()
        {
            var html = @"<table>
                <tr>
                    <td id='cell-1-1'>A1</td>
                    <td id='cell-1-2'>B1</td>
                </tr>
                <tr>
                    <td id='cell-2-1'>A2</td>
                    <td id='cell-2-2'>B2</td>
                </tr>
            </table>";
            var document = html.ToHtmlDocument();

            var result = RunQuery(document, "td:last-child || td");
            Assert.AreEqual(2, result.Length);
            Assert.AreEqual("cell-1-2", result[0].GetAttribute("id"));
            Assert.AreEqual("cell-2-2", result[1].GetAttribute("id"));
        }

        [Test]
        public void ColumnCombinator_WithThead()
        {
            var html = @"<table>
                <thead>
                    <tr>
                        <th id='header-1'>Header 1</th>
                        <th id='header-2'>Header 2</th>
                    </tr>
                </thead>
                <tbody>
                    <tr>
                        <td id='cell-1-1'>A1</td>
                        <td id='cell-1-2'>B1</td>
                    </tr>
                    <tr>
                        <td id='cell-2-1'>A2</td>
                        <td id='cell-2-2'>B2</td>
                    </tr>
                </tbody>
            </table>";
            var document = html.ToHtmlDocument();

            var result = RunQuery(document, "th:nth-child(1) || td");
            Assert.AreEqual(2, result.Length);
            Assert.AreEqual("cell-1-1", result[0].GetAttribute("id"));
            Assert.AreEqual("cell-2-1", result[1].GetAttribute("id"));
        }

        [Test]
        public void ColumnCombinator_WithColspan()
        {
            var html = @"<table>
                <tr>
                    <td id='cell-1-1' colspan='2'>A1-B1</td>
                    <td id='cell-1-3'>C1</td>
                </tr>
                <tr>
                    <td id='cell-2-1'>A2</td>
                    <td id='cell-2-2'>B2</td>
                    <td id='cell-2-3'>C2</td>
                </tr>
            </table>";
            var document = html.ToHtmlDocument();

            var result = RunQuery(document, "td:nth-child(3) || td");
            Assert.AreEqual(2, result.Length);
            Assert.AreEqual("cell-1-3", result[0].GetAttribute("id"));
            Assert.AreEqual("cell-2-3", result[1].GetAttribute("id"));
        }

        [Test]
        public void ColumnCombinator_SelectingFromMiddleColumn()
        {
            var html = @"<table>
                <tr>
                    <td id='cell-1-1'>A1</td>
                    <td id='cell-1-2'>B1</td>
                    <td id='cell-1-3'>C1</td>
                    <td id='cell-1-4'>D1</td>
                </tr>
                <tr>
                    <td id='cell-2-1'>A2</td>
                    <td id='cell-2-2'>B2</td>
                    <td id='cell-2-3'>C2</td>
                    <td id='cell-2-4'>D2</td>
                </tr>
            </table>";
            var document = html.ToHtmlDocument();

            var result = RunQuery(document, "td:nth-child(3) || td");
            Assert.AreEqual(2, result.Length);
            Assert.AreEqual("cell-1-3", result[0].GetAttribute("id"));
            Assert.AreEqual("cell-2-3", result[1].GetAttribute("id"));
        }

        [Test]
        public void ColumnCombinator_EmptyResult()
        {
            var html = @"<table>
                <tr>
                    <td id='cell-1-1'>A1</td>
                    <td id='cell-1-2'>B1</td>
                </tr>
            </table>";
            var document = html.ToHtmlDocument();

            var result = RunQuery(document, "th || td");
            Assert.AreEqual(0, result.Length);
        }

        [Test]
        public void ColumnCombinator_MultipleTablesIsolated()
        {
            var html = @"<div>
                <table id='table-1'>
                    <tr>
                        <td id='t1-cell-1-1'>A1</td>
                        <td id='t1-cell-1-2'>B1</td>
                    </tr>
                </table>
                <table id='table-2'>
                    <tr>
                        <td id='t2-cell-1-1'>A1</td>
                        <td id='t2-cell-1-2'>B1</td>
                    </tr>
                    <tr>
                        <td id='t2-cell-2-1'>A2</td>
                        <td id='t2-cell-2-2'>B2</td>
                    </tr>
                </table>
            </div>";
            var document = html.ToHtmlDocument();

            var result = RunQuery(document, "td:nth-child(2) || td");
            // Should match cells from both tables
            Assert.GreaterOrEqual(result.Length, 2);
        }

        [Test]
        public void ContainsMatchesTextInASingleTextNode()
        {
            var document = "<p id='a'>Climbing Directory</p><p id='b'>Something else</p>".ToHtmlDocument();
            var result = RunQuery(document, "p:contains(Climbing Directory)");

            Assert.AreEqual(1, result.Length);
            Assert.AreEqual("a", result[0].Id);
        }

        [Test]
        public void ContainsMatchesTextSpanningChildElements()
        {
            // TextContent concatenates descendants, so the match has to be found even
            // though no single text node contains it.
            var document = "<p id='a'>Climb<b>ing</b> Directory</p>".ToHtmlDocument();
            var result = RunQuery(document, "p:contains(Climbing Directory)");

            Assert.AreEqual(1, result.Length);
            Assert.AreEqual("a", result[0].Id);
        }

        [Test]
        public void ContainsMatchesTextSpanningDeeplyNestedElements()
        {
            var document = "<div id='a'>A<span>B<em>C</em></span><i>D</i>E</div>".ToHtmlDocument();

            Assert.AreEqual(1, RunQuery(document, "div:contains(ABCDE)").Length);
            Assert.AreEqual(0, RunQuery(document, "div:contains(ABCED)").Length);
        }

        [Test]
        public void ContainsRestartsCorrectlyOnPartialMatch()
        {
            // A naive streaming matcher that resets on mismatch would miss the overlap.
            var document = "<p id='a'>aaab</p>".ToHtmlDocument();

            Assert.AreEqual(1, RunQuery(document, "p:contains(aab)").Length);
            Assert.AreEqual(0, RunQuery(document, "p:contains(aabb)").Length);
        }

        [Test]
        public void ContainsRestartsCorrectlyAcrossNodeBoundary()
        {
            var document = "<p id='a'>aa<b>a</b>b</p>".ToHtmlDocument();

            Assert.AreEqual(1, RunQuery(document, "p:contains(aaab)").Length);
            Assert.AreEqual(1, RunQuery(document, "p:contains(aab)").Length);
        }

        [Test]
        public void ContainsIsCaseSensitiveAndMatchesNothingWhenAbsent()
        {
            var document = "<p id='a'>Climbing Directory</p>".ToHtmlDocument();

            Assert.AreEqual(0, RunQuery(document, "p:contains(climbing)").Length);
            Assert.AreEqual(0, RunQuery(document, "p:contains(Nowhere)").Length);
        }

        [Test]
        public void QuerySelectorFindsSameElementAsQuerySelectorAllFirst()
        {
            var document = Assets.selectors.ToHtmlDocument();

            foreach (var query in new[] { "div", "div p", "div ~ p", "p:nth-child(2n+1)", "p:only-child", ".note", "#title" })
            {
                var all = document.QuerySelectorAll(query);
                var first = document.QuerySelector(query);

                if (all.Length == 0)
                {
                    Assert.IsNull(first, query);
                }
                else
                {
                    Assert.AreSame(all[0], first, query);
                }
            }
        }

        [TestCase("n-1", 5)]
        [TestCase("N-1", 5)]
        [TestCase("-n-1", 0)]
        [TestCase("n- 2", 5)]
        [TestCase("+n- 1", 5)]
        [TestCase("2n+ 1", 3)]
        [TestCase("2n- 1", 3)]
        [TestCase("-n+ 3", 3)]
        public void NthChildWithDashedNOrSignBeforeWhitespace(String formula, Int32 count)
        {
            var document = "<ul><li>1</li><li>2</li><li>3</li><li>4</li><li>5</li></ul>".ToHtmlDocument();
            var result = RunQuery(document, $"li:nth-child({formula})");

            Assert.AreEqual(count, result.Length);
        }

        [TestCase("td:nth-child(-n-2147483647)")]
        [TestCase("td:nth-last-child(-n-2147483647)")]
        [TestCase("td:nth-of-type(-n-2147483647)")]
        [TestCase("td:nth-last-of-type(-n-2147483647)")]
        [TestCase("td:nth-column(-n-2147483647)")]
        [TestCase("td:nth-last-column(-n-2147483647)")]
        [TestCase("td:nth-child(-n-2147483647 of td)")]
        [TestCase("td:nth-last-child(-n-2147483647 of td)")]
        [TestCase("td:nth-child(-2n-2147483647)")]
        [TestCase("td:nth-child(-1n-2147483648)")]
        [TestCase("td:nth-child(-2147483648)")]
        [TestCase("td:nth-child(2147483647)")]
        [TestCase("td:nth-child(2147483647n)")]
        [TestCase("td:nth-child(-2147483648n)")]
        [TestCase("td:nth-child(2n - 2147483647)")]
        [TestCase("td:nth-child(2n + 2147483647)")]
        [TestCase("td:nth-child(-n- 2147483647)")]
        [TestCase("td:nth-child(2147483647 of td)")]
        [TestCase("td:nth-child(-2147483647 of td)")]
        [TestCase("td:nth-child(2147483647n of td)")]
        [TestCase("td:nth-child(2147483648 of td)")]
        public void NthSelectorsWithOutOfBoundsValuesAreRejected(String query)
        {
            var parser = new CssSelectorParser();
            var document = "<table><tr><td>1</td><td>2</td></tr></table>".ToHtmlDocument();

            Assert.IsNull(parser.ParseSelector(query));

            var error = Assert.Throws<DomException>(() => document.QuerySelectorAll(query));
            Assert.AreEqual((Int32)DomError.Syntax, error.Code);
        }

        [Test]
        public void NthSelectorsEnforceMaxNthValueBoundary()
        {
            const Int32 limit = CssSelectorConstructor.MaxNthValue;
            const Int32 overLimit = limit + 1;
            var parser = new CssSelectorParser();
            var document = "<table><tr><td>1</td><td>2</td></tr></table>".ToHtmlDocument();

            Assert.AreEqual(0, RunQuery(document, $"td:nth-child({limit})").Length);
            Assert.AreEqual(0, RunQuery(document, $"td:nth-child(-{limit})").Length);
            Assert.AreEqual(1, RunQuery(document, $"td:nth-child({limit}n+1)").Length);
            Assert.AreEqual(1, RunQuery(document, $"td:nth-child(-{limit}n+1)").Length);
            Assert.AreEqual(0, RunQuery(document, $"td:nth-child(-n-{limit})").Length);
            Assert.AreEqual(2, RunQuery(document, $"td:nth-child(n-{limit})").Length);
            Assert.AreEqual(0, RunQuery(document, $"td:nth-child({limit} of td)").Length);

            var serialized = parser.ParseSelector($":nth-child(-{limit})");
            Assert.IsNotNull(serialized);
            Assert.AreEqual($":nth-child(0n-{limit})", serialized.Text);

            var reparsed = parser.ParseSelector(serialized.Text);
            Assert.IsNotNull(reparsed);
            Assert.AreEqual(serialized.Text, reparsed.Text);

            foreach (var invalid in new[]
            {
                $"td:nth-child({overLimit})",
                $"td:nth-child(-{overLimit})",
                $"td:nth-child({overLimit}n)",
                $"td:nth-child(-{overLimit}n)",
                $"td:nth-child(-n-{overLimit})",
                $"td:nth-child(n-{overLimit})",
                $"td:nth-child({overLimit} of td)",
                $"td:nth-child(-{overLimit} of td)",
                $"td:nth-child({overLimit}n of td)",
            })
            {
                Assert.IsNull(parser.ParseSelector(invalid), invalid);

                var error = Assert.Throws<DomException>(() => document.QuerySelectorAll(invalid), invalid);
                Assert.AreEqual((Int32)DomError.Syntax, error.Code, invalid);
            }
        }

        [Test]
        public void ForgivingIsAndWhereDiscardEntireInvalidComplexBranchAndRequireBalancedParens()
        {
            var document = "<div><p id=p1>x</p></div>".ToHtmlDocument();

            Assert.AreEqual(0, RunQuery(document, ":is(div:unknown)").Length);
            Assert.AreEqual(0, RunQuery(document, ":where(div:unknown)").Length);
            Assert.AreEqual(1, RunQuery(document, ":is(div:unknown, p)").Length);
            Assert.AreEqual("p1", RunQuery(document, ":is(div:unknown, p)")[0].Id);
            Assert.AreEqual(1, RunQuery(document, ":is(p, :unknown(div))").Length);
            Assert.AreEqual("p1", RunQuery(document, ":is(p, :unknown(div))")[0].Id);
            Assert.AreEqual(0, RunQuery(document, ":is(div:unknown(span))").Length);
            Assert.AreEqual(1, document.QuerySelector("div").QuerySelectorAll(":is(:not(div, span), p)").Length);

            var parser = new CssSelectorParser();
            Assert.IsNull(parser.ParseSelector(":is(:unknown(div)"));
            Assert.Throws<DomException>(() => RunQuery(document, ":is(:unknown(div)"));
        }

        [Test]
        public void HasSelectorHandlesLeadingWhitespaceCommaBranchesAndImplicitScope()
        {
            var doc1 = "<div><section><p></p></section></div>".ToHtmlDocument();
            Assert.AreEqual(0, RunQuery(doc1, "div:has( > p)").Length);
            Assert.AreEqual(1, RunQuery(doc1, "div:has( > section)").Length);

            var doc2 = "<div><span id=x></span><b></b></div>".ToHtmlDocument();
            Assert.AreEqual(0, RunQuery(doc2, "span:has(> a, > b)").Length);
            Assert.AreEqual(1, RunQuery(doc2, "span:has(> a, + b)").Length);
            Assert.AreEqual(0, RunQuery(doc2, "span:has(b, + a)").Length);

            var doc3 = "<span><div id=inner><p></p></div></span>".ToHtmlDocument();
            Assert.AreEqual(0, RunQuery(doc3, "div:has(span p)").Length);
            Assert.AreEqual(1, RunQuery(doc3, "span:has(div p)").Length);
        }

        [Test]
        public void ScopePropagatesInsideFunctionalSelectorsAndClosestUsesOriginAsScope()
        {
            var document = "<div id=d><p id=p></p></div>".ToHtmlDocument();
            var d = document.GetElementById("d");
            var p = document.GetElementById("p");

            var scoped = d.QuerySelectorAll(":is(:scope > p)");
            Assert.AreEqual(1, scoped.Length);
            Assert.AreSame(p, scoped[0]);

            Assert.AreEqual(1, d.QuerySelectorAll(":where(:scope > p)").Length);
            Assert.AreEqual(0, d.QuerySelectorAll(":not(:scope > p)").Length);

            Assert.IsNull(p.Closest("div:scope"));
            Assert.AreSame(p, p.Closest("p:scope"));
            Assert.AreSame(p, p.Closest(":is(:scope)"));
            Assert.IsNull(p.Closest(":is(div:scope)"));
            Assert.AreSame(d, p.Closest("div:has(> p)"));
        }
    }
}
