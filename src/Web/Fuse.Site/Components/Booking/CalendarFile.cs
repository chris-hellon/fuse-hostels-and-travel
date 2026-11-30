using System.Text;

namespace Fuse.Site.Components.Booking;

/// <summary>
/// An "Add to calendar" link for a booked tour: an iCalendar (.ics) file as a data URL, which Apple, Google and Outlook
/// calendars all open. Times are the business's own (Vietnam, UTC+7 all year).
/// </summary>
public static class CalendarFile
{
    private const string TimeZone = "Asia/Ho_Chi_Minh";

    public static string DataUrl(string title, DateTime start, DateTime? end, string? location, string description, string uid)
    {
        var finish = end is { } e && e > start ? e : start.AddHours(2);
        var ics = new StringBuilder()
            .Append("BEGIN:VCALENDAR\r\nVERSION:2.0\r\nPRODID:-//Fuse Hostels & Travel//Bookings//EN\r\nCALSCALE:GREGORIAN\r\n")
            .Append($"BEGIN:VTIMEZONE\r\nTZID:{TimeZone}\r\nBEGIN:STANDARD\r\nDTSTART:19700101T000000\r\nTZOFFSETFROM:+0700\r\nTZOFFSETTO:+0700\r\nTZNAME:ICT\r\nEND:STANDARD\r\nEND:VTIMEZONE\r\n")
            .Append("BEGIN:VEVENT\r\n")
            .Append($"UID:{uid}@fusehostelsandtravel.com\r\n")
            .Append($"DTSTAMP:{DateTime.UtcNow:yyyyMMdd'T'HHmmss'Z'}\r\n")
            .Append($"DTSTART;TZID={TimeZone}:{start:yyyyMMdd'T'HHmmss}\r\n")
            .Append($"DTEND;TZID={TimeZone}:{finish:yyyyMMdd'T'HHmmss}\r\n")
            .Append($"SUMMARY:{Escape(title)}\r\n");
        if (!string.IsNullOrWhiteSpace(location))
            ics.Append($"LOCATION:{Escape(location)}\r\n");
        ics.Append($"DESCRIPTION:{Escape(description)}\r\n")
            .Append("END:VEVENT\r\nEND:VCALENDAR\r\n");
        return "data:text/calendar;charset=utf-8," + Uri.EscapeDataString(ics.ToString());
    }

    /// <summary>A safe file name for the download ("bamboo-boats-cooking-class.ics").</summary>
    public static string FileName(string title)
    {
        var slug = new string(title.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray());
        while (slug.Contains("--"))
            slug = slug.Replace("--", "-");
        return $"{slug.Trim('-')}.ics";
    }

    private static string Escape(string text) =>
        text.Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace("\r\n", "\\n").Replace("\n", "\\n");
}
