namespace AngleSharp.Core.Tests.Html;

using NUnit.Framework;

/// <summary>
/// menuitem lost its parser special-casing: it is neither void nor special and parses like
/// any unknown element. Cases from web-platform-tests,
/// html/syntax/parsing/resources/menuitem-element.dat (numbered by position in the file).
/// </summary>
[TestFixture]
public class MenuitemElementTests
{
    [Test]
    public void MenuitemIsNotVoid()
    {
        // menuitem-element.dat #3
        var source = "<!DOCTYPE html><body><menuitem>A";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <menuitem>",
            "|       \"A\"",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void NestedMenuitems()
    {
        // menuitem-element.dat #4
        var source = "<!DOCTYPE html><body><menuitem>A<menuitem>B";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <menuitem>",
            "|       \"A\"",
            "|       <menuitem>",
            "|         \"B\"",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void MenuInsideMenuitem()
    {
        // menuitem-element.dat #5
        var source = "<!DOCTYPE html><body><menuitem>A<menu>B</menu>";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <menuitem>",
            "|       \"A\"",
            "|       <menu>",
            "|         \"B\"",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void HrInsideMenuitem()
    {
        // menuitem-element.dat #6
        var source = "<!DOCTYPE html><body><menuitem>A<hr>B";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <menuitem>",
            "|       \"A\"",
            "|       <hr>",
            "|       \"B\"",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void EndTagMenuitemDoesNotCloseParagraphInside()
    {
        // menuitem-element.dat #8
        var source = "<!DOCTYPE html><menuitem><p></menuitem>x";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <menuitem>",
            "|       <p>",
            "|         \"x\"",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void MenuitemAfterClosedParagraphReconstructsFormatting()
    {
        // menuitem-element.dat #9
        var source = "<!DOCTYPE html><p><b></p><menuitem>";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <p>",
            "|       <b>",
            "|     <b>",
            "|       <menuitem>",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void EndTagMenuitemClosesUnknownElementInside()
    {
        // menuitem-element.dat #10
        var source = "<!DOCTYPE html><menuitem><asdf></menuitem>x";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <menuitem>",
            "|       <asdf>",
            "|     \"x\"",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void OptionInsideMenuitem()
    {
        // menuitem-element.dat #16
        var source = "<!DOCTYPE html><menuitem><option>";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <menuitem>",
            "|       <option>",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void ParagraphInsideMenuitem()
    {
        // menuitem-element.dat #19
        var source = "<!DOCTYPE html><menuitem><p>";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <menuitem>",
            "|       <p>",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void ListItemInsideMenuitem()
    {
        // menuitem-element.dat #20
        var source = "<!DOCTYPE html><menuitem><li>";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <menuitem>",
            "|       <li>",
        };

        TreeDump.AssertDocument(source, expected);
    }
}
