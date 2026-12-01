using System.Text.RegularExpressions;

namespace Fuse.Site.Components.Tours;

/// <summary>
/// A tour's description as staff write it (the admin's rich-text editor), marked up so the page can style each part by
/// what it is (_tour-page.scss), which CSS alone can't tell (it can't see the plain text around a bold phrase):
/// <list type="bullet">
/// <item>the first paragraph (<c>tour-story__opener</c>, or <c>tour-story__intro</c> when it's long);</item>
/// <item>a bold line heading what follows, "OVERVIEW:" or "Day 1" (<c>tour-story__label</c>); any other bold-only line
/// (<c>tour-story__strong</c>); an italic-only one (<c>tour-story__note</c>); one leading with a bold phrase
/// (<c>tour-story__lead</c>);</item>
/// <item>the itinerary, however it's written (a list, paragraphs, or "Day 1" headings with paragraphs under them), as one
/// numbered list (<c>tour-story__steps</c>), each step's bold phrase or day <c>tour-story__step</c>. It runs from a
/// heading naming it ("ITINERARY:") to the next heading or a closing note.</item>
/// </list>
/// Everything else stays as written.
/// </summary>
public static partial class TourStory
{
    private sealed record Block(string Tag, string Body, string Html)
    {
        public string Text => Tags().Replace(Body, "").Trim();
        public bool IsList => Tag is "ol" or "ul";
        public bool IsHeading => Tag.Length == 2 && Tag[0] == 'h';
    }

    public static string Mark(string? html)
    {
        // Pasted text brings its own colours ("color: rgb(0, 0, 0)"), which would beat the page's.
        var text = InlineStyles().Replace(EditorMarkers().Replace(html ?? "", ""), "");
        text = EmptyParagraphs().Replace(text, "");
        var blocks = Blocks().Matches(text)
            .Select(m => new Block(m.Groups["tag"].Value.ToLowerInvariant(), m.Groups["body"].Value, m.Value))
            .ToList();
        if (blocks.Count == 0)
            return text;

        var output = new List<string>();
        for (var i = 0; i < blocks.Count; i++)
        {
            output.Add(Plain(blocks[i], i == 0));
            if (IsItineraryHeading(blocks[i]))
                i = Itinerary(blocks, i + 1, output) - 1;
        }
        return string.Concat(output);
    }

    /// <summary>A block outside the itinerary, marked by what it is.</summary>
    private static string Plain(Block block, bool first)
    {
        if (block.Tag != "p")
            return block.Html;
        var kind = first ? (block.Text.Length <= 220 ? "tour-story__opener" : "tour-story__intro")
            : OnlyBold().Match(block.Body) is { Success: true } bold
                ? (Label(bold.Groups["text"].Value) ? "tour-story__label" : "tour-story__strong")
            : OnlyItalic().IsMatch(block.Body) ? "tour-story__note"
            : LeadBold().IsMatch(block.Body) ? "tour-story__lead"
            : null;
        return kind is null ? $"<p>{block.Body}</p>" : $"<p class=\"{kind}\">{block.Body}</p>";
    }

    /// <summary>
    /// The itinerary's blocks from <paramref name="start"/> as numbered steps; returns where it ended. A "Day 1" line
    /// starts a step and the paragraphs under it are that step's; otherwise each list item and paragraph is a step (a
    /// short line straight after the heading, "Explore Hoi An with…", stays an introduction).
    /// </summary>
    private static int Itinerary(List<Block> blocks, int start, List<string> output)
    {
        var steps = new List<(string? Title, List<string> Body)>();
        var i = start;
        for (; i < blocks.Count; i++)
        {
            var block = blocks[i];
            if (block.IsHeading || IsNote(block))
                break;
            if (block.IsList)
            {
                foreach (Match item in Items().Matches(block.Body))
                    steps.Add(Split(item.Groups["body"].Value));
                continue;
            }
            if (OnlyBold().Match(block.Body) is { Success: true } bold)
            {
                var title = bold.Groups["text"].Value.Trim();
                if (!Day().IsMatch(title))
                    break; // "Enquire with our travel staff…": the itinerary's over
                steps.Add((title.TrimEnd(':'), []));
                continue;
            }
            if (steps.Count > 0 && steps[^1].Title is { } day && Day().IsMatch(day))
            {
                steps[^1].Body.Add(block.Body); // the day's text
                continue;
            }
            if (steps.Count == 0 && i == start && block.Text.Length <= 100 && Remaining(blocks, i) >= 3 && !LeadBold().IsMatch(block.Body))
            {
                output.Add($"<p class=\"tour-story__lead-in\">{block.Body}</p>");
                continue;
            }
            steps.Add(Split(block.Body));
        }

        if (steps.Count > 0)
        {
            output.Add("<ol class=\"tour-story__steps\">");
            foreach (var (title, body) in steps)
            {
                var text = string.Join("<br><br>", body.Where(b => b.Trim().Length > 0));
                var head = title is null ? "" : $"<strong class=\"tour-story__step{(Day().IsMatch(title) ? " is-day" : "")}\">{title}</strong>";
                output.Add($"<li>{head}{text}</li>");
            }
            output.Add("</ol>");
        }
        return i;
    }

    /// <summary>A step's bold opening phrase (its title) and the rest.</summary>
    private static (string? Title, List<string> Body) Split(string html) =>
        OnlyBold().Match(html) is { Success: true } b ? (b.Groups["text"].Value.Trim(), [])
        : Step().Match(html) is { Success: true } m ? (m.Groups[1].Value, [m.Groups[2].Value])
        : (null, [html]);

    private static int Remaining(List<Block> blocks, int i) =>
        blocks.Skip(i + 1).TakeWhile(b => !b.IsHeading && !IsNote(b)).Sum(b => b.IsList ? Items().Matches(b.Body).Count : 1);

    /// <summary>"ITINERARY:", "Ha Giang Loop tour itinerary:" (a heading, or a bold line).</summary>
    private static bool IsItineraryHeading(Block block) =>
        (block.IsHeading || OnlyBold().IsMatch(block.Body)) && block.Text.Length <= 60
        && block.Text.Contains("itinerary", StringComparison.OrdinalIgnoreCase);

    /// <summary>What closes an itinerary: an italic note, or "*Itinerary subject to change".</summary>
    private static bool IsNote(Block block) =>
        block.Tag == "p" && (OnlyItalic().IsMatch(block.Body) || block.Text.StartsWith('*'));

    /// <summary>Ends with a colon, names a day, or is a short line in capitals ("ITINERARY").</summary>
    private static bool Label(string text) =>
        LabelPattern().IsMatch(text) || (text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).Length <= 3 && text == text.ToUpperInvariant() && text.Any(char.IsLetter));

    // The editor's own list markers, and the empty paragraphs staff leave as spacing (the page spaces it).
    [GeneratedRegex(@"<span class=""ql-ui""[^>]*></span>")]
    private static partial Regex EditorMarkers();

    [GeneratedRegex(@"\s(?:style|dir)=""[^""]*""", RegexOptions.IgnoreCase)]
    private static partial Regex InlineStyles();

    [GeneratedRegex(@"<p[^>]*>(?:\s|&nbsp;|<br\s*/?>)*</p>", RegexOptions.IgnoreCase)]
    private static partial Regex EmptyParagraphs();

    [GeneratedRegex(@"<(?<tag>p|h[1-6]|ol|ul|blockquote|div)\b[^>]*>(?<body>.*?)</\k<tag>>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Blocks();

    /// <summary>Nothing but one bold run (and spaces, a line break).</summary>
    [GeneratedRegex(@"^\s*<strong[^>]*>(?<text>[^<]+)</strong>\s*(?:<br\s*/?>)?\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex OnlyBold();

    [GeneratedRegex(@"(?::\s*$)|(?:^\s*day\b)", RegexOptions.IgnoreCase)]
    private static partial Regex LabelPattern();

    [GeneratedRegex(@"^\s*day\b", RegexOptions.IgnoreCase)]
    private static partial Regex Day();

    /// <summary>Nothing but one italic run.</summary>
    [GeneratedRegex(@"^\s*<em[^>]*>[^<]+</em>\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex OnlyItalic();

    /// <summary>Starts with a bold run, more text after it.</summary>
    [GeneratedRegex(@"^\s*<strong[^>]*>[^<]+</strong>\s*\S", RegexOptions.IgnoreCase)]
    private static partial Regex LeadBold();

    [GeneratedRegex(@"<li[^>]*>(?<body>.*?)</li>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Items();

    /// <summary>A bold phrase, then the rest of the item.</summary>
    [GeneratedRegex(@"^\s*<strong[^>]*>([^<]+)</strong>(.*)$", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Step();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();
}
