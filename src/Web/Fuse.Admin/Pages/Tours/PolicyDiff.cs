using System.Net;
using System.Text.RegularExpressions;

namespace Fuse.Admin.Pages.Tours;

/// <summary>
/// A tour's own cancellation policy as plain text, one line per paragraph or list item ("• " for list items), with the
/// words it doesn't share with the standard policy wrapped in &lt;mark&gt; (a word-by-word longest common subsequence,
/// so a changed "2 days" to "3 days" marks just the "3").
/// </summary>
public static partial class PolicyDiff
{
    public static string Highlight(string? standardHtml, string? ownHtml)
    {
        var standard = Lines(standardHtml).SelectMany(l => l).ToList();
        var own = Lines(ownHtml);
        var words = own.SelectMany(l => l).ToList();
        var shared = Shared(standard, words);

        var output = new List<string>();
        var index = 0;
        foreach (var line in own)
        {
            var parts = new List<string>();
            foreach (var word in line)
            {
                var text = Encode(word);
                parts.Add(shared[index++] || word == "•" ? text : $"<mark>{text}</mark>");
            }
            output.Add(string.Join(" ", parts));
        }
        return string.Join("<br>", output);
    }

    /// <summary>Which of <paramref name="words"/> are in the longest common subsequence with <paramref name="standard"/>.</summary>
    private static bool[] Shared(List<string> standard, List<string> words)
    {
        var lengths = new int[standard.Count + 1, words.Count + 1];
        for (var i = standard.Count - 1; i >= 0; i--)
        for (var j = words.Count - 1; j >= 0; j--)
            lengths[i, j] = Same(standard[i], words[j]) ? lengths[i + 1, j + 1] + 1 : Math.Max(lengths[i + 1, j], lengths[i, j + 1]);

        var shared = new bool[words.Count];
        for (int i = 0, j = 0; i < standard.Count && j < words.Count;)
        {
            if (Same(standard[i], words[j]))
            {
                shared[j] = true;
                i++;
                j++;
            }
            else if (lengths[i + 1, j] >= lengths[i, j + 1])
                i++;
            else
                j++;
        }
        return shared;
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    /// <summary>Each paragraph or list item's words.</summary>
    private static List<List<string>> Lines(string? html)
    {
        var text = Item().Replace(html ?? "", "\n• ");
        text = Break().Replace(text, "\n");
        text = WebUtility.HtmlDecode(Tag().Replace(text, ""));
        return
        [
            .. text.Split('\n')
                .Select(l => l.Split((char[])[' ', '\t', ' ', '\r'], StringSplitOptions.RemoveEmptyEntries).ToList())
                .Where(l => l.Count > 0 && !(l.Count == 1 && l[0] == "•")),
        ];
    }

    private static string Encode(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    [GeneratedRegex("<li[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex Item();

    [GeneratedRegex("</(p|li|h[1-6]|div)>|<br\\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex Break();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tag();
}
