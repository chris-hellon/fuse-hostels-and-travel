namespace Fuse.Site.Components.Sections;

/// <summary>
/// A page header's name (HostelHero's styles, _hostel-page.scss) is sized by what it says: short ones big, longer ones
/// smaller, never so big its longest word won't fit whole. This gives the stylesheet its length and that word's.
/// </summary>
public static class HeroTitle
{
    /// <summary>
    /// "--longest: 14; --length: 31; --lines: 3" for "SUNRISE STAND UP PADDLEBOARDING": the lines it may take grow with its
    /// length (two for a short name, four for a long guide title; one more on phones).
    /// </summary>
    public static string Style(string? title)
    {
        var words = (title ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var length = string.Join(' ', words).Length;
        var lines = length switch { <= 20 => 2, <= 40 => 3, _ => 4 };
        return $"--longest: {Math.Max(6, words.Select(w => w.Length).DefaultIfEmpty(0).Max())}; --length: {Math.Max(12, length)}; --lines: {lines}";
    }
}
