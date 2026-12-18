namespace AngleSharp.Core.Tests.Library
{
    using AngleSharp.Dom;
    using AngleSharp.Core.Tests.Mocks;
    using AngleSharp.Html.Dom;
    using AngleSharp.Io;
    using NUnit.Framework;
    using System;
    using System.Linq;
    using System.Runtime.CompilerServices;

    [TestFixture]
    public class RadioCheckednessTests
    {
        [TestCase("<input id=first type=radio name=group checked><input id=second type=radio name=group>", false)]
        [TestCase("<form id=owner><input id=first type=radio name=group checked></form><input id=second type=radio name=group form=owner>", false)]
        [TestCase("<input id=first type=radio name=Group checked><input id=second type=radio name=group>", true)]
        [TestCase("<form><input id=first type=radio name=group checked></form><form><input id=second type=radio name=group></form>", true)]
        [TestCase("<input id=first type=radio checked><input id=second type=radio>", true)]
        [TestCase("<input id=first type=checkbox name=group checked><input id=second type=radio name=group>", true)]
        public void CheckingRadioOnlyUnchecksMembersOfItsGroup(String markup, Boolean firstRemainsChecked)
        {
            var document = markup.ToHtmlDocument();
            var first = document.QuerySelector<IHtmlInputElement>("#first");
            var second = document.QuerySelector<IHtmlInputElement>("#second");

            second.IsChecked = true;

            Assert.AreEqual(firstRemainsChecked, first.IsChecked);
            Assert.IsTrue(second.IsChecked);
            Assert.IsTrue(first.IsDefaultChecked);
        }

        [Test]
        public void CheckingRadioPreservesDefaultStateOfAnUncheckedPeer()
        {
            var document = "<input type=radio name=group><input type=radio name=group>".ToHtmlDocument();
            var radios = document.QuerySelectorAll<IHtmlInputElement>("input").ToArray();
            var first = radios[0];
            var second = radios[1];

            second.IsChecked = true;
            second.IsChecked = false;
            first.IsDefaultChecked = true;

            Assert.IsTrue(first.IsChecked);
            Assert.IsFalse(second.IsChecked);
        }

        [Test]
        public void CheckingDetachedRadioDoesNotUncheckAnotherTree()
        {
            var document = "<input type=radio name=group checked>".ToHtmlDocument();
            var connected = document.QuerySelector<IHtmlInputElement>("input");
            var detached = (IHtmlInputElement)document.CreateElement("input");
            detached.Type = "radio";
            detached.Name = "group";

            detached.IsChecked = true;

            Assert.IsTrue(connected.IsChecked);
            Assert.IsTrue(detached.IsChecked);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ImplicitlyUncheckedPeerStillReflectsDefaultChanges(Boolean useProperty)
        {
            var document = "<input id=first type=radio name=group checked><input id=second type=radio name=group>".ToHtmlDocument();
            var first = document.QuerySelector<IHtmlInputElement>("#first");
            var second = document.QuerySelector<IHtmlInputElement>("#second");
            second.IsChecked = true;
            Assert.IsFalse(first.IsChecked);

            if (useProperty)
            {
                first.IsDefaultChecked = false;
                first.IsDefaultChecked = true;
            }
            else
            {
                first.RemoveAttribute("checked");
                first.SetAttribute("checked", String.Empty);
            }

            Assert.IsTrue(first.IsChecked);
            Assert.IsTrue(first.IsDefaultChecked);
            Assert.IsFalse(second.IsChecked);
        }

        [Test]
        public void CloningAndResettingPreserveImplicitCheckedness()
        {
            var document = "<form><input id=first type=radio name=group checked><input id=second type=radio name=group></form>".ToHtmlDocument();
            var first = document.QuerySelector<IHtmlInputElement>("#first");
            document.QuerySelector<IHtmlInputElement>("#second").IsChecked = true;
            var clone = (IHtmlInputElement)first.Clone();

            Assert.IsFalse(clone.IsChecked);
            Assert.IsTrue(clone.IsDefaultChecked);
            document.QuerySelector<IHtmlFormElement>("form").Reset();
            Assert.IsTrue(first.IsChecked);
            Assert.IsFalse(document.QuerySelector<IHtmlInputElement>("#second").IsChecked);
            Assert.IsFalse(clone.IsChecked);
        }

        [Test]
        public void CheckingRadiosAfterRepeatedAdoptionUsesTheirCurrentDocument()
        {
            var source = "<form><input id=first type=radio name=group checked><input id=second type=radio name=group></form>".ToHtmlDocument();
            var target = "<input id=outside type=radio name=group checked>".ToHtmlDocument();
            var form = source.QuerySelector("form");
            var first = source.QuerySelector<IHtmlInputElement>("#first");
            var second = source.QuerySelector<IHtmlInputElement>("#second");
            target.AdoptNode(form);
            source.AdoptNode(form);
            target.Body.AppendChild(form);

            second.IsChecked = true;
            Assert.IsFalse(first.IsChecked);
            Assert.IsTrue(target.QuerySelector<IHtmlInputElement>("#outside").IsChecked);
            first.IsChecked = true;
            Assert.IsFalse(second.IsChecked);
        }

        // With many radio buttons of the same name the parser looks them up by their group
        [TestCase(3)]
        [TestCase(100)]
        public void ParsingKeepsTheLastCheckedOfEveryForm(Int32 forms)
        {
            const String radio = "<input type=radio name=group checked class=";
            var source = String.Concat(Enumerable.Range(0, forms).Select(i =>
                $"{radio}lost form=f{i}><form id=f{i}>{radio}lost>{radio}lost></form>{radio}kept form=f{i}>{radio}lost>{radio}lost form=nope>" +
                $"<template>{radio}lost><form>{radio}kept></form>{radio}kept></template>"));
            var document = (source + $"{radio}kept>").ToHtmlDocument();
            var inputs = document.QuerySelectorAll<IHtmlInputElement>("input").Concat(
                document.QuerySelectorAll<IHtmlTemplateElement>("template").SelectMany(m => m.Content.QuerySelectorAll<IHtmlInputElement>("input"))).ToArray();

            Assert.AreEqual(forms * 9 + 1, inputs.Length);
            Assert.IsTrue(inputs.All(m => m.IsChecked == (m.ClassName == "kept")));
        }

        [TestCase(3)]
        [TestCase(100)]
        public void ParsingConsidersWhatAScriptHasMoved(Int32 forms)
        {
            const String radio = "<input type=radio name=group checked";
            var moved = default(IHtmlInputElement);
            var engine = new CallbackScriptEngine(options =>
            {
                moved = options.Document.QuerySelector<IHtmlInputElement>("form input");
                options.Document.Body.AppendChild(moved);
            }, MimeTypeNames.DefaultJavaScript);
            var source = String.Concat(Enumerable.Repeat($"<form>{radio}></form>", forms)) + "<script>move()</script>" + $"{radio} id=last>";
            var document = source.ToHtmlDocument(Configuration.Default.WithScripts(engine));

            Assert.IsFalse(moved.IsChecked);
            Assert.IsTrue(document.QuerySelector<IHtmlInputElement>("#last").IsChecked);
            Assert.AreEqual(forms - 1, document.QuerySelectorAll<IHtmlInputElement>("form input").Count(m => m.IsChecked));
        }

        [TestCase("name")]
        [TestCase("type")]
        public void CheckingRadioUnchecksOneThatJoinedTheGroupLater(String attribute)
        {
            var document = "<input id=first type=radio name=group checked><input id=second type=radio name=group>".ToHtmlDocument();
            var first = document.QuerySelector<IHtmlInputElement>("#first");
            var second = document.QuerySelector<IHtmlInputElement>("#second");
            var value = first.GetAttribute(attribute);

            first.SetAttribute(attribute, "checkbox");
            second.IsChecked = true;
            Assert.IsTrue(first.IsChecked);

            first.SetAttribute(attribute, value);
            second.IsChecked = true;
            Assert.IsFalse(first.IsChecked);
        }

        [Test]
        public void DetachedInputsCanBeCollectedWhileTheirDocumentIsAlive()
        {
            var document = "<p>Kept alive</p>".ToHtmlDocument();
            var input = CreateDetachedInput(document);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            Assert.IsFalse(input.IsAlive);
            GC.KeepAlive(document);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference CreateDetachedInput(IDocument document) =>
            new WeakReference(document.CreateElement("input"));

        [Test]
        public void InputTrackingDoesNotKeepItsDocumentAlive()
        {
            var document = CreateInputDocument();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            Assert.IsFalse(document.IsAlive);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference CreateInputDocument() =>
            new WeakReference("<input type=radio name=group checked>".ToHtmlDocument());

        [Test]
        public void CheckedAttributesInTemplatesKeepTheirGroupsSeparate()
        {
            var document = "<input id=outside type=radio name=group checked><template id=outer><input id=first type=radio name=group checked><input id=last type=radio name=group checked><template id=inner><input type=radio name=group checked></template></template>".ToHtmlDocument();
            var outer = document.QuerySelector<IHtmlTemplateElement>("#outer");
            var inner = outer.Content.QuerySelector<IHtmlTemplateElement>("#inner");
            var first = outer.Content.QuerySelector<IHtmlInputElement>("#first");
            var last = outer.Content.QuerySelector<IHtmlInputElement>("#last");

            Assert.IsTrue(document.QuerySelector<IHtmlInputElement>("#outside").IsChecked);
            Assert.IsFalse(first.IsChecked);
            Assert.IsTrue(last.IsChecked);
            Assert.IsTrue(inner.Content.QuerySelector<IHtmlInputElement>("input").IsChecked);
            first.IsChecked = true;
            Assert.IsFalse(last.IsChecked);
            Assert.IsTrue(document.QuerySelector<IHtmlInputElement>("#outside").IsChecked);
        }

        // The form is looked up by the id for each of them
        [TestCase("<form id=f></form><input id=a {0} form=f><input id=b {0} form=f>", "b")]
        // It may also follow
        [TestCase("<input id=a {0} form=f><form id=f><input id=b {0}></form>", "b")]
        [TestCase("<input id=a {0} form=f><form id=f></form><input id=b {0}>", "a,b")]
        // Something else has got the id
        [TestCase("<p id=f></p><form id=f><input id=a {0}></form><input id=b {0} form=f>", "a,b")]
        // Of two forms with the id the later one is put before the table, so it is the first
        [TestCase("<table><tr><td><form id=f><input id=a {0}></form></td></tr><div><form id=f></form></div></table><input id=b {0} form=f><input id=c {0} form=f>", "a,c")]
        // The one in the template is of another tree
        [TestCase("<form><input id=a {0}><template><input {0}></template><input id=b {0}></form>", "b")]
        [TestCase("<template><form id=f></form></template><input id=a {0} form=f><input id=b {0} form=g>", "b")]
        public void ParsedRadioButtonsAreGroupedByTheirFormOwner(String source, String expected)
        {
            const String Radio = "type=radio name=group checked";

            // With many others of the same name in the document the groups are determined differently
            foreach (var others in new[] { 0, 100 })
            {
                var start = String.Concat(Enumerable.Repeat($"<form><input {Radio}></form>", others));
                var document = (start + source.Replace("{0}", Radio)).ToHtmlDocument();
                var inputs = document.QuerySelectorAll<IHtmlInputElement>("input");

                Assert.AreEqual(expected, String.Join(",", inputs.Where(m => m.IsChecked && m.Id.Length > 0).Select(m => m.Id)));
                Assert.AreEqual(others, inputs.Count(m => m.IsChecked && m.Id.Length == 0));
            }
        }

        [Test]
        public void ResettingMultipleDefaultCheckedRadiosKeepsOnlyTheLastChecked()
        {
            var document = "<form><input id=first type=radio name=group><input id=last type=radio name=group></form>".ToHtmlDocument();
            var first = document.QuerySelector<IHtmlInputElement>("#first");
            var last = document.QuerySelector<IHtmlInputElement>("#last");
            first.IsDefaultChecked = true;
            last.IsDefaultChecked = true;
            Assert.IsFalse(first.IsChecked);

            document.QuerySelector<IHtmlFormElement>("form").Reset();

            Assert.IsFalse(first.IsChecked);
            Assert.IsTrue(last.IsChecked);
            Assert.IsTrue(first.IsDefaultChecked);
            Assert.IsTrue(last.IsDefaultChecked);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OrdinaryTemplateChildrenShareTheirActualTreeGroup(Boolean createTemplate)
        {
            var document = "<input id=outside type=radio name=group checked><template><input type=radio name=group checked></template>".ToHtmlDocument();
            var template = createTemplate
                ? (IHtmlTemplateElement)document.CreateElement("template")
                : document.QuerySelector<IHtmlTemplateElement>("template");

            if (createTemplate)
            {
                document.Body.AppendChild(template);
            }

            var input = (IHtmlInputElement)document.CreateElement("input");
            input.Type = "radio";
            input.Name = "group";
            template.AppendChild(input);

            input.IsChecked = true;

            Assert.IsFalse(document.QuerySelector<IHtmlInputElement>("#outside").IsChecked);
            Assert.IsTrue(input.IsChecked);
            Assert.IsTrue(document.QuerySelector<IHtmlTemplateElement>("template").Content.QuerySelector<IHtmlInputElement>("input").IsChecked);
        }
    }
}
