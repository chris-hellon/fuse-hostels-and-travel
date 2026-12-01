namespace Fuse.Site.Components.Sections;

/// <summary>
/// Wording that follows the hostels the site has live (one now; more later), so no page names a hostel that isn't
/// open or says "hostels" for one.
/// </summary>
public static class HostelWords
{
    /// <summary>"Hoi An Old Town", "Hoi An Old Town &amp; Nha Trang", "A, B &amp; C".</summary>
    public static string And(IReadOnlyList<string> names) => names.Count switch
    {
        0 => "",
        1 => names[0],
        _ => $"{string.Join(", ", names.Take(names.Count - 1))} & {names[^1]}",
    };

    /// <summary>"hostel" or "hostels".</summary>
    public static string Hostels(int count) => count == 1 ? "hostel" : "hostels";

    /// <summary>"Staying at the Hoi An Old Town Hostel? We've got your adventure covered." (or every hostel, by name).</summary>
    public static string Adventure(IReadOnlyList<string> names) => names.Count switch
    {
        0 => "Staying with us? We've got your adventure covered.",
        1 => $"Staying at the {names[0]} Hostel? We've got your adventure covered.",
        _ => $"Whether you're staying at our {And(names)} hostels, we've got your adventure covered.",
    };
}
