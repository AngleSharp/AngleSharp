namespace AngleSharp.Core.Tests.Library
{
    using AngleSharp.Dom;
    using AngleSharp.Html.Dom;
    using AngleSharp.Html.Parser;
    using AngleSharp.Io;
    using NUnit.Framework;
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    [TestFixture]
    public class DOMActionsTests
    {
        private static IDocument CreateEmpty(String url)
        {
            return BrowsingContext.New().OpenNewAsync(url).Result;
        }

        private static IDocument Create(String source)
        {
            return source.ToHtmlDocument();
        }

        [Test]
        public void ChangeImageSourceWithRelativeUrlResultsInUpdatedAbsoluteUrl()
        {
            var document = CreateEmpty("http://localhost");
            var img = document.CreateElement<IHtmlImageElement>();
            img.Source = "test.png";
            Assert.AreEqual("http://localhost/test.png", img.Source);
            var url = new Url(img.Source);
            Assert.AreEqual("test.png", url.Path);
        }

        [Test]
        public void ChangeImageSourceWithAbsoluteUrlResultsInUpdatedAbsoluteUrl()
        {
            var document = CreateEmpty("http://localhost");
            var img = document.CreateElement<IHtmlImageElement>();
            img.Source = "http://www.test.com/test.png";
            Assert.AreEqual("http://www.test.com/test.png", img.Source);
            var url = new Url(img.Source);
            Assert.AreEqual("test.png", url.Path);
        }

        [Test]
        public void ChangeVideoSourceResultsInUpdatedAbsoluteUrl()
        {
            var document = CreateEmpty("http://localhost");
            var video = document.CreateElement<IHtmlVideoElement>();
            video.Source = "test.mp4";
            Assert.AreEqual("http://localhost/test.mp4", video.Source);
            var url = new Url(video.Source);
            Assert.AreEqual("test.mp4", url.Path);
        }

        [Test]
        public void ChangeVideoPosterResultsInUpdatedAbsoluteUrl()
        {
            var document = CreateEmpty("http://localhost");
            var video = document.CreateElement<IHtmlVideoElement>();
            video.Poster = "test.jpg";
            Assert.AreEqual("http://localhost/test.jpg", video.Poster);
            var url = new Url(video.Poster);
            Assert.AreEqual("test.jpg", url.Path);
        }

        [Test]
        public void ChangeAudioSourceResultsInUpdatedAbsoluteUrl()
        {
            var document = CreateEmpty("http://localhost");
            var audio = document.CreateElement<IHtmlAudioElement>();
            audio.Source = "test.mp3";
            Assert.AreEqual("http://localhost/test.mp3", audio.Source);
            var url = new Url(audio.Source);
            Assert.AreEqual("test.mp3", url.Path);
        }

        [Test]
        public void AudioCurrentSourceFallsBackToFirstSourceElement()
        {
            var document = CreateEmpty("http://localhost");
            var audio = document.CreateElement<IHtmlAudioElement>();
            var emptySource = document.CreateElement<IHtmlSourceElement>();
            var secondSource = document.CreateElement<IHtmlSourceElement>();

            secondSource.Source = "fallback.mp3";

            audio.AppendChild(emptySource);
            audio.AppendChild(secondSource);

            Assert.AreEqual("http://localhost/fallback.mp3", audio.CurrentSource);
        }

        [Test]
        public void VideoCurrentSourcePrefersOwnSourceOverSourceElement()
        {
            var document = CreateEmpty("http://localhost");
            var video = document.CreateElement<IHtmlVideoElement>();
            var source = document.CreateElement<IHtmlSourceElement>();

            video.Source = "primary.mp4";
            source.Source = "fallback.mp4";
            video.AppendChild(source);

            Assert.AreEqual("http://localhost/primary.mp4", video.CurrentSource);
        }

        [Test]
        public void ChangeObjectSourceResultsInUpdatedAbsoluteUrl()
        {
            var document = CreateEmpty("http://localhost");
            var obj = document.CreateElement<IHtmlObjectElement>();
            obj.Source = "test.swv";
            Assert.AreEqual("http://localhost/test.swv", obj.Source);
            var url = new Url(obj.Source);
            Assert.AreEqual("test.swv", url.Path);
        }

        [Test]
        public void InputTypeImageShouldNotBePresentInTheFormElementsCollection()
        {
            var document = Create(@"<form id=""form"">
<input type=""image"">
</form>");
            Assert.AreEqual(0, document.Forms[0].Elements.Length);
        }

        [Test]
        public void DocumentFormsReturnsTheSameCollectionInstanceOnRepeatedAccess()
        {
            // IDocument.Forms is annotated [DomSameObject], so document.forms in script must
            // be reference-stable across reads.
            var document = Create(@"<form id=""form""></form>");
            Assert.AreSame(document.Forms, document.Forms);
        }

        [Test]
        public void NamedCollectionAccessPrefersIdMatchOverAnEarlierNameMatch()
        {
            var document = Create(@"<img name=""target""><img id=""target"">");
            var byName = document.Images[0];
            var byId = document.Images[1];

            Assert.AreNotSame(byName, byId);
            Assert.AreSame(byId, document.Images["target"]);
        }

        [Test]
        public void FormElementsShouldIncludeElementsWhoseNameStartsWithANumber()
        {
            var document = Create(@"<form id=""form"">
<input type=""image"">
</form>");
            var form = document.Forms[0];
            var two = document.CreateElement<IHtmlInputElement>();
            two.Name = "2";
            form.AppendChild(two);
            var othree = document.CreateElement<IHtmlInputElement>();
            othree.Name = "03";
            form.AppendChild(othree);
            Assert.IsNull(form.Elements["-1"]);
            Assert.AreEqual(two, form.Elements[0]);
            Assert.AreEqual(othree, form.Elements[1]);
            Assert.AreEqual(2, form.Elements.Length);
            Assert.AreEqual(two, form.Elements["2"]);
            Assert.AreEqual(othree, form.Elements["03"]);
            CollectionAssert.AreEqual(new IHtmlElement[] { two, othree }, form.Elements.ToArray());
            form.RemoveChild(two);
            form.RemoveChild(othree);
        }

        [Test]
        public void ReplaceSingleNodeWithNothing()
        {
            var document = Create("<span></span><em></em>");
            document.QuerySelector("span").Replace();
            Assert.AreEqual("<em></em>", document.Body.InnerHtml);
        }

        [Test]
        public void PassEmptyArrayToPrependNodes()
        {
            var document = String.Empty.ToHtmlDocument();
            Assert.AreEqual(0, document.Body.ChildElementCount);
            document.Body.Prepend();
            Assert.AreEqual(0, document.Body.ChildElementCount);
        }

        [Test]
        public void PassSingleElementWithPrependNodes()
        {
            var document = String.Empty.ToHtmlDocument();
            var newDiv = document.CreateElement<IHtmlDivElement>();
            Assert.AreEqual(0, document.Body.ChildElementCount);
            document.Body.Prepend(newDiv);
            Assert.AreEqual(1, document.Body.ChildElementCount);
            Assert.AreEqual("div", document.Body.Children[0].GetTagName());
        }

        [Test]
        public void PassTwoElementsWithPrependNodes()
        {
            var document = String.Empty.ToHtmlDocument();
            var newDiv = document.CreateElement<IHtmlDivElement>();
            var newAnchor = document.CreateElement<IHtmlAnchorElement>();
            Assert.AreEqual(0, document.Body.ChildElementCount);
            document.Body.Prepend(newDiv, newAnchor);
            Assert.AreEqual(2, document.Body.ChildElementCount);
            Assert.AreEqual("div", document.Body.Children[0].GetTagName());
            Assert.AreEqual("a", document.Body.Children[1].GetTagName());
        }

        [Test]
        public void PassTwoElementsWithPrependNodesToNonEmptyElement()
        {
            var document = Create("<span></span>");
            var newDiv = document.CreateElement<IHtmlDivElement>();
            var newAnchor = document.CreateElement<IHtmlAnchorElement>();
            Assert.AreEqual(1, document.Body.ChildElementCount);
            document.Body.Prepend(newDiv, newAnchor);
            Assert.AreEqual(3, document.Body.ChildElementCount);
            Assert.AreEqual("div", document.Body.Children[0].GetTagName());
            Assert.AreEqual("a", document.Body.Children[1].GetTagName());
            Assert.AreEqual("span", document.Body.Children[2].GetTagName());
        }

        [Test]
        public void PassEmptyArrayToAppendNodes()
        {
            var document = String.Empty.ToHtmlDocument();
            Assert.AreEqual(0, document.Body.ChildElementCount);
            document.Body.Append();
            Assert.AreEqual(0, document.Body.ChildElementCount);
        }

        [Test]
        public void PassSingleElementWithAppendNodes()
        {
            var document = String.Empty.ToHtmlDocument();
            var newDiv = document.CreateElement<IHtmlDivElement>();
            Assert.AreEqual(0, document.Body.ChildElementCount);
            document.Body.Append(newDiv);
            Assert.AreEqual(1, document.Body.ChildElementCount);
            Assert.AreEqual("div", document.Body.Children[0].GetTagName());
        }

        [Test]
        public void PassTwoElementsWithAppendNodes()
        {
            var document = String.Empty.ToHtmlDocument();
            var newDiv = document.CreateElement<IHtmlDivElement>();
            var newAnchor = document.CreateElement<IHtmlAnchorElement>();
            Assert.AreEqual(0, document.Body.ChildElementCount);
            document.Body.Append(newDiv, newAnchor);
            Assert.AreEqual(2, document.Body.ChildElementCount);
            Assert.AreEqual("div", document.Body.Children[0].GetTagName());
            Assert.AreEqual("a", document.Body.Children[1].GetTagName());
        }

        [Test]
        public void PassTwoElementsWithAppendNodesToNonEmptyElement()
        {
            var document = Create("<span></span>");
            var newDiv = document.CreateElement<IHtmlDivElement>();
            var newAnchor = document.CreateElement<IHtmlAnchorElement>();
            Assert.AreEqual(1, document.Body.ChildElementCount);
            document.Body.Append(newDiv, newAnchor);
            Assert.AreEqual(3, document.Body.ChildElementCount);
            Assert.AreEqual("span", document.Body.Children[0].GetTagName());
            Assert.AreEqual("div", document.Body.Children[1].GetTagName());
            Assert.AreEqual("a", document.Body.Children[2].GetTagName());
        }

        [Test]
        public void ParentReplacementByCloneWithChildrenExpectedToHaveAParent()
        {
            var document = Create(@"
<html>
<body>
    <div class='parent'>
        <div class='child'>
        </div>
    </div>
</body>
</html>
");
            var originalParent = document.QuerySelector(".parent");

            //clone the parent
            var clonedParent = originalParent.Clone();
            Assert.IsNull(clonedParent.Parent);

            //remove the original parent
            var grandparent = originalParent.Parent;
            originalParent.Remove();
            Assert.IsNull(originalParent.Parent);
            Assert.IsNotNull(grandparent);

            //replace the original parent with the cloned parent
            grandparent.AppendChild(clonedParent);
            //the clone itself has the correct parent
            Assert.AreEqual(grandparent, clonedParent.Parent);
            //Children on this one
            Assert.IsTrue(clonedParent.HasChildNodes);
            //all the children (and grandchildren) of the cloned element have no parent?
            var cloneElement = (IElement)clonedParent;
            Assert.IsNotNull(cloneElement.FirstChild.Parent);
        }

        [Test]
        public void ParentReplacementByCloneWithNoChildren()
        {
            var document = Create(@"
<html>
<body>
    <div class='parent'>
        <div class='child'>
        </div>
    </div>
</body>
</html>
");
            var originalParent = document.QuerySelector(".parent");

            //clone the parent
            var clonedParent = originalParent.Clone(false);
            Assert.IsNull(clonedParent.Parent);

            //remove the original parent
            var grandparent = originalParent.Parent;
            originalParent.Remove();
            Assert.IsNull(originalParent.Parent);
            Assert.IsNotNull(grandparent);

            //replace the original parent with the cloned parent
            grandparent.AppendChild(clonedParent);
            //the clone itself has the correct parent
            Assert.AreEqual(grandparent, clonedParent.Parent);
            //No children on this one
            Assert.IsFalse(clonedParent.HasChildNodes);
        }

        [Test]
        public void IsEqualNodesWithExactlyTheSameNodes()
        {
            var document = Create(@"
<html>
<body>
    <div class='parent'>
        <div class='child'>
        </div>
    </div>
</body>
</html>
");
            var divOne = document.QuerySelector(".parent");
            var divTwo = document.Body.FirstElementChild;
            var divThree = document.QuerySelectorAll("div")[0];

            Assert.AreEqual(divOne, divThree);
            Assert.AreEqual(divTwo, divThree);

            Assert.IsTrue(divOne.Equals(divTwo));
            Assert.IsTrue(divOne.Equals(divThree));
            Assert.IsTrue(divTwo.Equals(divThree));
        }

        [Test]
        public void IsEqualNodesWithClonedNode()
        {
            var document = Create(@"
<html>
<body>
    <div class='parent'>
        <div class='child'>
        </div>
    </div>
</body>
</html>
");
            var original = document.QuerySelector(".parent");
            var clone = original.Clone();

            Assert.AreNotSame(original, clone);
            Assert.IsTrue(original.Equals(clone));
            Assert.IsFalse(original.Equals(document.Body));
        }

        [Test]
        public void IsEqualNodesIgnoresBaseUrl()
        {
            // https://dom.spec.whatwg.org/#concept-node-equals compares no base URL
            var based = Create("<base href='http://example.com/a/'><div class='x'><span>y</span></div>");
            var plain = Create("<div class='x'><span>y</span></div>");
            var first = based.QuerySelector("div");
            var second = plain.QuerySelector("div");

            Assert.AreNotEqual(first.BaseUri, second.BaseUri);
            Assert.IsTrue(first.Equals(second));
            Assert.IsTrue(second.Equals(first));
        }

        [TestCase("<p>a</p>", "<p>b</p>")]
        [TestCase("<p><!--a--></p>", "<p><!--b--></p>")]
        [TestCase("<p>a</p>", "<p><!--a--></p>")]
        [TestCase("<p a='1'></p>", "<p a='2'></p>")]
        [TestCase("<p a='1'></p>", "<p b='1'></p>")]
        [TestCase("<p a='1'></p>", "<p a='1' b='1'></p>")]
        [TestCase("<p><i>a</i>b</p>", "<p><i>a</i>c</p>")]
        public void IsEqualNodesComparesWhatTheSpecCompares(String first, String second)
        {
            var one = Create(first).QuerySelector("p");
            var two = Create(second).QuerySelector("p");

            Assert.IsFalse(one.Equals(two));
            Assert.IsFalse(two.Equals(one));
        }

        [Test]
        public void IsEqualNodesIgnoresAttributeOrder()
        {
            var one = Create("<p a='1' b='2'>x</p>").QuerySelector("p");
            var two = Create("<p b='2' a='1'>x</p>").QuerySelector("p");

            Assert.IsTrue(one.Equals(two));
        }

        [Test]
        public void IsEqualNodesComparesElementPrefix()
        {
            var document = Create(String.Empty);
            var one = document.CreateElement("urn:x", "a:item");
            var two = document.CreateElement("urn:x", "b:item");

            Assert.IsFalse(one.Equals(two));
            Assert.IsTrue(one.Equals(document.CreateElement("urn:x", "a:item")));
        }

        [Test]
        public void IsEqualNodesComparesDoctypeIdentifiers()
        {
            var one = Create("<!DOCTYPE html PUBLIC '-//W3C//DTD HTML 4.01//EN'>").Doctype;
            var two = Create("<!DOCTYPE html PUBLIC '-//W3C//DTD HTML 4.0//EN'>").Doctype;
            var three = Create("<!DOCTYPE html PUBLIC '-//W3C//DTD HTML 4.01//EN'>").Doctype;

            Assert.IsFalse(one.Equals(two));
            Assert.IsTrue(one.Equals(three));
        }

        [Test]
        public void IsEqualNodesComparesProcessingInstructions()
        {
            var document = Create(String.Empty);
            var one = document.CreateProcessingInstruction("a", "x");

            Assert.IsTrue(one.Equals(document.CreateProcessingInstruction("a", "x")));
            Assert.IsFalse(one.Equals(document.CreateProcessingInstruction("b", "x")));
            Assert.IsFalse(one.Equals(document.CreateProcessingInstruction("a", "y")));
        }

        [Test]
        public void IsEqualAttributesComparesLocalNameNotPrefix()
        {
            var document = Create(String.Empty);
            var one = document.CreateElement("p");
            one.SetAttribute("a", "1");
            one.SetAttribute("b", "1");

            Assert.IsFalse(one.Attributes["a"].Equals(one.Attributes["b"]));
            Assert.IsTrue(one.Attributes["a"].Equals(((IElement)one.Clone()).Attributes["a"]));
        }

        [Test]
        public void ContainsWithChildNodes()
        {
            var document = Create(@"
<html>
<body>
    <div class='parent'>
        <div class='child'>
            <div class='grandchild'></div>
        </div>
    </div>
</body>
</html>
");
            var parent = document.QuerySelector(".parent");
            var child = document.QuerySelector(".child");
            var grandchild = document.QuerySelector(".grandchild");

            Assert.IsFalse(parent.Contains(document.Body));
            Assert.IsTrue(parent.Contains(parent));
            Assert.IsTrue(parent.Contains(child));
            Assert.IsTrue(parent.Contains(grandchild));
        }

        [Test]
        public void ReturnTextFromBody()
        {
            var test = "Some text";
            var html = String.Format(@"
<html>
<body>{0}</body></html>", test);
            var document = Create(html);
            Assert.AreEqual(test, document.Body.TextContent);
            Assert.AreEqual(test, document.Body.Text());
            Assert.AreEqual(test, document.Body.ChildNodes[0].TextContent);

            var text = document.Body.ChildNodes[0] as TextNode;
            Assert.IsNotNull(text);
            Assert.AreEqual(test, text.Data);
            Assert.AreEqual(test, text.Text);
        }

        [Test]
        public void ReturnConcatTextFromBody()
        {
            var test1 = "Some text";
            var test2 = "Other text";
            var test3 = "Another test";
            var test = String.Concat(test1, test2, test3);
            var html = @"
<html>
<body></body></html>";
            var document = Create(html);
            var text1 = document.CreateTextNode(test1);
            var text2 = document.CreateTextNode(test2);
            var text3 = document.CreateTextNode(test3);
            document.Body.Append(text1);
            document.Body.Append(text2);
            document.Body.Append(text3);
            Assert.AreEqual(test, document.Body.TextContent);
            Assert.AreEqual(test, document.Body.Text());
            Assert.AreEqual(test1, document.Body.ChildNodes[0].TextContent);

            Assert.AreEqual(test1, text1.Data);
            Assert.AreEqual(test, text1.Text);
            Assert.AreEqual(test2, text2.Data);
            Assert.AreEqual(test, text2.Text);
            Assert.AreEqual(test3, text3.Data);
            Assert.AreEqual(test, text3.Text);
        }

        [Test]
        public void GetRowsFromTable()
        {
            var document = Create("<table><tr></tr><tr></tr></table>");
            var table = document.QuerySelector("table") as IHtmlTableElement;

            Assert.IsNotNull(table);
            Assert.AreEqual(2, table.Rows.Length);
            Assert.AreEqual(0, table.Rows[0].Cells.Length);
            Assert.AreEqual(0, table.Rows[1].Cells.Length);
        }

        [Test]
        public void GetRowsFromTableWithNesting()
        {
            var html = @"<table id=first><tr></tr><tr><td><table id=second><tr></tr></table></td></tr></table>";
            var document = Create(html);
            var first = document.QuerySelector("#first") as IHtmlTableElement;
            var second = document.QuerySelector("#second") as IHtmlTableElement;

            Assert.IsNotNull(first);
            Assert.IsNotNull(second);

            Assert.AreEqual(2, first.Rows.Length);
            Assert.AreEqual(0, first.Rows[0].Cells.Length);
            Assert.AreEqual(1, first.Rows[1].Cells.Length);
            Assert.AreEqual(1, second.Rows.Length);
            Assert.AreEqual(0, second.Rows[0].Cells.Length);
        }

        [Test]
        public void PlainOutputElement()
        {
            var document = String.Empty.ToHtmlDocument();
            var output = document.CreateElement<IHtmlOutputElement>();
            Assert.AreEqual("output", output.Type);
            Assert.AreEqual("", output.TextContent);
            Assert.AreEqual("", output.Value);
            Assert.AreEqual("", output.DefaultValue);
        }

        [Test]
        public void OutputElementWithTextContent()
        {
            var document = String.Empty.ToHtmlDocument();
            var output = document.CreateElement<IHtmlOutputElement>();
            output.TextContent = "5";
            Assert.AreEqual("output", output.Type);
            Assert.AreEqual("5", output.TextContent);
            Assert.AreEqual("5", output.Value);
            Assert.AreEqual("5", output.DefaultValue);
        }

        [Test]
        public void OutputElementWithDefaultValueOverridesTextContent()
        {
            var document = String.Empty.ToHtmlDocument();
            var output = document.CreateElement<IHtmlOutputElement>();
            output.TextContent = "5";
            output.DefaultValue = "10";
            Assert.AreEqual("output", output.Type);
            Assert.AreEqual("10", output.TextContent);
            Assert.AreEqual("10", output.Value);
            Assert.AreEqual("10", output.DefaultValue);
        }

        [Test]
        public void OutputElementWithCustomValueOverridesDefaultValue()
        {
            var document = String.Empty.ToHtmlDocument();
            var output = document.CreateElement<IHtmlOutputElement>();
            output.TextContent = "5";
            output.DefaultValue = "10";
            output.Value = "20";
            Assert.AreEqual("output", output.Type);
            Assert.AreEqual("20", output.TextContent);
            Assert.AreEqual("20", output.Value);
            Assert.AreEqual("10", output.DefaultValue);
        }

        [Test]
        public void OutputElementWithCustomValueAndDefaultValue()
        {
            var document = String.Empty.ToHtmlDocument();
            var output = document.CreateElement<IHtmlOutputElement>();
            output.TextContent = "5";
            output.DefaultValue = "10";
            output.Value = "20";
            output.DefaultValue = "15";
            Assert.AreEqual("output", output.Type);
            Assert.AreEqual("20", output.TextContent);
            Assert.AreEqual("20", output.Value);
            Assert.AreEqual("15", output.DefaultValue);
        }

        [Test]
        public void OptionWithId()
        {
            var document = Create(@"<select>
  <option id=op1>A</option>
  <option name=op2>B</option>
  <option id=op3 name=op4>C</option>
  <option id=>D</option>
  <option name=>D</option>
</select>");
            var select = document.QuerySelector("select") as IHtmlSelectElement;
            Assert.AreEqual(select.Options[0], select.Options["op1"]);
        }

        [Test]
        public void OptionWithName()
        {
            var document = Create(@"<select>
  <option id=op1>A</option>
  <option name=op2>B</option>
  <option id=op3 name=op4>C</option>
  <option id=>D</option>
  <option name=>D</option>
</select>");
            var select = document.QuerySelector("select") as IHtmlSelectElement;
            Assert.AreEqual(select.Options[1], select.Options["op2"]);
        }

        [Test]
        public void OptionWithNameAndId()
        {
            var document = Create(@"<select>
  <option id=op1>A</option>
  <option name=op2>B</option>
  <option id=op3 name=op4>C</option>
  <option id=>D</option>
  <option name=>D</option>
</select>");
            var select = document.QuerySelector("select") as IHtmlSelectElement;
            Assert.AreEqual(select.Options[2], select.Options["op3"]);
            Assert.AreEqual(select.Options[2], select.Options["op4"]);
        }

        [Test]
        public void OptionEmptyStringName()
        {
            var document = Create(@"<select>
  <option id=op1>A</option>
  <option name=op2>B</option>
  <option id=op3 name=op4>C</option>
  <option id=>D</option>
  <option name=>D</option>
</select>");
            var select = document.QuerySelector("select") as IHtmlSelectElement;
            Assert.AreEqual(null, select.Options[""]);
        }

        [Test]
        public void SelectRemoveOptionShouldWork()
        {
            var document = String.Empty.ToHtmlDocument();
            var div = document.CreateElement<IHtmlDivElement>();
            var select = document.CreateElement<IHtmlSelectElement>();
            div.AppendChild(select);
            Assert.AreEqual(div, select.Parent);
            var options = new IHtmlOptionElement[3];

            for (int i = 0; i < options.Length; i++)
            {
                options[i] = document.CreateElement<IHtmlOptionElement>();
                options[i].TextContent = i.ToString();
                select.AppendChild(options[i]);
            }

            select.RemoveOptionAt(-1);
            CollectionAssert.AreEqual(options, select.Options);

            select.RemoveOptionAt(3);
            CollectionAssert.AreEqual(options, select.Options);

            select.RemoveOptionAt(0);
            CollectionAssert.AreEqual(new[] { options[1], options[2] }, select.Options);
        }

        [Test]
        public void SelectOptionsRemoveOptionShouldWork()
        {
            var document = String.Empty.ToHtmlDocument();
            var div = document.CreateElement<IHtmlDivElement>();
            var select = document.CreateElement<IHtmlSelectElement>();
            div.AppendChild(select);
            Assert.AreEqual(div, select.Parent);
            var options = new IHtmlOptionElement[3];

            for (int i = 0; i < options.Length; i++)
            {
                options[i] = document.CreateElement<IHtmlOptionElement>();
                options[i].TextContent = i.ToString();
                select.AppendChild(options[i]);
            }

            select.Options.Remove(-1);
            CollectionAssert.AreEqual(options, select.Options);

            select.Options.Remove(3);
            CollectionAssert.AreEqual(options, select.Options);

            select.Options.Remove(0);
            CollectionAssert.AreEqual(new[] { options[1], options[2] }, select.Options);
        }

        [Test]
        public void RemoveShouldWorkOnSelectElements()
        {
            var document = String.Empty.ToHtmlDocument();
            var div = document.CreateElement<IHtmlDivElement>();
            var select = document.CreateElement<IHtmlSelectElement>();
            div.AppendChild(select);
            Assert.AreEqual(div, select.Parent);
            Assert.AreEqual(select, div.FirstChild);
            select.Remove();
            Assert.AreEqual(null, select.Parent);
            Assert.AreEqual(null, div.FirstChild);
        }

        [Test]
        public void HtmlTagShouldBeEqualToNodeNameAndUppercase()
        {
            var document = String.Empty.ToHtmlDocument();
            var div = document.CreateElement("div");
            Assert.AreEqual("div", div.LocalName);
            Assert.IsNull(div.Prefix);
            Assert.AreEqual("DIV", div.NodeName);
            Assert.AreEqual("DIV", div.TagName);
            Assert.AreEqual(NamespaceNames.HtmlUri, div.NamespaceUri);
        }

        [Test]
        public void XmlTagShouldBeEqualToNodeNameAndPreserveCase()
        {
            var document = String.Empty.ToHtmlDocument();
            var myTag = document.CreateElement(NamespaceNames.XmlUri, "xml:myTag");
            Assert.AreEqual("myTag", myTag.LocalName);
            Assert.AreEqual("xml", myTag.Prefix);
            Assert.AreEqual("xml:myTag", myTag.NodeName);
            Assert.AreEqual("xml:myTag", myTag.TagName);
            Assert.AreEqual(NamespaceNames.XmlUri, myTag.NamespaceUri);
        }

        [Test]
        public void SvgTagShouldBeEqualToNodeNameAndLowercase()
        {
            var document = String.Empty.ToHtmlDocument();
            var title = document.CreateElement(NamespaceNames.SvgUri, "title");
            Assert.AreEqual("title", title.LocalName);
            Assert.IsNull(title.Prefix);
            Assert.AreEqual("title", title.NodeName);
            Assert.AreEqual("title", title.TagName);
            Assert.AreEqual(NamespaceNames.SvgUri, title.NamespaceUri);
        }

        [Test]
        public void MathMlTagShouldBeEqualToNodeNameAndLowercase()
        {
            var document = String.Empty.ToHtmlDocument();
            var mi = document.CreateElement(NamespaceNames.MathMlUri, "mi");
            Assert.AreEqual("mi", mi.LocalName);
            Assert.IsNull(mi.Prefix);
            Assert.AreEqual("mi", mi.NodeName);
            Assert.AreEqual("mi", mi.TagName);
            Assert.AreEqual(NamespaceNames.MathMlUri, mi.NamespaceUri);
        }

        [Test]
        public void CustomTagShouldBeEqualToNodeNameAndPreserveCase()
        {
            var document = String.Empty.ToHtmlDocument();
            var element = document.CreateElement("", "fooBar");
            Assert.AreEqual("fooBar", element.LocalName);
            Assert.IsNull(element.Prefix);
            Assert.AreEqual("fooBar", element.NodeName);
            Assert.AreEqual("fooBar", element.TagName);
            Assert.IsNull(element.NamespaceUri);
        }

        [Test]
        public void TheTypeAttributeMustReturnFieldset()
        {
            var source = (@"<form name=fm1>
  <fieldset id=fs_outer>
  <legend><input type=""checkbox"" name=""cb""></legend>
  <input type=text name=""txt"" id=""ctl1"">
  <button id=""ctl2"" name=""btn"">BUTTON</button>
    <fieldset id=fs_inner>
      <input type=text name=""txt_inner"">
      <progress name=""pg"" value=""0.5""></progress>
    </fieldset>
  </fieldset>
</form>");
            var document = source.ToHtmlDocument();
            var fm1 = document.Forms["fm1"];
            var fs_outer = document.GetElementById("fs_outer") as IHtmlFieldSetElement;
            var children_outer = fs_outer.Elements;
            Assert.AreEqual("fieldset", fs_outer.Type);
        }

        [Test]
        public void TheFormAttributeMustReturnTheFieldsetsFormOwner()
        {
            var source = (@"<form name=fm1>
  <fieldset id=fs_outer>
  <legend><input type=""checkbox"" name=""cb""></legend>
  <input type=text name=""txt"" id=""ctl1"">
  <button id=""ctl2"" name=""btn"">BUTTON</button>
    <fieldset id=fs_inner>
      <input type=text name=""txt_inner"">
      <progress name=""pg"" value=""0.5""></progress>
    </fieldset>
  </fieldset>
</form>");
            var document = source.ToHtmlDocument();
            var fm1 = document.Forms["fm1"];
            var fs_outer = document.GetElementById("fs_outer") as IHtmlFieldSetElement;
            var children_outer = fs_outer.Elements;
            Assert.AreEqual(fm1, fs_outer.Form);
        }

        [Test]
        public void TheElementsMustReturnAnHtmlFormControlsCollectionObject()
        {
            var source = (@"<form name=fm1>
  <fieldset id=fs_outer>
  <legend><input type=""checkbox"" name=""cb""></legend>
  <input type=text name=""txt"" id=""ctl1"">
  <button id=""ctl2"" name=""btn"">BUTTON</button>
    <fieldset id=fs_inner>
      <input type=text name=""txt_inner"">
      <progress name=""pg"" value=""0.5""></progress>
    </fieldset>
  </fieldset>
</form>");
            var document = source.ToHtmlDocument();
            var fm1 = document.Forms["fm1"];
            var fs_outer = document.GetElementById("fs_outer") as IHtmlFieldSetElement;
            var children_outer = fs_outer.Elements;
            Assert.IsInstanceOf<IHtmlFormControlsCollection>(children_outer);
            Assert.IsNotNull(children_outer);
        }

        [Test]
        public void TheControlsMustRootAtTheFieldsetElement()
        {
            var source = (@"<form name=fm1>
  <fieldset id=fs_outer>
  <legend><input type=""checkbox"" name=""cb""></legend>
  <input type=text name=""txt"" id=""ctl1"">
  <button id=""ctl2"" name=""btn"">BUTTON</button>
    <fieldset id=fs_inner>
      <input type=text name=""txt_inner"">
      <progress name=""pg"" value=""0.5""></progress>
    </fieldset>
  </fieldset>
</form>");
            var document = source.ToHtmlDocument();
            var fm1 = document.Forms["fm1"];
            var fs_outer = document.GetElementById("fs_outer") as IHtmlFieldSetElement;
            var children_outer = fs_outer.Elements;
            var fs_inner = document.GetElementById("fs_inner") as IHtmlFieldSetElement;
            var children_inner = fs_inner.Elements;
            CollectionAssert.AreEqual(new[] { fm1["txt_inner"] as IHtmlElement }, children_inner.ToArray());
            CollectionAssert.AreEqual(new[] { fm1["cb"], fm1["txt"], fm1["btn"], fm1["fs_inner"], fm1["txt_inner"] }.OfType<IHtmlElement>().ToArray(), children_outer.ToArray());
        }

        [Test]
        public void TheDisabledAttributeCausesAllFormControlDescendantsOfTheFieldsetElementToBeDisabled()
        {
            var source = (@"<form>
  <fieldset disabled>
    <legend>
      <input type=checkbox id=clubc_l1>
      <input type=radio id=clubr_l1>
      <input type=text id=clubt_l1>
    </legend>
    <legend><input type=checkbox id=club_l2></legend>
    <p><label>Name on card: <input id=clubname required></label></p>
    <p><label>Card number: <input id=clubnum required pattern=""[-0-9]+""></label></p>
  </fieldset>
</form>");
            var document = source.ToHtmlDocument();
            Assert.IsTrue(document.QuerySelector<IHtmlFieldSetElement>("fieldset").IsDisabled);
            Assert.IsFalse(document.QuerySelector<IHtmlInputElement>("#clubname").WillValidate);
            Assert.IsFalse(document.QuerySelector<IHtmlInputElement>("#clubnum").WillValidate);
            Assert.IsTrue(document.QuerySelector<IHtmlInputElement>("#clubc_l1").WillValidate);
            Assert.IsTrue(document.QuerySelector<IHtmlInputElement>("#clubr_l1").WillValidate);
            Assert.IsTrue(document.QuerySelector<IHtmlInputElement>("#clubt_l1").WillValidate);
            Assert.IsFalse(document.QuerySelector<IHtmlInputElement>("#club_l2").WillValidate);
        }

        [Test]
        public void TheFirstLegendElementIsNotAChildOfTheDisabledFieldsetDescendantsShouldBeDisabled()
        {
            var source = (@"<form>
  <fieldset disabled>
    <p><legend><input type=checkbox id=club2></legend></p>
    <p><label>Name on card: <input id=clubname2 required></label></p>
    <p><label>Card number: <input id=clubnum2 required pattern=""[-0-9]+""></label></p>
  </fieldset>
</form>");
            var document = source.ToHtmlDocument();
            Assert.IsTrue(document.QuerySelector<IHtmlFieldSetElement>("fieldset").IsDisabled);
            Assert.IsFalse(document.QuerySelector<IHtmlInputElement>("#clubname2").WillValidate);
            Assert.IsFalse(document.QuerySelector<IHtmlInputElement>("#clubnum2").WillValidate);
            Assert.IsFalse(document.QuerySelector<IHtmlInputElement>("#club2").WillValidate);
        }

        [Test]
        public void TheLegendElementIsNotAChildOfTheDisabledFieldsetDescendantsShouldBeDisabled()
        {
            var source = @"<form>
  <fieldset disabled>
    <fieldset>
      <legend><input type=checkbox id=club3></legend>
    </fieldset>
    <p><label>Name on card: <input id=clubname3 required></label></p>
    <p><label>Card number: <input id=clubnum3 required pattern=""[-0-9]+""></label></p>
  </fieldset>
</form>";
            var document = source.ToHtmlDocument();
            Assert.IsTrue(document.QuerySelector<IHtmlFieldSetElement>("fieldset").IsDisabled);
            Assert.IsFalse(document.QuerySelector<IHtmlInputElement>("#clubname3").WillValidate);
            Assert.IsFalse(document.QuerySelector<IHtmlInputElement>("#clubnum3").WillValidate);
            Assert.IsFalse(document.QuerySelector<IHtmlInputElement>("#club3").WillValidate);
        }

        [Test]
        public void TheLegendElementIsChildOfTheDisabledFieldsetDescendantsShouldNotBeDisabled()
        {
            var source = (@"<form>
  <fieldset disabled>
    <legend>
      <fieldset><input type=checkbox id=club4></fieldset>
    </legend>
    <p><label>Name on card: <input id=clubname4 required></label></p>
    <p><label>Card number: <input id=clubnum4 required pattern=""[-0-9]+""></label></p>
  </fieldset>
</form>");
            var document = source.ToHtmlDocument();
            Assert.IsTrue(document.QuerySelector<IHtmlFieldSetElement>("fieldset").IsDisabled);
            Assert.IsFalse(document.QuerySelector<IHtmlInputElement>("#clubname4").WillValidate);
            Assert.IsFalse(document.QuerySelector<IHtmlInputElement>("#clubnum4").WillValidate);
            Assert.IsTrue(document.QuerySelector<IHtmlInputElement>("#club4").WillValidate);
        }

        [Test]
        public async Task IframeWithDocumentViaDocSrc()
        {
            var cfg = Configuration.Default.WithDefaultLoader(new LoaderOptions { IsResourceLoadingEnabled = true });
            var html = @"<!doctype html><iframe id=myframe srcdoc='<span>Hello World!</span>'></iframe></script>";
            var document = await BrowsingContext.New(cfg).OpenAsync(m => m.Content(html));
            var iframe = document.QuerySelector<IHtmlInlineFrameElement>("#myframe");
            Assert.IsNotNull(iframe);
            Assert.IsNotNull(iframe.ContentDocument);
            Assert.AreEqual("Hello World!", iframe.ContentDocument.Body.TextContent);
            Assert.AreEqual(iframe.ContentDocument, iframe.ContentWindow.Document);
        }

        [Test]
        public async Task IframeWithDocumentPreferDocSrcToDataSrc()
        {
            var cfg = Configuration.Default.WithDefaultLoader(new LoaderOptions { IsResourceLoadingEnabled = true });
            var html = @"<!doctype html><iframe id=myframe srcdoc='Green' src='data:text/html,Red'></iframe></script>";
            var document = await BrowsingContext.New(cfg).OpenAsync(m => m.Content(html));
            var iframe = document.QuerySelector<IHtmlInlineFrameElement>("#myframe");
            Assert.IsNotNull(iframe);
            Assert.IsNotNull(iframe.ContentDocument);
            Assert.AreEqual("Green", iframe.ContentDocument.Body.TextContent);
            Assert.AreEqual(iframe.ContentDocument, iframe.ContentWindow.Document);
        }

        [Test]
        public async Task WindowTimeoutIsWorkingOnce()
        {
            var cfg = Configuration.Default;
            var count = 0;
            var document = await BrowsingContext.New(cfg).OpenNewAsync();
            document.DefaultView.SetTimeout(_ => count++, 10);
            await Task.Delay(100);
            Assert.AreEqual(1, count);
        }

        [Test]
        public async Task WindowTimeoutCanBeCancelled()
        {
            var cfg = Configuration.Default;
            var count = 0;
            var document = await BrowsingContext.New(cfg).OpenNewAsync();
            var id = document.DefaultView.SetTimeout(_ => count++, 10);
            document.DefaultView.ClearTimeout(id);
            await Task.Delay(100);
            Assert.AreEqual(0, count);
        }

        [Test]
        public async Task WindowIntervalIsWorkingMultipleTimes()
        {
            var cfg = Configuration.Default;
            var count = 0;
            var document = await BrowsingContext.New(cfg).OpenNewAsync();
            var id = document.DefaultView.SetInterval(_ => count++, 10);
            await Task.Delay(100);
            Assert.Greater(count, 1);
            document.DefaultView.ClearInterval(id);
        }

        [Test]
        public async Task WindowIntervalCanBeCancelled()
        {
            var cfg = Configuration.Default;
            var count = 0;
            var document = await BrowsingContext.New(cfg).OpenNewAsync();
            var id = document.DefaultView.SetInterval(_ => count++, 10);
            document.DefaultView.ClearInterval(id);
            await Task.Delay(100);
            Assert.AreEqual(0, count);
        }

        [Test]
        public async Task WindowIntervalWithoutDelayYields()
        {
            // a delay of 0 completes synchronously, so the interval used to queue tasks forever
            var cfg = Configuration.Default;
            var count = 0;
            var document = await BrowsingContext.New(cfg).OpenNewAsync();
            var id = document.DefaultView.SetInterval(_ => Interlocked.Increment(ref count), 0);
            await Task.Delay(100);
            document.DefaultView.ClearInterval(id);
            Assert.Greater(count, 1);
            Assert.Less(count, 1000);
        }

        [Test]
        public async Task WindowTimeoutWithNegativeDelayRunsImmediately()
        {
            var cfg = Configuration.Default;
            var count = 0;
            var document = await BrowsingContext.New(cfg).OpenNewAsync();
            document.DefaultView.SetTimeout(_ => count++, -10);
            await Task.Delay(100);
            Assert.AreEqual(1, count);
        }

        [Test]
        public async Task ElementInsertBeforeBeginPrependsNewElement()
        {
            var source = "<div></div>";
            var cfg = Configuration.Default;
            var document = await BrowsingContext.New(cfg).OpenAsync(res => res.Content(source));
            var div = document.QuerySelector("div");

            Assert.IsNotNull(div);

            div.Insert(AdjacentPosition.BeforeBegin, "<span>Test</span>");

            var span = document.QuerySelector("span");

            Assert.IsNotNull(span);
            Assert.AreEqual("Test", span.TextContent);
            Assert.AreEqual(div, span.NextElementSibling);
        }

        [Test]
        public async Task ElementInsertAfterEndAppendsNewElement()
        {
            var source = "<div></div>";
            var cfg = Configuration.Default;
            var document = await BrowsingContext.New(cfg).OpenAsync(res => res.Content(source));
            var div = document.QuerySelector("div");

            Assert.IsNotNull(div);

            div.Insert(AdjacentPosition.AfterEnd, "<span>Test</span>");

            var span = document.QuerySelector("span");

            Assert.IsNotNull(span);
            Assert.AreEqual("Test", span.TextContent);
            Assert.AreEqual(div, span.PreviousElementSibling);
        }

        [Test]
        public async Task ElementInsertAfterBeginInsertsNewElement()
        {
            var source = "<div>After</div>";
            var cfg = Configuration.Default;
            var document = await BrowsingContext.New(cfg).OpenAsync(res => res.Content(source));
            var div = document.QuerySelector("div");

            Assert.IsNotNull(div);

            div.Insert(AdjacentPosition.AfterBegin, "<span>Test</span>");

            var span = document.QuerySelector("span");

            Assert.IsNotNull(span);
            Assert.AreEqual("TestAfter", div.TextContent);
            Assert.AreEqual(div, span.Parent);
        }

        [Test]
        public async Task ElementInsertBeforeEndInsertsNewElement()
        {
            var source = "<div>Before</div>";
            var cfg = Configuration.Default;
            var document = await BrowsingContext.New(cfg).OpenAsync(res => res.Content(source));
            var div = document.QuerySelector("div");

            Assert.IsNotNull(div);

            div.Insert(AdjacentPosition.BeforeEnd, "<span>Test</span>");

            var span = document.QuerySelector("span");

            Assert.IsNotNull(span);
            Assert.AreEqual("BeforeTest", div.TextContent);
            Assert.AreEqual(div, span.Parent);
        }

        [Test]
        public async Task TogglingOptionIsDisabledWorksAsExpected()
        {
            var source = "<option></option>";
            var cfg = Configuration.Default;
            var document = await BrowsingContext.New(cfg).OpenAsync(res => res.Content(source));
            var option = document.QuerySelector<IHtmlOptionElement>("option");

            Assert.IsFalse(option.IsDisabled);

            option.IsDisabled = true;

            Assert.IsTrue(option.IsDisabled);

            option.IsDisabled = false;

            Assert.IsFalse(option.IsDisabled);
            Assert.AreEqual(0, option.Attributes.Length);
        }

        [Test]
        public async Task TogglingOptionIsSelectedWorksAsExpected()
        {
            var source = "<option></option>";
            var cfg = Configuration.Default;
            var document = await BrowsingContext.New(cfg).OpenAsync(res => res.Content(source));
            var option = document.QuerySelector<IHtmlOptionElement>("option");

            Assert.IsFalse(option.IsSelected);

            option.IsSelected = true;

            Assert.IsTrue(option.IsSelected);

            option.IsSelected = false;

            Assert.IsFalse(option.IsSelected);
            Assert.AreEqual(0, option.Attributes.Length);
        }

        [Test]
        public async Task TogglingOptionIsDefaultSelectedWorksAsExpected()
        {
            var source = "<option></option>";
            var cfg = Configuration.Default;
            var document = await BrowsingContext.New(cfg).OpenAsync(res => res.Content(source));
            var option = document.QuerySelector<IHtmlOptionElement>("option");

            Assert.IsFalse(option.IsDefaultSelected);

            option.IsDefaultSelected = true;

            Assert.IsTrue(option.IsDefaultSelected);

            option.IsDefaultSelected = false;

            Assert.IsFalse(option.IsDefaultSelected);
            Assert.AreEqual(0, option.Attributes.Length);
        }

        [Test]
        public async Task TogglingAnchorIsTranslatedWorksAsExpected()
        {
            var source = "<a></a>";
            var cfg = Configuration.Default;
            var document = await BrowsingContext.New(cfg).OpenAsync(res => res.Content(source));
            var a = document.QuerySelector<IHtmlAnchorElement>("a");

            Assert.IsTrue(a.IsTranslated);

            a.IsTranslated = false;

            Assert.IsFalse(a.IsTranslated);

            a.IsTranslated = true;

            Assert.IsTrue(a.IsTranslated);
        }

        [Test]
        public async Task TogglingDivIsDraggableWorksAsExpected()
        {
            var source = "<div></div>";
            var cfg = Configuration.Default;
            var document = await BrowsingContext.New(cfg).OpenAsync(res => res.Content(source));
            var div = document.QuerySelector<IHtmlElement>("div");

            Assert.IsFalse(div.IsDraggable);

            div.IsDraggable = true;

            Assert.IsTrue(div.IsDraggable);

            div.IsDraggable = false;

            Assert.IsFalse(div.IsDraggable);
        }

        [Test]
        public async Task TogglingDivIsSpellCheckedWorksAsExpected()
        {
            var source = "<div></div>";
            var cfg = Configuration.Default;
            var document = await BrowsingContext.New(cfg).OpenAsync(res => res.Content(source));
            var div = document.QuerySelector<IHtmlElement>("div");

            Assert.IsFalse(div.IsSpellChecked);

            div.IsSpellChecked = true;

            Assert.IsTrue(div.IsSpellChecked);

            div.IsSpellChecked = false;

            Assert.IsFalse(div.IsSpellChecked);
        }

        [Test]
        public async Task TogglingSpanIsHiddenCheckedWorksAsExpected()
        {
            var source = "<span></span>";
            var cfg = Configuration.Default;
            var document = await BrowsingContext.New(cfg).OpenAsync(res => res.Content(source));
            var span = document.QuerySelector<IHtmlElement>("span");

            Assert.IsFalse(span.IsHidden);

            span.IsHidden = true;

            Assert.IsTrue(span.IsHidden);

            span.IsHidden = false;

            Assert.IsFalse(span.IsHidden);
            Assert.AreEqual(0, span.Attributes.Length);
        }

        [Test]
        public async Task TogglingDetailsIsOpenCheckedWorksAsExpected()
        {
            var source = "<details></details>";
            var cfg = Configuration.Default;
            var document = await BrowsingContext.New(cfg).OpenAsync(res => res.Content(source));
            var details = document.QuerySelector<IHtmlDetailsElement>("details");

            Assert.IsFalse(details.IsOpen);

            details.IsOpen = true;

            Assert.IsTrue(details.IsOpen);

            details.IsOpen = false;

            Assert.IsFalse(details.IsOpen);
            Assert.AreEqual(0, details.Attributes.Length);
        }

        [Test]
        public async Task TogglingInputAutoFocusWorksAsExpected()
        {
            var source = "<input></input>";
            var cfg = Configuration.Default;
            var document = await BrowsingContext.New(cfg).OpenAsync(res => res.Content(source));
            var input = document.QuerySelector<IHtmlInputElement>("input");

            Assert.IsFalse(input.Autofocus);

            input.Autofocus = true;

            Assert.IsTrue(input.Autofocus);

            input.Autofocus = false;

            Assert.IsFalse(input.Autofocus);
            Assert.AreEqual(0, input.Attributes.Length);
        }

        [Test]
        public async Task TogglingInputFormNoValidateWorksAsExpected()
        {
            var source = "<form><input></input></form>";
            var cfg = Configuration.Default;
            var document = await BrowsingContext.New(cfg).OpenAsync(res => res.Content(source));
            var input = document.QuerySelector<IHtmlInputElement>("input");

            Assert.IsFalse(input.FormNoValidate);

            input.FormNoValidate = true;

            Assert.IsTrue(input.FormNoValidate);

            input.FormNoValidate = false;

            Assert.IsFalse(input.FormNoValidate);
        }

        [Test]
        public void InsertAdjacentHtmlRequiresParentForBeforeBegin()
        {
            var document = CreateEmpty(String.Empty);
            var div = document.CreateElement("div") as IElement;
            Assert.Catch<DomException>(() =>
            {
                div.Insert(AdjacentPosition.BeforeBegin, "<span></span>");
            });
        }

        [Test]
        public void InsertAdjacentHtmlWorksWithSpanElement()
        {
            var document = CreateEmpty(String.Empty);
            var div = document.CreateElement("div");
            var x = div.AppendChild(document.CreateElement("span")) as IElement;
            x.Insert(AdjacentPosition.AfterEnd, "<p class=\"cls\">Text</p>");
            Assert.AreEqual("<span></span><p class=\"cls\">Text</p>", div.InnerHtml);
        }

        [Test]
        public void InsertAdjacentHtmlWorksWithSelectElement()
        {
            var document = CreateEmpty(String.Empty);
            var div = document.CreateElement("div");
            var x = div.AppendChild(document.CreateElement("select")) as IElement;
            x.Insert(AdjacentPosition.AfterEnd, "<p class=\"cls\">Text</p>");
            Assert.AreEqual("<select></select><p class=\"cls\">Text</p>", div.InnerHtml);
        }

        [Test]
        public void CloningDocumentAlsoAdoptsClonedChildren()
        {
            var source = "<div>document</div>";
            var originalDocument = source.ToHtmlDocument();
            var newDocument = (IDocument)originalDocument.Clone(true);

            var div = newDocument.QuerySelector("div");
            Assert.AreSame(newDocument, div.Owner);

            div.TextContent = "cloned document";
            var newHtml = div.Owner.DocumentElement.OuterHtml;
            Assert.True(newHtml.Contains("cloned document"));
        }

        [Test]
        public void CloningBodyDoesNotAdoptsClonedChildren()
        {
            var source = "<div>document</div>";
            var originalDocument = source.ToHtmlDocument();
            var newBody = (IElement)originalDocument.Body.Clone(true);

            var div = newBody.QuerySelector("div");
            Assert.AreSame(originalDocument, div.Owner);

            div.TextContent = "cloned document";
            var newHtml = div.Owner.DocumentElement.OuterHtml;
            Assert.True(newHtml.Contains("document"));
        }

        [Test]
        public void ReplaceBodyNodeWithImportedNode()
        {
            var document = ("<html><body><div>abc</div></body></html>").ToHtmlDocument();
            var newdocument = String.Empty.ToHtmlDocument();
            var import = newdocument.Import(document.Body, true);

            newdocument.Body.Replace(import);
            Assert.AreEqual(import, newdocument.Body);
        }

        [Test]
        public void ImportedNodeBelongsToImportingDocument()
        {
            var document = "<div><p>a<!--b--></p><template><i>c</i></template></div>".ToHtmlDocument();
            var newdocument = String.Empty.ToHtmlDocument();

            var import = (IElement)newdocument.Import(document.QuerySelector("div"), true);
            var template = (IHtmlTemplateElement)import.QuerySelector("template");

            Assert.AreSame(newdocument, import.Owner);
            Assert.AreSame(newdocument, import.QuerySelector("p").Owner);
            Assert.AreSame(newdocument, import.QuerySelector("p").FirstChild.Owner);
            Assert.AreSame(newdocument, import.QuerySelector("p").LastChild.Owner);
            Assert.AreSame(newdocument.CreateElement<IHtmlTemplateElement>().Content.Owner, template.Content.FirstChild.Owner);
            Assert.AreSame(newdocument, newdocument.Import(document.QuerySelector("p"), false).Owner);
            Assert.AreSame(document, document.QuerySelector("div").Owner);
        }

        [Test]
        public void ImportingShadowRootThrows()
        {
            var document = "<div></div>".ToHtmlDocument();
            var shadow = document.QuerySelector("div").AttachShadow();
            var newdocument = String.Empty.ToHtmlDocument();

            var error = Assert.Throws<DomException>(() => newdocument.Import(shadow));

            Assert.AreEqual(DomError.NotSupported, (DomError)error.Code);
        }

        [Test]
        public void ShallowCloneOfTemplateLeavesContentsEmpty()
        {
            var document = "<template><p>a</p></template>".ToHtmlDocument();
            var template = document.QuerySelector<IHtmlTemplateElement>("template");

            var clone = (IHtmlTemplateElement)template.Clone(false);

            Assert.AreEqual(0, clone.Content.ChildNodes.Length);
        }

        [Test]
        public void DeepCloneOfTemplateCopiesNestedContents()
        {
            var document = "<template><p>a<template><i>b</i></template></p><style>p{}</style></template>".ToHtmlDocument();
            var newdocument = String.Empty.ToHtmlDocument();
            var template = document.QuerySelector<IHtmlTemplateElement>("template");

            var clone = (IHtmlTemplateElement)newdocument.Import(template, true);
            var paragraph = clone.Content.FirstChild as IElement;
            var inner = paragraph.LastChild as IHtmlTemplateElement;

            Assert.AreEqual("<p>a<template><i>b</i></template></p><style>p{}</style>", clone.Content.ToHtml());
            Assert.AreNotSame(template.Content.FirstChild, paragraph);
            // the contents of templates belong to the inert document of the new one (HTML 4.12.3)
            var contents = newdocument.CreateElement<IHtmlTemplateElement>().Content.Owner;
            Assert.AreSame(newdocument, clone.Owner);
            Assert.AreSame(contents, paragraph.Owner);
            Assert.AreSame(contents, inner.Content.FirstChild.Owner);
            Assert.AreEqual("<i>b</i>", inner.Content.ToHtml());
        }

        [Test]
        public void ReplaceBodyNodeWithClonedNode()
        {
            var document = ("<html><body><div>abc</div></body></html>").ToHtmlDocument();
            var clone = document.Body.Clone(false);

            document.Body.Replace(clone);
            Assert.AreEqual(clone, document.Body);
        }

        [Test]
        public void ReplaceBodyNodeWithImportedClonedNode()
        {
            var document = ("<html><body><div>abc</div></body></html>").ToHtmlDocument();
            var newdocument = String.Empty.ToHtmlDocument();
            var clone = document.Body.Clone(true);
            var import = newdocument.Import(clone, true);

            newdocument.Body.Replace(import);
            Assert.AreEqual(import, newdocument.Body);
        }

        [Test]
        public async Task SettingLinksBackRemainsRelative_Issue659()
        {
            var source = @"<a href=""/home.htm"">Foo</a>";
            var cfg = Configuration.Default;
            var document = await BrowsingContext.New(cfg).OpenAsync(res => res.Content(source).Address("http://example.com"));
            var a = document.QuerySelector<IHtmlAnchorElement>("a");

            Assert.AreEqual("http://example.com/home.htm", a.Href);
            Assert.AreEqual("/home.htm", a.GetAttribute("href"));

            a.Href = "/foo.htm";

            Assert.AreEqual("http://example.com/foo.htm", a.Href);
            Assert.AreEqual("/foo.htm", a.GetAttribute("href"));
        }

        [Test]
        public void GetClosestAncestor()
        {
            var document = Create(@"<div id=""div1""><div id=""div2""><table><tr><td id=""exampletd""><div id=""div3""></div></td></tr><tr></tr></table></div></div>");
            var cell = document.QuerySelector("#exampletd") as IHtmlTableCellElement;

            Assert.IsNotNull(cell);
            Assert.AreEqual(cell.Closest("td"), cell);
            Assert.AreEqual(cell.Closest("a"), null);
            Assert.AreEqual(cell.Closest("div"), document.QuerySelector("#div2"));
        }

        [Test]
        public void OuterHtmlForFrame_Issue741()
        {
            var document = Create("<html><body><iframe src=\"https://google.com\"></iframe></body></html>");
            var iframe = document.QuerySelector("iframe");

            Assert.IsNotNull(iframe);

            iframe.OuterHtml = $"<div>{iframe.OuterHtml}</div>";

            var newContent = document.Body.InnerHtml;

            Assert.AreEqual("<div><iframe src=\"https://google.com\"></iframe></div>", newContent);
        }

        [Test]
        public void OuterHtmlForParagraph_Issue741()
        {
            var parser = new HtmlParser();
            var document = parser.ParseDocument("<html><head></head><body></body></html>");
            var fragment = parser.ParseFragment("<p>some text</p>", document.Body);

            (fragment.First() as IHtmlElement).OuterHtml = $"<br/>";

            Assert.AreEqual("<br>", fragment.ToHtml());
        }

        [Test]
        public async Task LinkWithoutAConfigurationShouldBeIgnored_Issue753()
        {
            var content = "<!DOCTYPE html>\n<html>\n<head>\n<link href=\"/style.css\" rel=\"stylesheet\" />\n\n</head></html>";
            var parser = new HtmlParser();
            var doc = await parser.ParseDocumentAsync(content);
            Assert.IsNull(doc.QuerySelector<IHtmlLinkElement>("link").Sheet);
        }

        [Test]
        public async Task RemovingVideoSourceShouldWork_Issue914()
        {
            var content = "<video src=\"abc\"></video>";
            var parser = new HtmlParser();
            var doc = await parser.ParseDocumentAsync(content);
            var el = doc.GetElementsByTagName("video")[0];
            el.RemoveAttribute("src");
        }

        [Test]
        public async Task RemovingAudioSourceShouldWork_Issue914()
        {
            var content = "<audio src=\"abc\"></audio>";
            var parser = new HtmlParser();
            var doc = await parser.ParseDocumentAsync(content);
            var el = doc.GetElementsByTagName("audio")[0];
            el.RemoveAttribute("src");
        }

        [Test]
        public async Task RemovingEmbedSourceShouldWork_Issue914()
        {
            var content = "<embed src=\"abc\"></embed>";
            var parser = new HtmlParser();
            var doc = await parser.ParseDocumentAsync(content);
            var el = doc.GetElementsByTagName("embed")[0];
            el.RemoveAttribute("src");
        }

        [Test]
        public async Task RemovingObjectSourceShouldWork_Issue914()
        {
            var content = "<object data=\"abc\"></object>";
            var parser = new HtmlParser();
            var doc = await parser.ParseDocumentAsync(content);
            var el = doc.GetElementsByTagName("object")[0];
            el.RemoveAttribute("data");
        }

        [Test]
        public async Task RemovingIFrameSourceShouldWork_Issue914()
        {
            var content = "<iframe src=\"abc\"></iframe>";
            var parser = new HtmlParser();
            var doc = await parser.ParseDocumentAsync(content);
            var el = doc.GetElementsByTagName("iframe")[0];
            el.RemoveAttribute("src");
        }

        [Test]
        public async Task SettingTemplateContentUsingInnerHtmlWorks_Issue1072()
        {
            var content = "<body>";
            var parser = new HtmlParser();
            var doc = await parser.ParseDocumentAsync(content);
            var template = doc.CreateElement<IHtmlTemplateElement>();
            template.InnerHtml = "<div></div>";
            Assert.IsNotNull(template.Content.FirstChild);
            Assert.AreEqual(0, template.ChildNodes.Length);
        }

        [Test]
        public void GetAttributeNode()
        {
            var ns = "http://anglesharp.com/ns";

            var parser = new HtmlParser();
            var document = parser.ParseDocument("<html><head></head><body></body></html>");

            var div = document.CreateElement("div");
            var attributeValue = "abc";
            div.SetAttribute(ns, "test:name", attributeValue);

            var attrByName = div.GetAttributeNode("name");
            var attrByPrefixAndName = div.GetAttributeNode("test:name");
            var attrByNamespaceAndName = div.GetAttributeNode(ns, "name");
            var attrByNamespaceAndPrefixAndName = div.GetAttributeNode(ns, "test:name");

            Assert.IsNull(attrByName);
            Assert.IsNotNull(attrByPrefixAndName);
            Assert.IsNotNull(attrByNamespaceAndName);
            Assert.IsNull(attrByNamespaceAndPrefixAndName);
            Assert.AreEqual(attributeValue, attrByPrefixAndName.Value);
            Assert.AreEqual(attrByPrefixAndName, attrByNamespaceAndName);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TemplateCannotBeInsertedIntoItsOwnContents(Boolean connected)
        {
            var document = "<body>".ToHtmlDocument();
            var template = (IHtmlTemplateElement)document.CreateElement("template");

            if (connected)
            {
                document.Body.AppendChild(template);
            }

            Assert.AreSame(template, template.Content.GetAssociatedHost());
            var error = Assert.Throws<DomException>(() => template.Content.AppendChild(template));
            Assert.AreEqual((Int32)DomError.HierarchyRequest, error.Code);
        }

        [Test]
        public void DocumentFragmentWithoutTemplateHasNoAssociatedHost()
        {
            var document = "<body><template></template>".ToHtmlDocument();

            Assert.IsNull(document.CreateDocumentFragment().GetAssociatedHost());
            Assert.IsNull(document.Body.GetAssociatedHost());
        }

        [Test]
        public void ChildlessElementCannotBeInsertedIntoItself()
        {
            var document = "<body>".ToHtmlDocument();
            var element = document.CreateElement("div");

            var appendError = Assert.Throws<DomException>(() => element.AppendChild(element));
            var insertError = Assert.Throws<DomException>(() => element.InsertBefore(element, null));

            Assert.AreEqual((Int32)DomError.HierarchyRequest, appendError.Code);
            Assert.AreEqual((Int32)DomError.HierarchyRequest, insertError.Code);
        }

        [Test]
        public void AncestorCannotBeInsertedIntoItsDescendant()
        {
            var document = "<body><div><p><span></span></p></div>".ToHtmlDocument();
            var div = document.QuerySelector("div");
            var span = document.QuerySelector("span");

            var appendError = Assert.Throws<DomException>(() => span.AppendChild(div));
            var replaceError = Assert.Throws<DomException>(() => span.Parent.ReplaceChild(div, span));

            Assert.AreEqual((Int32)DomError.HierarchyRequest, appendError.Code);
            Assert.AreEqual((Int32)DomError.HierarchyRequest, replaceError.Code);
            Assert.AreSame(document.Body, div.Parent);
        }

        [Test]
        public void TemplateCannotBeInsertedBelowItsOwnContents()
        {
            var document = "<body>".ToHtmlDocument();
            var template = (IHtmlTemplateElement)document.CreateElement("template");
            var div = document.CreateElement("div");
            var span = document.CreateElement("span");
            template.Content.AppendChild(div);
            div.AppendChild(span);

            var templateError = Assert.Throws<DomException>(() => span.AppendChild(template));
            var divError = Assert.Throws<DomException>(() => span.AppendChild(div));

            Assert.AreEqual((Int32)DomError.HierarchyRequest, templateError.Code);
            Assert.AreEqual((Int32)DomError.HierarchyRequest, divError.Code);
            Assert.AreEqual(0, span.ChildNodes.Length);
        }

        [Test]
        public void ChildlessNodeInsertedWithinTemplateContents()
        {
            var document = "<body>".ToHtmlDocument();
            var template = (IHtmlTemplateElement)document.CreateElement("template");
            var div = document.CreateElement("div");
            var span = document.CreateElement("span");
            template.Content.AppendChild(div);
            template.Content.AppendChild(span);

            div.AppendChild(span);

            Assert.AreSame(div, span.Parent);
            Assert.AreEqual(1, template.Content.ChildNodes.Length);
        }

        [Test]
        public void ContainsChecksInclusiveAncestors()
        {
            var document = "<body><div><p><span></span></p></div><b></b>".ToHtmlDocument();
            var div = document.QuerySelector("div");
            var span = document.QuerySelector("span");
            var b = document.QuerySelector("b");

            Assert.IsTrue(span.Contains(span));
            Assert.IsFalse(span.Contains(div));
            Assert.IsFalse(b.Contains(span));
            Assert.IsTrue(div.Contains(span));
            Assert.IsTrue(document.Contains(span));
            Assert.IsFalse(div.Contains(b));
            Assert.IsTrue(span.IsInclusiveAncestorOf(span));
            Assert.IsFalse(span.IsInclusiveAncestorOf(div));
            Assert.IsTrue(div.IsInclusiveAncestorOf(span));
        }

        [Test]
        public void AppendChildBuildsDeepChain()
        {
            // Every insert used to walk all ancestors of the insertion point, so building a chain
            // through the DOM took quadratic time; only the structure is asserted here
            const Int32 Depth = 20000;
            var document = "<body>".ToHtmlDocument();
            var root = document.CreateElement("div");
            var current = root;

            for (var i = 0; i < Depth; i++)
            {
                current = (IElement)current.AppendChild(document.CreateElement("a"));
            }

            var depth = 0;

            for (var node = current; node != root; node = node.ParentElement)
            {
                depth++;
            }

            Assert.AreEqual(Depth, depth);
            Assert.IsTrue(root.Contains(current));
            Assert.IsFalse(current.Contains(root));
        }

        [Test]
        public void ReplaceChildrenWithDocumentFragmentEmptiesFragmentAndPreventsDualParent()
        {
            var document = "<div id=a><p>old</p></div><div id=b></div>".ToHtmlDocument();
            var a = document.GetElementById("a");
            var b = document.GetElementById("b");
            var fragment = document.CreateDocumentFragment();
            var span = document.CreateElement("span");
            var iframe = document.CreateElement("iframe");
            fragment.AppendChild(span);
            fragment.AppendChild(iframe);

            a.ReplaceChildren(fragment);

            Assert.AreEqual(0, fragment.ChildNodes.Length);
            Assert.AreEqual(2, a.ChildNodes.Length);
            Assert.AreSame(a, span.Parent);
            Assert.AreSame(a, iframe.Parent);

            b.AppendChild(fragment);
            Assert.AreEqual(0, b.ChildNodes.Length);
            Assert.AreEqual(2, a.ChildNodes.Length);
            Assert.AreSame(a, span.Parent);
        }

        [Test]
        public void ReplaceChildrenWithNodeFromAnotherParentDetachesFromOldParent()
        {
            var document = "<div id=a><span id=s></span></div><div id=b><p>old</p></div>".ToHtmlDocument();
            var a = document.GetElementById("a");
            var b = document.GetElementById("b");
            var s = document.GetElementById("s");

            b.ReplaceChildren(s);

            Assert.AreEqual(0, a.ChildNodes.Length);
            Assert.AreEqual(1, b.ChildNodes.Length);
            Assert.AreSame(b, s.Parent);
        }

        [Test]
        public void DocumentMutationMethodsWithMultipleNodesDoNotThrow()
        {
            var document = "<html><body></body></html>".ToHtmlDocument();
            var c1 = document.CreateComment("1");
            var c2 = document.CreateComment("2");
            var c3 = document.CreateComment("3");
            var c4 = document.CreateComment("4");

            Assert.DoesNotThrow(() => document.Append(c1, c2));
            Assert.AreSame(c2, document.LastChild);
            Assert.AreSame(c1, c2.PreviousSibling);

            Assert.DoesNotThrow(() => document.Prepend(c3, c4));
            Assert.AreSame(c3, document.FirstChild);
            Assert.AreSame(c4, c3.NextSibling);

            var r1 = document.CreateComment("r1");
            var r2 = document.CreateComment("r2");
            Assert.DoesNotThrow(() => document.ReplaceChildren(r1, r2));
            Assert.AreEqual(2, document.ChildNodes.Length);
            Assert.AreSame(r1, document.ChildNodes[0]);
            Assert.AreSame(r2, document.ChildNodes[1]);
            Assert.AreSame(document, r1.Owner);
            Assert.AreSame(document, r2.Owner);
        }

        [Test]
        public void ReplaceChildWithDocumentFragmentRecordsAddedNodesAndPreviousSibling()
        {
            var document = "<div id=host><b id=prev></b><i id=target></i><u id=next></u></div>".ToHtmlDocument();
            var host = document.GetElementById("host");
            var prev = document.GetElementById("prev");
            var target = document.GetElementById("target");
            var next = document.GetElementById("next");
            var fragment = document.CreateDocumentFragment();
            var s1 = document.CreateElement("span");
            var s2 = document.CreateElement("em");
            fragment.AppendChild(s1);
            fragment.AppendChild(s2);

            IMutationRecord captured = null;
            var observer = new MutationObserver((records, _) =>
            {
                if (records.Length > 0)
                {
                    captured = records[0];
                }
            });
            observer.Connect(host, childList: true);

            host.ReplaceChild(fragment, target);
            var records = observer.Flush().ToArray();
            if (captured is null && records.Length > 0)
            {
                captured = records[0];
            }

            Assert.IsNotNull(captured);
            Assert.AreEqual(2, captured.Added.Length);
            Assert.AreSame(s1, captured.Added[0]);
            Assert.AreSame(s2, captured.Added[1]);
            Assert.AreEqual(1, captured.Removed.Length);
            Assert.AreSame(target, captured.Removed[0]);
            Assert.AreSame(prev, captured.PreviousSibling);
            Assert.AreSame(next, captured.NextSibling);
        }
    }
}
