namespace AngleSharp.Core.Tests.Html;

using NUnit.Framework;

/// <summary>
/// search parses like address, div and the other grouping elements: its start tag closes a p
/// in button scope, its end tag generates implied end tags, and it is a special element.
/// Cases from web-platform-tests, html/syntax/parsing/resources/search-element.dat
/// (numbered by position in the file).
/// </summary>
[TestFixture]
public class SearchElementTests
{
    [Test]
    public void SearchClosesOpenParagraph()
    {
        // search-element.dat #1
        var source = "<!doctype html><p>foo<search>bar<p>baz";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <p>",
            "|       \"foo\"",
            "|     <search>",
            "|       \"bar\"",
            "|       <p>",
            "|         \"baz\"",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void EndTagSearchClosesParagraphInside()
    {
        // search-element.dat #2
        var source = "<!doctype html><search><p>foo</search>bar";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <search>",
            "|       <p>",
            "|         \"foo\"",
            "|     \"bar\"",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void SearchInsideAnchorRunsAdoptionAgency()
    {
        // search-element.dat #4
        var source = "<!doctype html><a><search>x</a>y";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <a>",
            "|     <search>",
            "|       <a>",
            "|         \"x\"",
            "|       \"y\"",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void SearchInsideAnchorWithParagraphAndSecondAnchor()
    {
        // search-element.dat #5
        var source = "<!doctype html><a><search>x<p>y<a>z";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <a>",
            "|     <search>",
            "|       <a>",
            "|         \"x\"",
            "|       <p>",
            "|         <a>",
            "|           \"y\"",
            "|         <a>",
            "|           \"z\"",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void ListItemInsideSearchDoesNotCloseOuterListItem()
    {
        // search-element.dat #6
        var source = "<!doctype html><li>a<search><li>b";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <li>",
            "|       \"a\"",
            "|       <search>",
            "|         <li>",
            "|           \"b\"",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void DefinitionTermInsideSearchDoesNotCloseOuterDefinition()
    {
        // search-element.dat #7
        var source = "<!doctype html><dd>a<search><dt>b";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <dd>",
            "|       \"a\"",
            "|       <search>",
            "|         <dt>",
            "|           \"b\"",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void EndTagOfUnknownElementStopsAtSearch()
    {
        // search-element.dat #8
        var source = "<!doctype html><x><search></x>y";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <x>",
            "|       <search>",
            "|         \"y\"",
        };

        TreeDump.AssertDocument(source, expected);
    }
}
