using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace JobCollector.Extraction;

/// <summary>
/// Turns HTML into plain text.
/// </summary>
internal static partial class PlainText
{
    /// <summary>
    /// Returns the text of <paramref name="element"/> in one line.
    /// </summary>
    public static string InOneLine(IElement element) => Whitespace().Replace(element.TextContent, " ").Trim();

    /// <summary>
    /// Returns the text of <paramref name="element"/> with its paragraphs and line breaks. List items start with "- ".
    /// </summary>
    public static string WithLines(IElement element)
    {
        var text = new StringBuilder();
        AppendChildren(text, element);

        var withoutOuterSpaces = SpacesAroundLineBreak().Replace(text.ToString(), "\n");

        return SeveralEmptyLines().Replace(withoutOuterSpaces, "\n\n").Trim();
    }

    private static void AppendChildren(StringBuilder text, INode parent)
    {
        foreach (var node in parent.ChildNodes)
            Append(text, node);
    }

    private static void Append(StringBuilder text, INode node)
    {
        if (node is IText textNode)
        {
            text.Append(Whitespace().Replace(textNode.Data, " "));
            return;
        }

        if (node is not IElement element)
            return;

        var (before, after) = SeparatorsOf(element.LocalName);
        text.Append(before);
        AppendChildren(text, element);
        text.Append(after);
    }

    private static (string Before, string After) SeparatorsOf(string elementName) => elementName switch
    {
        "br" => ("\n", string.Empty),
        "li" => ("\n- ", string.Empty),
        "div" => ("\n", "\n"),
        "p" or "ul" or "ol" or "h1" or "h2" or "h3" or "h4" or "h5" or "h6" => ("\n\n", "\n\n"),
        _ => (string.Empty, string.Empty),
    };

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@" *\n *")]
    private static partial Regex SpacesAroundLineBreak();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex SeveralEmptyLines();
}
