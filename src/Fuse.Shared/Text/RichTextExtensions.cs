using System.Net;
using System.Text.RegularExpressions;

namespace Fuse.Shared.Text;

public static partial class RichTextExtensions
{
    /// <summary>Rich-text editors emit an empty paragraph for "no content"; treat it as empty.</summary>
    public static string? NormalizeRichText(this string? value) =>
        value == "<p><br></p>" ? string.Empty : value?.Replace("<p><br></p>", "");

    /// <summary>
    /// Rich text as one line of plain text (tags dropped, entities decoded, spaces collapsed), for summaries with no
    /// room for formatting. Blazor encodes it when shown, so nothing in it can run.
    /// </summary>
    public static string ToPlainText(this string? html) =>
        WhiteSpace().Replace(WebUtility.HtmlDecode(Tags().Replace(BlockTags().Replace(html ?? "", " "), "")), " ").Trim();

    // Paragraphs, line breaks, list items… separate words; inline tags (bold, links) don't.
    [GeneratedRegex(@"</?(?:p|br|div|li|ul|ol|h[1-6]|tr|td|th|blockquote)\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex BlockTags();

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpace();
}
