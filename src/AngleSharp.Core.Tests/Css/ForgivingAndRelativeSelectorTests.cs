namespace AngleSharp.Core.Tests.Css
{
    using AngleSharp.Css;
    using AngleSharp.Css.Dom;
    using AngleSharp.Css.Parser;
    using AngleSharp.Dom;
    using NUnit.Framework;
    using System;
    using System.Linq;

    /// <summary>
    /// The forgiving lists of :is() and :where() and the relative selectors of :has(), checked
    /// against Selectors 4: a branch is valid or invalid as a whole, and a relative selector only
    /// reaches from its anchor.
    /// </summary>
    [TestFixture]
    public class ForgivingAndRelativeSelectorTests
    {
        private static String Ids(IDocument document, String selector) =>
            String.Join(",", document.QuerySelectorAll(selector).Select(m => m.Id));

        private static ISelector Parse(String selector) =>
            "".ToHtmlDocument().Context.GetService<ICssSelectorParser>().ParseSelector(selector);

        [TestCase(":is(div:bogus)", "")]
        [TestCase(":where(div:bogus)", "")]
        [TestCase(":is(div:bogus, p)", "p")]
        [TestCase(":is(p, :unknown(div))", "p")]
        [TestCase(":is(:unknown(div), p)", "p")]
        [TestCase(":is(:unknown(div, span), p)", "p")]
        [TestCase(":is(p, (div), span)", "p,s")]
        [TestCase(":is(p, [foo=bar)], span)", "p,s")]
        [TestCase(":is(div ::before, p)", "p")]
        public void ForgivingListDropsInvalidBranchesWhole(String selector, String expected)
        {
            var document = "<div id=d></div><p id=p></p><span id=s></span>".ToHtmlDocument();

            Assert.AreEqual(expected, Ids(document, selector));
        }

        [TestCase(":is(:unknown(div)")]
        [TestCase(":is(p, :unknown(div)")]
        [TestCase(":is(p, [a)")]
        public void UnbalancedForgivingListIsInvalid(String selector)
        {
            Assert.IsNull(Parse(selector));
        }

        [Test]
        public void InvalidBranchesAreLeftOutOfTheText()
        {
            Assert.AreEqual(":is(p, span)", Parse(":is(p, div:bogus, span)").Text);
        }

        [TestCase(":has( > a)", "parent")]
        [TestCase(":has(\n> a)", "parent")]
        [TestCase(":has(> a, > b)", "parent")]
        [TestCase(":has(> b, > a)", "parent")]
        [TestCase(":has(> i, > a)", "parent")]
        [TestCase(":has(+ div)", "parent")]
        [TestCase(":has(> i, + div)", "parent")]
        public void RelativeSelectorsKeepTheirCombinatorInEveryBranch(String selector, String expected)
        {
            var document = "<div id=grandparent><div id=parent><a></a><b></b></div><div id=after></div></div>".ToHtmlDocument();

            Assert.AreEqual(expected, Ids(document, "div" + selector));
        }

        [Test]
        public void HasWithoutLeadingCombinatorStaysBelowTheAnchor()
        {
            var document = "<span><div id=outside><p></p></div></span><div id=inside><span><p></p></span></div>".ToHtmlDocument();

            Assert.AreEqual("inside", Ids(document, "div:has(span p)"));
            Assert.AreEqual("inside", Ids(document, "div:has(span > p)"));
            Assert.AreEqual("inside", Ids(document, "div:has(i, span p)"));
        }

        [Test]
        public void CompoundNextToARelativeBranchStaysBelowTheAnchor()
        {
            var document = "<section><div id=first></div><p id=sibling></p></section>".ToHtmlDocument();

            // the p is next to the div, not in it
            Assert.AreEqual("", Ids(document, "div:has(p, + i)"));
            Assert.AreEqual("first", Ids(document, "div:has(i, + p)"));
        }

        [Test]
        public void AnchoringForMatchingChangesNeitherTextNorSpecificity()
        {
            var selector = Parse("div:has(span p)");

            Assert.AreEqual("div:has(span p)", selector.Text);
            Assert.AreEqual(new Priority(0, 0, 0, 3), selector.Specificity);
        }

        [Test]
        public void HasDropsAnInvalidBranch()
        {
            var document = "<div id=d><a></a></div>".ToHtmlDocument();

            Assert.AreEqual("d", Ids(document, "div:has(:bogus, a)"));
            Assert.IsNull(Parse(":has(a,)"));
        }

        [Test]
        public void ClosestTakesTheElementItIsCalledOnAsScope()
        {
            var document = "<div id=outer><div id=inner><p id=p></p></div></div>".ToHtmlDocument();
            var p = document.GetElementById("p");

            Assert.AreSame(p, p.Closest(":scope"));
            Assert.AreEqual("inner", p.Closest(":not(:scope)").Id);
        }

        [Test]
        public void ScopeInsideIsRefersToTheQueryScope()
        {
            var document = "<div id=outer><div id=inner><p id=p></p></div></div>".ToHtmlDocument();
            var outer = document.GetElementById("outer");

            Assert.AreEqual("inner", outer.QuerySelector(":is(:scope > div)")?.Id);
        }
    }
}
