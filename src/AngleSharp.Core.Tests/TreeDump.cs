namespace AngleSharp.Core.Tests;

using System;
using System.Collections.Generic;
using System.Text;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using NUnit.Framework;

/// <summary>
/// Compares a parse result with a tree in the html5lib dump format, the one the tree
/// construction suite uses (web-platform-tests, html/syntax/parsing/resources/*.dat).
/// Expectations can then be copied from a fixture verbatim, and unlike the node by node
/// assertions they also pin the namespace of every element.
/// </summary>
static class TreeDump
{
    /// <summary>
    /// Parses the source as a document and asserts its tree.
    /// </summary>
    public static void AssertDocument(String source, params String[] expected)
    {
        var document = source.ToHtmlDocument();
        Assert.AreEqual(String.Join("\n", expected), Of(document.ChildNodes));
    }

    /// <summary>
    /// Parses the source as a fragment and asserts its tree. The context is given as in the
    /// fixtures: a local name, prefixed by "svg " or "math " for a foreign element.
    /// </summary>
    public static void AssertFragment(String source, String context, params String[] expected)
    {
        var document = String.Empty.ToHtmlDocument();
        var parts = context.Split(' ');
        var element = parts.Length == 2
            ? document.CreateElement(parts[0] == "svg" ? NamespaceNames.SvgUri : NamespaceNames.MathMlUri, parts[1])
            : document.CreateElement(parts[0]);
        Assert.AreEqual(String.Join("\n", expected), Of(source.ToHtmlFragment(element)));
    }

    /// <summary>
    /// Writes the given nodes in the html5lib dump format.
    /// </summary>
    public static String Of(INodeList nodes)
    {
        var builder = new StringBuilder();

        foreach (var node in nodes)
        {
            Write(builder, node, 0);
        }

        return builder.ToString().TrimEnd('\n');
    }

    private static void Write(StringBuilder builder, INode node, Int32 depth)
    {
        var indent = "| " + new String(' ', depth * 2);

        switch (node)
        {
            case IDocumentType doctype:
                builder.Append(indent).Append("<!DOCTYPE ").Append(doctype.Name);

                if (!String.IsNullOrEmpty(doctype.PublicIdentifier) || !String.IsNullOrEmpty(doctype.SystemIdentifier))
                {
                    builder.Append(" \"").Append(doctype.PublicIdentifier).Append("\" \"").Append(doctype.SystemIdentifier).Append('"');
                }

                builder.Append(">\n");
                break;
            case IElement element:
                var prefix = element.NamespaceUri == NamespaceNames.SvgUri ? "svg " :
                    element.NamespaceUri == NamespaceNames.MathMlUri ? "math " : String.Empty;
                builder.Append(indent).Append('<').Append(prefix).Append(element.LocalName).Append(">\n");
                var attributes = new List<String>();

                foreach (var attribute in element.Attributes)
                {
                    var name = attribute.NamespaceUri == NamespaceNames.XLinkUri ? "xlink " + attribute.LocalName :
                        attribute.NamespaceUri == NamespaceNames.XmlUri ? "xml " + attribute.LocalName :
                        attribute.NamespaceUri == NamespaceNames.XmlNsUri ? "xmlns " + attribute.LocalName :
                        attribute.LocalName;
                    attributes.Add(name + "=\"" + attribute.Value + "\"");
                }

                attributes.Sort(StringComparer.Ordinal);

                foreach (var attribute in attributes)
                {
                    builder.Append("| ").Append(new String(' ', (depth + 1) * 2)).Append(attribute).Append('\n');
                }

                if (element is IHtmlTemplateElement template)
                {
                    builder.Append("| ").Append(new String(' ', (depth + 1) * 2)).Append("content\n");

                    foreach (var child in template.Content.ChildNodes)
                    {
                        Write(builder, child, depth + 2);
                    }
                }
                else
                {
                    foreach (var child in element.ChildNodes)
                    {
                        Write(builder, child, depth + 1);
                    }
                }

                break;
            case IText text:
                builder.Append(indent).Append('"').Append(text.Data).Append("\"\n");
                break;
            case IProcessingInstruction instruction:
                builder.Append(indent).Append("<?").Append(instruction.Target).Append(' ').Append(instruction.Data).Append("?>\n");
                break;
            case IComment comment:
                builder.Append(indent).Append("<!-- ").Append(comment.Data).Append(" -->\n");
                break;
        }
    }
}
