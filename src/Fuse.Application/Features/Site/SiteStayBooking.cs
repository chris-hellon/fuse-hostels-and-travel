using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Fuse.Application.Common.Cloudbeds;
using Fuse.Application.Common.Time;
using Fuse.Contracts.Site;

namespace Fuse.Application.Features.Site;

/// <summary>
/// A hostel's rooms and rates for a stay, from its Cloudbeds account (read only): every rate Cloudbeds' booking page
/// offers (getAvailableRoomTypes), each room type's beds or rooms left (shared by its rates), and the types it has none
/// of (getRoomTypes) as sold out. Kept for a few minutes per hostel and dates, as Stay the night; a Cloudbeds failure
/// for a couple. The basket's quote prices its stay from the same answer.
/// </summary>
internal static partial class SiteStayPricing
{
    public const string Unavailable = "Prices aren't available right now. Please try again shortly.";
    public const string NotUsd = "Booking this hostel online isn't available yet.";
    public const string BadDates = "Choose your check-in and check-out dates.";
    public const string NotOffered = "Booking a stay online isn't available yet.";
    public const string Gone = "This hostel can't be booked online any more.";
    public const string StandardRate = "Standard rate";
    /// <summary>How far ahead stays are offered (Cloudbeds' rates rarely go further).</summary>
    private const int MaxDaysAhead = 400;

    public static string CacheKey(DefaultIdType hostelId, DateOnly checkIn, DateOnly checkOut) =>
        $"site:stay:{hostelId}:{checkIn:yyyyMMdd}-{checkOut:yyyyMMdd}";

    /// <param name="offered">Site:HostelBooking = Basket: otherwise Cloudbeds isn't asked at all (no public way to spend its rate limit).</param>
    public static async Task<SiteStayOptions> LoadAsync(IAppDbContext db, ICloudbedsClient cloudbeds, IMemoryCache memory, IBusinessClock clock,
        ILogger logger, bool offered, DefaultIdType hostelId, DateOnly checkIn, DateOnly checkOut, CancellationToken cancellationToken)
    {
        var hostel = await db.Properties.AsNoTracking()
            .Where(p => p.Id == hostelId && p.PublishToSite == true && p.CloudbedsPropertyId != null && p.CloudbedsApiKey != null)
            .Select(p => new { p.Name, p.UrlSlug, p.CloudbedsPropertyId, p.CloudbedsApiKey })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Hostel not found.");
        var nights = checkOut.DayNumber - checkIn.DayNumber;
        var stay = new SiteStayOptions(hostelId, hostel.Name, SiteCache.Slug(hostel.UrlSlug, hostel.Name), checkIn, checkOut, Math.Max(0, nights), [], null);
        if (!offered)
            return stay with { Problem = NotOffered };
        var today = DateOnly.FromDateTime(clock.Today);
        if (nights < 1 || nights > ListSiteStays.MaxNights || checkIn < today || checkIn > today.AddDays(MaxDaysAhead))
            return stay with { Problem = BadDates };

        var key = CacheKey(hostelId, checkIn, checkOut);
        if (memory.TryGetValue(key, out SiteStayOptions? cached) && cached is not null)
            return cached;

        SiteStayOptions result;
        try
        {
            // Not the caller's token: the answer is kept for everyone.
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var free = await cloudbeds.ListAvailableRoomTypesAsync(hostel.CloudbedsPropertyId!, hostel.CloudbedsApiKey!, checkIn, checkOut, timeout.Token);
            if (!free.Answered)
                throw new HttpRequestException("Cloudbeds replied without an answer"); // as a failure: briefly, not "all sold out" for minutes
            IReadOnlyList<CloudbedsRoomTypeDetails> types;
            try
            {
                types = await cloudbeds.ListRoomTypesAsync(hostel.CloudbedsPropertyId!, hostel.CloudbedsApiKey!, timeout.Token);
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                types = []; // photos and sold-out types are extras: the rates still stand
            }
            result = free.CurrencyCode is { Length: > 0 } currency && !currency.Equals("USD", StringComparison.OrdinalIgnoreCase)
                ? stay with { Problem = NotUsd }
                : stay with { Rooms = Rooms(free, types, nights) };
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            logger.LogWarning(e, "Cloudbeds didn't give {Hostel}'s rooms for {CheckIn} to {CheckOut}", hostel.Name, checkIn, checkOut);
            memory.Set(key, stay with { Problem = Unavailable }, ListSiteRoomsHandler.RetryAfter);
            return stay with { Problem = Unavailable };
        }
        memory.Set(key, result, ListSiteStaysHandler.Lifetime);
        return result;
    }

    /// <summary>
    /// The basket's stay against what Cloudbeds offers now: each line's rate must still be there, and a type's lines
    /// together (its rates share the beds) within what's left. A private room's guests are kept within its size.
    /// </summary>
    internal static BasketStayQuote Quote(SiteStayOptions options, BasketStayRequest stay)
    {
        var lines = stay.Rooms.Where(r => r.Quantity > 0).ToList();
        var types = options.Rooms.ToDictionary(r => r.RoomTypeId, StringComparer.OrdinalIgnoreCase);
        var rooms = lines.Select(line =>
        {
            var type = types.GetValueOrDefault(line.RoomTypeId);
            var rate = type?.Rates.FirstOrDefault(r => r.RateId == line.RateId);
            var standard = type?.Rates.FirstOrDefault(r => r.StandardNightPrice is null && r.PercentOff is null && r.Name == StandardRate);
            var guests = type is { Private: true } ? line.Guests < 1 || line.Guests > type.MaxGuests ? type.MaxGuests : line.Guests : line.Quantity;
            var wanted = lines.Where(l => l.RoomTypeId.Equals(line.RoomTypeId, StringComparison.OrdinalIgnoreCase)).Sum(l => l.Quantity);
            var problem = options.Problem is not null ? options.Problem
                : type is null || type.Left < 1 ? "Sold out for your dates."
                : rate is null ? "This rate isn't available for your dates any more."
                : wanted > type.Left ? $"Only {type.Left} {(type.Private ? type.Left == 1 ? "room" : "rooms" : type.Left == 1 ? "bed" : "beds")} left for these dates."
                : null;
            return new BasketStayRoomQuote(line.RoomTypeId, type?.Name ?? "Room", type?.Private ?? false, line.RateId, rate?.Name ?? "",
                line.Quantity, guests, rate?.StayPrice ?? 0, rate?.PercentOff is not null ? standard?.StayPrice : null, problem);
        }).ToList();
        return new BasketStayQuote(options.HostelId, options.HostelName, options.HostelSlug, options.CheckIn, options.CheckOut, options.Nights, rooms,
            options.Problem);
    }

    /// <summary>Each free type with its rates (cheapest first), in Cloudbeds' order; then the types with none free.</summary>
    internal static IReadOnlyList<SiteStayRoomType> Rooms(CloudbedsAvailability free, IReadOnlyList<CloudbedsRoomTypeDetails> types, int nights)
    {
        var details = types.ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);
        var open = free.RoomTypes.Where(r => r.Id is not null && r.Available > 0)
            .GroupBy(r => r.Id!)
            .Select(g =>
            {
                var standard = g.FirstOrDefault(r => r.RateName is null);
                var detail = details.GetValueOrDefault(g.Key);
                var first = g.First();
                return new SiteStayRoomType(g.Key, first.Name, first.Private, detail?.MaxGuests ?? g.Max(r => r.MaxGuests), g.Max(r => r.Available),
                    Description(detail?.Description), detail?.Photos.FirstOrDefault(),
                    [.. g.Where(r => r.RateId is not null).OrderBy(r => r.Rate).Select(r => Rate(r, standard, nights))]);
            })
            .ToList();
        var sold = types.Where(t => open.All(o => !o.RoomTypeId.Equals(t.Id, StringComparison.OrdinalIgnoreCase)))
            .Select(t => new SiteStayRoomType(t.Id, t.Name, t.Private, t.MaxGuests, 0, Description(t.Description), t.Photos.FirstOrDefault(), []));
        return [.. open, .. sold];
    }

    private static SiteStayRate Rate(CloudbedsRoomType rate, CloudbedsRoomType? standard, int nights)
    {
        var night = Math.Round(rate.Rate / nights, 2);
        var discounted = rate.RateName is not null && standard is not null && standard.Rate > rate.Rate;
        return new SiteStayRate(rate.RateId!, rate.RateName ?? StandardRate, rate.Rate, night,
            discounted ? Math.Round(standard!.Rate / nights, 2) : null,
            discounted ? (int)Math.Round(100 - rate.Rate / standard!.Rate * 100) : null);
    }

    /// <summary>The description's first part, as plain text ("Room for you and your crew…" from "…| 3 bunks = 6 beds | …").</summary>
    private static string? Description(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return null;
        var text = WebUtility.HtmlDecode(Tags().Replace(html, " ")).Split('|')[0];
        text = Spaces().Replace(text, " ").Trim();
        return text.Length == 0 ? null : text;
    }

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}

internal sealed class GetSiteStayOptionsHandler(IAppDbContext db, ICloudbedsClient cloudbeds, IMemoryCache memory, IBusinessClock clock,
    IOptions<SiteOptions> site, ILogger<GetSiteStayOptionsHandler> logger) : IQueryHandler<GetSiteStayOptions, SiteStayOptions>
{
    public async ValueTask<SiteStayOptions> Handle(GetSiteStayOptions query, CancellationToken cancellationToken) =>
        await SiteStayPricing.LoadAsync(db, cloudbeds, memory, clock, logger, site.Value.BasketHostelBooking, query.HostelId, query.CheckIn, query.CheckOut,
            cancellationToken);
}

internal sealed class ListSiteStayToursHandler(IAppDbContext db, IBusinessClock clock, IOptions<SiteOptions> site)
    : IQueryHandler<ListSiteStayTours, IReadOnlyList<SiteStayTour>>
{
    public async ValueTask<IReadOnlyList<SiteStayTour>> Handle(ListSiteStayTours query, CancellationToken cancellationToken)
    {
        var nights = query.CheckOut.DayNumber - query.CheckIn.DayNumber;
        if (!site.Value.BasketHostelBooking || nights < 1 || nights > ListSiteStays.MaxNights)
            return [];
        // From check-in day to the end of the last night's day (a tour on check-out day is after they've left).
        var from = query.CheckIn.ToDateTime(TimeOnly.MinValue);
        var until = query.CheckOut.ToDateTime(TimeOnly.MinValue);
        var now = clock.Now;
        var tours = await (await GetSiteHostelHandler.HostelTours(db, query.HostelId, cancellationToken))
            .Select(t => new { t.Id, t.Name, t.UrlSlug, t.ImagePath, t.ShortDescription, t.DayDuration, t.HourDuration })
            .ToListAsync(cancellationToken);
        var ids = tours.Select(t => t.Id).ToList();
        var prices = db.TourPrices.Where(SiteBookableTours.Price(false)).Select(p => (DefaultIdType?)p.Id);
        var departures = await db.TourDates.AsNoTracking()
            .Where(d => ids.Contains(d.TourId) && d.StartDate >= from && d.StartDate < until && d.StartDate > now && d.AvailableSpaces > 0
                        && prices.Contains(d.TourPriceId))
            .OrderBy(d => d.StartDate)
            .Select(d => new { d.TourId, Departure = new SiteDeparture(d.Id, d.StartDate, d.EndDate, d.TourPrice.Title, d.PriceOverride ?? d.TourPrice.Price, d.AvailableSpaces) })
            .ToListAsync(cancellationToken);
        return [.. tours.OrderBy(t => t.Name)
            .Select(t => new SiteStayTour(t.Id, t.Name, SiteCache.Slug(t.UrlSlug, t.Name), t.ImagePath,
                [.. departures.Where(d => d.TourId == t.Id).Select(d => d.Departure)],
                string.IsNullOrWhiteSpace(t.ShortDescription) ? null : t.ShortDescription.Trim(),
                Bookings.ConfirmedOrders.Duration(t.DayDuration, "day") ?? Bookings.ConfirmedOrders.Duration(t.HourDuration, "hour")))
            .Where(t => t.Departures.Count > 0)];
    }
}
