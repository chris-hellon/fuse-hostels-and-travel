using Fuse.Admin.Components.Forms;
using Fuse.Contracts.Tours;

namespace Fuse.Admin.Pages.Tours;

/// <summary>
/// A starting booking confirmation email made from the tour's own fields (the Booking step's Generate from the tour): its
/// meeting point, duration, know before you go, what's included and cancellation policy, each only when it has one. Staff
/// change it as they like afterwards; nothing keeps it in step with the fields.
/// </summary>
public static class TourEmailDraft
{
    /// <param name="pickups">Every hostel's meeting point (the tour's pick up hostels are picked from these).</param>
    /// <param name="standardPolicy">Used when the tour has no policy of its own.</param>
    public static string Compose(TourInput tour, IReadOnlyList<PickupAddress> pickups, string? standardPolicy)
    {
        var parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(tour.MeetingPoint))
            parts.Add(Line("Meeting point:", Encode(tour.MeetingPoint)));
        else if (pickups.Where(p => tour.PickupPropertyIds.Contains(p.PropertyId)).Select(p => p.MeetingPoint).ToList() is { Count: > 0 } hostels)
            parts.Add(hostels.Count == 1
                ? Line("Meeting point:", Encode(hostels[0]))
                : Line("Meeting point:", "the hostel you're picked up from") + $"<ul>{string.Concat(hostels.Select(h => $"<li>{Encode(h)}</li>"))}</ul>");

        if (Duration(tour) is { } duration)
            parts.Add(Line("Duration:", duration));

        Section(parts, "Know before you go", tour.ImportantInformation);
        Section(parts, "What's included", tour.WhatsIncluded);
        Section(parts, "Cancellation policy", ContentSection.HasVisibleText(tour.CancellationPolicy) ? tour.CancellationPolicy : standardPolicy);

        return string.Concat(parts);
    }

    private static string Line(string label, string html) => $"<p><strong>{label}</strong> {html}</p>";

    private static void Section(List<string> parts, string heading, string? html)
    {
        if (ContentSection.HasVisibleText(html))
            parts.Add($"<p><strong>{heading}</strong></p>{html!.Trim()}");
    }

    /// <summary>"3 days, 2 nights", "4.5 hours" (each as typed on Basic Information, e.g. "1-1.5 hours").</summary>
    private static string? Duration(TourInput tour)
    {
        static string? Part(string? value, string unit) =>
            string.IsNullOrWhiteSpace(value) || value.Trim() == "0" ? null : $"{value.Trim()} {unit}{(value.Trim() == "1" ? "" : "s")}";
        var parts = new[] { Part(tour.DayDuration, "day"), Part(tour.NightDuration, "night"), Part(tour.HourDuration, "hour") }.OfType<string>().ToList();
        return parts.Count == 0 ? null : Encode(string.Join(", ", parts));
    }

    /// <summary>Escapes only what HTML needs (accented and Vietnamese letters stay as typed).</summary>
    private static string Encode(string text) =>
        text.Trim().Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
}
