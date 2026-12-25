namespace AngleSharp.Core.Tests.Html;

using System;
using System.Linq;
using AngleSharp.Dom;
using NUnit.Framework;

/// <summary>
/// What the tree builder looks for on the stack of open elements by tag name - in a scope, to
/// pop up to, to close - is an HTML element; an SVG or MathML element of the same local name
/// does not count. Cases from web-platform-tests, html/syntax/parsing/resources (math.dat,
/// svg.dat, namespace-sensitivity.dat; numbered by position in the file). The deep variants
/// open enough elements first for the tree builder to answer from its index of the stack
/// rather than by walking it.
/// </summary>
[TestFixture]
public class NamespaceSensitivityTests
{
    private const Int32 Depth = 70;

    [Test]
    public void EndTagTdClosesTheHtmlCellNotAnSvgTdOnADeepStack()
    {
        var source = String.Concat(Enumerable.Repeat("<div>", Depth)) +
            "<table><tr><td><svg><td><foreignObject><span></td>Foo";
        var document = source.ToHtmlDocument();
        var table = document.QuerySelector("table");

        Assert.AreEqual(NodeType.Text, table.PreviousSibling.NodeType);
        Assert.AreEqual("Foo", table.PreviousSibling.TextContent);
    }

    [TestCase("tr", "<math><tr><td><mo>", "<tr>")]
    [TestCase("tbody", "<svg><tbody><title>", "<tfoot>")]
    public void ForeignTableElementDoesNotSatisfyTableScopeOnADeepStack(String context, String start, String tag)
    {
        var source = start + String.Concat(Enumerable.Repeat("<span>", Depth)) + tag;
        var document = String.Empty.ToHtmlDocument();
        var nodes = source.ToHtmlFragment(document.CreateElement(context));
        var name = tag.Trim('<', '>');

        foreach (var node in nodes)
        {
            Assert.IsFalse(node is IElement element && IsHtmlElement(element, name));

            if (node is IElement parent)
            {
                Assert.IsFalse(parent.Descendants<IElement>().Any(e => IsHtmlElement(e, name)));
            }
        }
    }

    private static Boolean IsHtmlElement(IElement element, String name) =>
        element.NamespaceUri == NamespaceNames.HtmlUri && element.LocalName == name;

    [Test]
    public void MathTrDoesNotSatisfyTableScopeInTrFragment()
    {
        // math.dat #2
        var source = "<math><tr><td><mo><tr>";
        var expected = new[]
        {
            "| <math math>",
            "|   <math tr>",
            "|     <math td>",
            "|       <math mo>",
        };

        TreeDump.AssertFragment(source, "tr", expected);
    }

    [Test]
    public void MathTheadDoesNotSatisfyTableScopeInTheadFragment()
    {
        // math.dat #3
        var source = "<math><thead><mo><tbody>";
        var expected = new[]
        {
            "| <math math>",
            "|   <math thead>",
            "|     <math mo>",
        };

        TreeDump.AssertFragment(source, "thead", expected);
    }

    [Test]
    public void MathTfootDoesNotSatisfyTableScopeInTfootFragment()
    {
        // math.dat #4
        var source = "<math><tfoot><mo><tbody>";
        var expected = new[]
        {
            "| <math math>",
            "|   <math tfoot>",
            "|     <math mo>",
        };

        TreeDump.AssertFragment(source, "tfoot", expected);
    }

    [Test]
    public void MathTbodyDoesNotSatisfyTableScopeInTbodyFragment()
    {
        // math.dat #5
        var source = "<math><tbody><mo><tfoot>";
        var expected = new[]
        {
            "| <math math>",
            "|   <math tbody>",
            "|     <math mo>",
        };

        TreeDump.AssertFragment(source, "tbody", expected);
    }

    [Test]
    public void SvgTrDoesNotSatisfyTableScopeInTrFragment()
    {
        // svg.dat #2
        var source = "<svg><tr><td><title><tr>";
        var expected = new[]
        {
            "| <svg svg>",
            "|   <svg tr>",
            "|     <svg td>",
            "|       <svg title>",
        };

        TreeDump.AssertFragment(source, "tr", expected);
    }

    [Test]
    public void SvgTheadDoesNotSatisfyTableScopeInTheadFragment()
    {
        // svg.dat #3
        var source = "<svg><thead><title><tbody>";
        var expected = new[]
        {
            "| <svg svg>",
            "|   <svg thead>",
            "|     <svg title>",
        };

        TreeDump.AssertFragment(source, "thead", expected);
    }

    [Test]
    public void SvgTfootDoesNotSatisfyTableScopeInTfootFragment()
    {
        // svg.dat #4
        var source = "<svg><tfoot><title><tbody>";
        var expected = new[]
        {
            "| <svg svg>",
            "|   <svg tfoot>",
            "|     <svg title>",
        };

        TreeDump.AssertFragment(source, "tfoot", expected);
    }

    [Test]
    public void SvgTbodyDoesNotSatisfyTableScopeInTbodyFragment()
    {
        // svg.dat #5
        var source = "<svg><tbody><title><tfoot>";
        var expected = new[]
        {
            "| <svg svg>",
            "|   <svg tbody>",
            "|     <svg title>",
        };

        TreeDump.AssertFragment(source, "tbody", expected);
    }

    [Test]
    public void EndTagTdClosesTheHtmlCellNotAnSvgTd()
    {
        // namespace-sensitivity.dat #1
        var source = "<body><table><tr><td><svg><td><foreignObject><span></td>Foo";
        var expected = new[]
        {
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     \"Foo\"",
            "|     <table>",
            "|       <tbody>",
            "|         <tr>",
            "|           <td>",
            "|             <svg svg>",
            "|               <svg td>",
            "|                 <svg foreignObject>",
            "|                   <span>",
        };

        TreeDump.AssertDocument(source, expected);
    }
}
