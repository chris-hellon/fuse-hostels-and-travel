namespace Fuse.Admin.Pages.Events;

/// <summary>One event date on the Events calendar.</summary>
public sealed class EventCalendarItem
{
    public DefaultIdType EventId { get; init; }
    public string Text { get; init; } = "";
    public DateTime Start { get; init; }
    public DateTime? End { get; init; }
    public bool AllDay { get; init; }
    public string? Colour { get; init; }
    public string? CategoryName { get; init; }
}
