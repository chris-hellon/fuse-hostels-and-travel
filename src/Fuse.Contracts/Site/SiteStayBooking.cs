namespace Fuse.Contracts.Site;

// Booking a stay on the website alongside tours (Site:HostelBooking = Basket): a hostel's rooms and rates for a stay, and
// the tours departing during it. Read from Cloudbeds; nothing is reserved here.

/// <summary>
/// One of a room type's rates for the stay, as Cloudbeds' booking page offers it: its public name ("Standard rate" for the
/// default), the price for the whole stay and a night (a bed in a dorm, a room in a private room), and for a discounted
/// rate the standard price a night and how much off it is.
/// </summary>
public sealed record SiteStayRate(string RateId, string Name, decimal StayPrice, decimal NightPrice, decimal? StandardNightPrice, int? PercentOff);

/// <summary>
/// A room type for the stay: how many rooms (a dorm: beds) are left, shared by its rates, which are cheapest first. A
/// type with none left has no rates (sold out for the dates).
/// </summary>
public sealed record SiteStayRoomType(string RoomTypeId, string Name, bool Private, int MaxGuests, int Left, string? Description, string? Photo,
    IReadOnlyList<SiteStayRate> Rates);

/// <summary>A hostel's rooms for a stay, or why there are none (<see cref="Problem"/>: Cloudbeds not answering, dates, currency).</summary>
public sealed record SiteStayOptions(DefaultIdType HostelId, string HostelName, string HostelSlug, DateOnly CheckIn, DateOnly CheckOut, int Nights,
    IReadOnlyList<SiteStayRoomType> Rooms, string? Problem);

[Get("site/hostels/{HostelId}/stay"), Public]
public sealed record GetSiteStayOptions(DefaultIdType HostelId, DateOnly CheckIn, DateOnly CheckOut) : IQuery<SiteStayOptions>;

/// <summary>A tour from the hostel with its departures during a stay (from check-in day to the day before check-out).</summary>
/// <remarks><see cref="ShortDescription"/> and <see cref="Duration"/> ("4 hours") are shown on the card, so guests needn't leave the page.</remarks>
public sealed record SiteStayTour(DefaultIdType TourId, string Name, string Slug, string? ImagePath, IReadOnlyList<SiteDeparture> Departures,
    string? ShortDescription = null, string? Duration = null);

/// <summary>The hostel's tours (as its page lists them) departing during the stay, with places left, in the Tours page's order.</summary>
[Get("site/hostels/{HostelId}/stay/tours"), Public]
public sealed record ListSiteStayTours(DefaultIdType HostelId, DateOnly CheckIn, DateOnly CheckOut) : IQuery<IReadOnlyList<SiteStayTour>>;
