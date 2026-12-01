namespace Fuse.Contracts.Site;

/// <summary>A published tour's page (legacy Tour/Index): what it is, how long, its web prices and pick-up points.</summary>
public sealed record SiteTour
{
    public DefaultIdType Id { get; init; }
    public string Name { get; init; } = "";
    public string Slug { get; init; } = "";
    /// <summary>
    /// Published (in the tours list and sitemap). A hidden tour that an event is booked as can still be booked from its
    /// page, which search engines are asked not to index.
    /// </summary>
    public bool Listed { get; init; } = true;
    public string? ImagePath { get; init; }
    /// <summary>The page heading (legacy: the tour's H1, else its name) and optional subheading.</summary>
    public string Heading { get; init; } = "";
    public string? SubHeading { get; init; }
    /// <summary>Rich text (HTML).</summary>
    public string? Description { get; init; }
    /// <summary>"2 Days 1 Night", "4 Hours" (legacy's wording).</summary>
    public string Duration { get; init; } = "";
    /// <summary>Prices bookable on the website.</summary>
    public IReadOnlyList<SiteTourPrice> Prices { get; init; } = [];
    /// <summary>Hostels it picks up from (their names), in name order.</summary>
    public IReadOnlyList<string> Pickups { get; init; } = [];
    /// <summary>Opened from a staff member's booking QR code: their first name (the booking is credited to them).</summary>
    public string? StaffName { get; init; }
    /// <summary>The tour's category ("Hoi An Tours"), for its tag.</summary>
    public string? CategoryName { get; init; }
    /// <summary>The tour's (first) location ("Hoi An"): "More Hoi An tours", "Staying in Hoi An?".</summary>
    public string? LocationName { get; init; }
    /// <summary>What's included, an item each (from the tour's list, else its lines).</summary>
    public IReadOnlyList<string> Included { get; init; } = [];
    /// <summary>
    /// Where guests meet (plain text): the tour's own meeting point, else each pick up hostel's name and address. The
    /// booking confirmation email's text is never on the website.
    /// </summary>
    public IReadOnlyList<string> MeetingPoints { get; init; } = [];
    /// <summary>The meeting points are the pick up hostels' addresses (so each can link to a map), not the tour's own words.</summary>
    public bool MeetingAtHostels { get; init; }
    /// <summary>Know before you go: what to wear or bring (HTML).</summary>
    public string? KnowBeforeYouGo { get; init; }
    /// <summary>Its day-by-day plans, in order.</summary>
    public IReadOnlyList<SiteItinerary> Itineraries { get; init; } = [];
    public string? Phone { get; init; }
    /// <summary>"Up to 50"; null without a real limit.</summary>
    public string? GroupSize { get; init; }
    /// <summary>The tour's gallery, in order (the page shows it when there's more than one).</summary>
    public IReadOnlyList<string> Images { get; init; } = [];
    /// <summary>
    /// What's not included, additional information, the cancellation policy (its own, else the standard one) and, for a
    /// tour needing a waiver, its terms: those filled in.
    /// </summary>
    public IReadOnlyList<SiteTourInfo> MoreInfo { get; init; } = [];
    /// <summary>Other published tours in its location (else its category), up to three.</summary>
    public IReadOnlyList<SiteTourCard> MoreTours { get; init; } = [];
    /// <summary>Hostels in its location that stays can be booked at (with Site:HostelBooking = Basket).</summary>
    public IReadOnlyList<SiteStayHostel> StayHostels { get; init; } = [];
    /// <summary>SEO: the tour's own values, over its "Tours - {name}" page record's.</summary>
    public PageSeo Seo { get; init; } = new();
}

public sealed record SiteTourPrice(DefaultIdType Id, string Title, decimal Price);

/// <summary>A titled part of a tour's information (HTML).</summary>
public sealed record SiteTourInfo(string Title, string Html);

/// <summary>One of a tour's itineraries ("Half day"): its title, introduction (HTML) and sections in order.</summary>
public sealed record SiteItinerary(string Header, string? Title, string? Introduction, IReadOnlyList<SiteItinerarySection> Sections);

/// <summary>A part of an itinerary ("Day 1"): its description and highlights (HTML) and photos.</summary>
public sealed record SiteItinerarySection(string Title, string? SubTitle, string? Description, string? Highlights, IReadOnlyList<string> Images)
{
    // Records compare lists by reference: equal when the photos are too.
    public bool Equals(SiteItinerarySection? other) => other is not null && Title == other.Title && SubTitle == other.SubTitle
        && Description == other.Description && Highlights == other.Highlights && Images.SequenceEqual(other.Images);

    public override int GetHashCode() => HashCode.Combine(Title, SubTitle, Description, Highlights);
}

/// <summary>Another tour to suggest: its card, and its lowest web price.</summary>
public sealed record SiteTourCard(DefaultIdType Id, string Name, string Slug, string? ImagePath, string? ShortDescription, decimal? FromPrice);

/// <summary>A hostel a tour's guests can stay at, connected to Cloudbeds.</summary>
public sealed record SiteStayHostel(DefaultIdType Id, string Name, string Slug, string? ImagePath);

[Get("site/tours/{Slug}"), Public]
public sealed record GetSiteTour(string Slug, DefaultIdType? StaffId = null) : IQuery<SiteTour>;

/// <summary>A departure visitors can book: when, its price, and how many places are left (0 = sold out).</summary>
public sealed record SiteDeparture(DefaultIdType Id, DateTime Start, DateTime End, string PriceTitle, decimal Price, int AvailableSpaces);

/// <summary>A published tour's departures still to come at website prices, soonest first (live: never cached).</summary>
[Get("site/tours/{TourId}/departures"), Public]
public sealed record ListSiteTourDepartures(DefaultIdType TourId, DefaultIdType? StaffId = null) : IQuery<IReadOnlyList<SiteDeparture>>;

// Staff booking QR codes (legacy's /tours/staff-booking/{tour}/{staff}): a staff member's code opens a tour's page with
// StaffId, which (for a real, active staff member, not a supplier) also offers tours shown only by QR code and in-house
// prices, as legacy did, and credits the booking to them.
