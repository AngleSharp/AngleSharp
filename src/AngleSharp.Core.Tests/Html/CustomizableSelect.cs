namespace AngleSharp.Core.Tests.Html;

using NUnit.Framework;

/// <summary>
/// A select is parsed in body since the customizable select changes of the HTML standard:
/// the "in select" and "in select in table" insertion modes are gone, so a select holds any
/// content, a select or input start tag closes an open select, an hr closes an open option,
/// and a selectedcontent element mirrors the selected option. Cases from web-platform-tests,
/// html/syntax/parsing/resources/*.dat (numbered by position in the file).
/// </summary>
[TestFixture]
public class CustomizableSelectTests
{

    [Test]
    public void HrInSelect()
    {
        // webkit02.dat #26
        var source = "<select><hr>";
        var expected = new[]
        {
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <select>",
            "|       <hr>",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void HrAfterOptionInSelect()
    {
        // webkit02.dat #27
        var source = "<select><option><hr>";
        var expected = new[]
        {
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <select>",
            "|       <option>",
            "|       <hr>",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void HrAfterOptgroupOptionInSelect()
    {
        // webkit02.dat #28
        var source = "<select><optgroup><option><hr>";
        var expected = new[]
        {
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <select>",
            "|       <optgroup>",
            "|         <option>",
            "|       <hr>",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void HrAfterOptgroupInSelect()
    {
        // webkit02.dat #29
        var source = "<select><optgroup><hr>";
        var expected = new[]
        {
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <select>",
            "|       <optgroup>",
            "|       <hr>",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void HrAfterOptionOptgroupInSelect()
    {
        // webkit02.dat #30
        var source = "<select><option><optgroup><hr>";
        var expected = new[]
        {
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <select>",
            "|       <option>",
            "|       <optgroup>",
            "|       <hr>",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void HrInSelectInTable()
    {
        // webkit02.dat #31
        var source = "<table><tr><td><select><hr>";
        var expected = new[]
        {
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <table>",
            "|       <tbody>",
            "|         <tr>",
            "|           <td>",
            "|             <select>",
            "|               <hr>",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void DivWithFormattingInSelect()
    {
        // webkit02.dat #36
        var source = "<select><div><i></div><option>option";
        var expected = new[]
        {
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <select>",
            "|       <div>",
            "|         <i>",
            "|       <i>",
            "|         <option>",
            "|           \"option\"",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void DivButtonDatalistInSelect()
    {
        // webkit02.dat #38
        var source = "<select><div>div 1</div><button>button</button><div>div 2</div><datalist><option>option</option></datalist><div>div 3</div></select>";
        var expected = new[]
        {
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <select>",
            "|       <div>",
            "|         \"div 1\"",
            "|       <button>",
            "|         \"button\"",
            "|       <div>",
            "|         \"div 2\"",
            "|       <datalist>",
            "|         <option>",
            "|           \"option\"",
            "|       <div>",
            "|         \"div 3\"",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void DatalistInSelect()
    {
        // webkit02.dat #40
        var source = "<select><datalist>datalist</select>";
        var expected = new[]
        {
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <select>",
            "|       <datalist>",
            "|         \"datalist\"",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void SvgInSelect()
    {
        // tests10.dat #4
        var source = "<!DOCTYPE html><body><select><svg></svg></select>";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <select>",
            "|       <svg svg>",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void SvgInOptionInSelect()
    {
        // tests10.dat #5
        var source = "<!DOCTYPE html><body><select><option><svg></svg></option></select>";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <select>",
            "|       <option>",
            "|         <svg svg>",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void MathInSelect()
    {
        // tests9.dat #5
        var source = "<!DOCTYPE html><body><select><math></math></select>";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <select>",
            "|       <math math>",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void MathInOptionInSelect()
    {
        // tests9.dat #6
        var source = "<!DOCTYPE html><body><select><option><math></math></option></select>";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <select>",
            "|       <option>",
            "|         <math math>",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void PlaintextInSelect()
    {
        // tests18.dat #14
        var source = "<!doctype html><select><plaintext></plaintext>X";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <select>",
            "|       <plaintext>",
            "|         \"</plaintext>X\"",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void KeygenInSelect()
    {
        // tests7.dat #34
        var source = "<select><keygen>";
        var expected = new[]
        {
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <select>",
            "|       <keygen>",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void KeygenInSelectFragment()
    {
        // tests_innerHTML_1.dat #77
        var source = "<keygen><option>";
        var expected = new[]
        {
            "| <keygen>",
            "| <option>",
        };

        TreeDump.AssertFragment(source, "select", expected);
    }

    [Test]
    public void TextareaInSelectFragment()
    {
        // tests_innerHTML_1.dat #78
        var source = "<textarea><option>";
        var expected = new[]
        {
            "| <textarea>",
            "|   \"<option>\"",
        };

        TreeDump.AssertFragment(source, "select", expected);
    }

    [Test]
    public void OptionWithImageInsideDivInSelect()
    {
        // webkit02.dat #43
        var source = "<select><div><option><img>option</option></div></select>";
        var expected = new[]
        {
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <select>",
            "|       <div>",
            "|         <option>",
            "|           <img>",
            "|           \"option\"",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void SelectedcontentInSelectButton()
    {
        // webkit02.dat #45
        var source = "<select><button><selectedcontent></button><option>X";
        var expected = new[]
        {
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <select>",
            "|       <button>",
            "|         <selectedcontent>",
            "|           \"X\"",
            "|       <option>",
            "|         \"X\"",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void CaptionAfterTemplateInSelectInTable()
    {
        // template.dat #109
        var source = "<body><table><tr><td><select><template>Foo</template><caption>A</table>";
        var expected = new[]
        {
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <table>",
            "|       <tbody>",
            "|         <tr>",
            "|           <td>",
            "|             <select>",
            "|               <template>",
            "|                 content",
            "|                   \"Foo\"",
            "|       <caption>",
            "|         \"A\"",
        };

        TreeDump.AssertDocument(source, expected);
    }

    [Test]
    public void MenuitemInSelect()
    {
        // menuitem-element.dat #14
        var source = "<!DOCTYPE html><select><menuitem></select>";
        var expected = new[]
        {
            "| <!DOCTYPE html>",
            "| <html>",
            "|   <head>",
            "|   <body>",
            "|     <select>",
            "|       <menuitem>",
        };

        TreeDump.AssertDocument(source, expected);
    }
}
