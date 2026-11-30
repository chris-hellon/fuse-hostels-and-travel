using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Fuse.Contracts.Site;

namespace Fuse.Site.Components.Events;

/// <summary>
/// How an event date reads on the What's On sections (the events page's week and the home page's): its times, where,
/// its date tile's colours, and whether it can be booked.
/// </summary>
public static partial class EventDisplay
{
    /// <summary>An event's tile colour when it hasn't one of its own.</summary>
    public const string DefaultColour = "#e173a6";

    public static string Colour(string? colour) => string.IsNullOrWhiteSpace(colour) ? DefaultColour : colour;

    /// <summary>The tile in the event's colour, its text dark or white (whichever reads on it).</summary>
    public static string TileStyle(string? colour)
    {
        var background = Colour(colour);
        var light = true;
        var hex = background.TrimStart('#');
        if (hex.Length == 6 && int.TryParse(hex, NumberStyles.HexNumber, null, out var rgb))
            light = 0.299 * (rgb >> 16 & 255) + 0.587 * (rgb >> 8 & 255) + 0.114 * (rgb & 255) > 150;
        return $"background: {background}; color: {(light ? "#090511" : "#fff")}";
    }

    /// <summary>"7 - 10 PM", "7:30 - 10 PM", "11 AM - 2 PM", "7 PM" (no end), "All day".</summary>
    public static string Time(SiteEventOccurrence o)
    {
        if (o.AllDay)
            return "All day";
        static string Clock(DateTime t) => (t.Hour % 12 == 0 ? 12 : t.Hour % 12) + (t.Minute == 0 ? "" : $":{t.Minute:00}");
        static string Half(DateTime t) => t.Hour < 12 ? "AM" : "PM";
        if (o.End <= o.Start)
            return $"{Clock(o.Start)} {Half(o.Start)}";
        return Half(o.Start) == Half(o.End) && o.End.Date == o.Start.Date
            ? $"{Clock(o.Start)} - {Clock(o.End)} {Half(o.End)}"
            : $"{Clock(o.Start)} {Half(o.Start)} - {Clock(o.End)} {Half(o.End)}";
    }

    /// <summary>An event's times on a day: "12 - 1 PM, 5 - 6 PM & 6:30 - 7 PM".</summary>
    public static string Times(IEnumerable<SiteEventOccurrence> sameDay)
    {
        var parts = sameDay.Select(Time).Distinct().ToList();
        return parts.Count <= 1 ? string.Concat(parts) : $"{string.Join(", ", parts.Take(parts.Count - 1))} & {parts[^1]}";
    }

    public static string Where(SiteEventOccurrence o) =>
        o.AllHostels || o.Hostels.Count == 0 ? "All hostels" : string.Join(", ", o.Hostels);

    /// <summary>Booked online as a tour, on a date still to come with a departure that isn't full.</summary>
    public static bool Bookable(SiteEventOccurrence o) =>
        o.Booking is { Online: true } && o.Date is { DepartureId: not null, SoldOut: false } && o.Start >= EventDates.Now;

    public static string BookText(SiteEventOccurrence o) =>
        EventDates.PriceText(o.Booking, o.Date) is { } price ? $"Book · {price}" : "Book";

    /// <summary>The iCal feed for one event (a server route: link to it with target="_top").</summary>
    public static string CalendarLink(SiteEventOccurrence o) => $"/events/calendar.ics?eventId={o.EventId}";

    /// <summary>A night at a hostel: the server route that hands over to its booking engine (link to it with target="_top").</summary>
    public static string StayLink(SiteLink hostel, DateTime night) =>
        $"/hostel-booking/{hostel.Slug}?checkin={night:yyyy-MM-dd}&checkout={night.AddDays(1):yyyy-MM-dd}";

    /// <summary>Events on every day of <paramref name="days"/> days (happy hour, free drinks): chips, not a row each day.</summary>
    public static IReadOnlySet<DefaultIdType> Nightly(IEnumerable<SiteEventOccurrence> occurrences, int days = 7) =>
        occurrences.GroupBy(o => o.EventId).Where(g => g.Select(o => o.Start.Date).Distinct().Count() >= days).Select(g => g.Key).ToHashSet();

    /// <summary>The every-night chips: each nightly event once, with its times of day.</summary>
    public static IReadOnlyList<(string Name, string Times, string Url, string? Colour)> NightlyChips(IEnumerable<SiteEventOccurrence> occurrences, IReadOnlySet<DefaultIdType> nightly) =>
        [.. occurrences.Where(o => nightly.Contains(o.EventId)).GroupBy(o => o.EventId)
            .Select(g => (g.First().Name,
                Times: string.Join(", ", g.Where(o => !o.AllDay).Select(o => o.Start.ToString("HH:mm")).Distinct().Order()),
                g.First().Url, g.First().Colour))
            .OrderBy(c => c.Times.Length == 0 ? "" : c.Times).ThenBy(c => c.Name)];

    /// <summary>An event's short description as one line of plain text, at most <paramref name="max"/> characters.</summary>
    public static string Summary(string? html, int max = 110)
    {
        var text = WhiteSpace().Replace(WebUtility.HtmlDecode(Tags().Replace(html ?? "", " ")), " ").Trim();
        return text.Length > max ? text[..max].TrimEnd() + "…" : text;
    }

    /// <summary>A name without its emoji (the day cards, where they push long names onto more lines).</summary>
    public static string WithoutEmoji(string name)
    {
        var text = Emoji().Replace(name, "");
        text = WhiteSpace().Replace(text, " ").Trim();
        return text.Length > 0 ? text : name;
    }

    // Pictographs, symbols and the joiners and variation selectors that build them.
    [GeneratedRegex(@"[\p{So}\p{Cs}\u200D\uFE0E\uFE0F]")]
    private static partial Regex Emoji();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpace();
}
