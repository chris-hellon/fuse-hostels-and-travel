namespace Fuse.Site.Components.Events;

/// <summary>How TripEvents shows the trip's events: a strip of tickets (the basket), a list with Add to calendar (the
/// confirmation), or a few chips (checkout's summary).</summary>
public enum TripEventsLayout
{
    Rail,
    List,
    Chips,
}
