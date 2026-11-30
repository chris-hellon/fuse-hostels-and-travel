using System.Globalization;
using Microsoft.Extensions.Caching.Memory;
using Fuse.Application.Common.Cloudbeds;
using Fuse.Application.Common.Time;
using Fuse.Contracts.Site;

namespace Fuse.Application.Features.Site;

/// <summary>
/// Stay the night (the events pages, What's On): each bookable hostel's cheapest dorm bed and private room for a night,
/// asked of its Cloudbeds account (read only) and kept for a few minutes, so a busy page asks Cloudbeds once per night
/// shown. A hostel whose Cloudbeds doesn't answer is listed without prices.
/// </summary>
internal sealed class ListSiteStaysHandler(IAppDbContext db, ICloudbedsClient cloudbeds, IMemoryCache memory, IBusinessClock clock,
    ILogger<ListSiteStaysHandler> logger) : IQueryHandler<ListSiteStays, IReadOnlyList<SiteStay>>
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);
    /// <summary>"Only N beds left" at this many or fewer.</summary>
    public const int FewBeds = 5;
    /// <summary>How far ahead prices are asked (Cloudbeds' rates rarely go further).</summary>
    private const int MaxDaysAhead = 400;

    public static string CacheKey(DateOnly night, DateOnly checkOut) => $"site:stays:{night:yyyyMMdd}-{checkOut:yyyyMMdd}";

    public async ValueTask<IReadOnlyList<SiteStay>> Handle(ListSiteStays query, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(clock.Today);
        var checkOut = query.CheckOut ?? query.Night.AddDays(1);
        var nights = checkOut.DayNumber - query.Night.DayNumber;
        if (query.Night < today || query.Night > today.AddDays(MaxDaysAhead) || nights < 1 || nights > ListSiteStays.MaxNights)
            return [];
        if (memory.TryGetValue(CacheKey(query.Night, checkOut), out IReadOnlyList<SiteStay>? cached) && cached is not null)
            return cached;

        var hostels = await db.Properties.AsNoTracking()
            .Where(p => p.PublishToSite == true && p.CloudbedsKey != null)
            .OrderBy(p => p.Name)
            .Select(p => new { p.Id, p.Name, p.UrlSlug, p.CloudbedsPropertyId, p.CloudbedsApiKey })
            .ToListAsync(cancellationToken);

        // Not the caller's token: one visitor leaving mustn't spoil the answer kept for everyone else.
        var stays = await Task.WhenAll(hostels.Select(async h =>
        {
            var stay = new SiteStay { Hostel = new SiteLink { Id = h.Id, Name = h.Name, Slug = SiteCache.Slug(h.UrlSlug, h.Name) } };
            if (string.IsNullOrWhiteSpace(h.CloudbedsPropertyId) || string.IsNullOrWhiteSpace(h.CloudbedsApiKey))
                return stay;
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                var free = await cloudbeds.ListAvailableRoomTypesAsync(h.CloudbedsPropertyId, h.CloudbedsApiKey, query.Night, checkOut, timeout.Token);
                return Priced(stay, free, nights);
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                logger.LogWarning(e, "Cloudbeds didn't give {Hostel}'s rates for {Night}", h.Name, query.Night);
                return stay;
            }
        }));

        IReadOnlyList<SiteStay> result = stays;
        memory.Set(CacheKey(query.Night, checkOut), result, Lifetime);
        return result;
    }

    /// <summary>Cloudbeds' rates are for the whole stay: shown a night (and the stay's total per room type).</summary>
    internal static SiteStay Priced(SiteStay stay, CloudbedsAvailability free, int nights = 1)
    {
        var totals = free.RoomTypes.Where(r => r.Available > 0).ToList();
        var open = totals.Select(r => r with { Rate = Math.Round(r.Rate / nights, 2) }).ToList();
        if (open.Count == 0)
            return stay with { Full = true };
        var dorm = open.Where(r => !r.Private).MinBy(r => r.Rate);
        var room = open.Where(r => r.Private).MinBy(r => r.Rate);
        var cheapest = open.MinBy(r => r.Rate)!;
        // Each rate (the default, Book direct) lists the room type again with the same beds: count each type once.
        var beds = open.Where(r => !r.Private).GroupBy(r => r.Name).Sum(g => g.Max(r => r.Available));
        return stay with
        {
            DormFrom = dorm is null ? null : Money(dorm.Rate, free),
            PrivateFrom = room is null ? null : Money(room.Rate, free),
            From = Money(cheapest.Rate, free),
            FromAmount = cheapest.Rate,
            BedsLeft = dorm is not null && beds <= FewBeds ? beds : null,
            Rooms = [.. totals.Where(r => r.Id is not null).GroupBy(r => r.Id!)
                .Select(g => g.MinBy(r => r.Rate)!)
                .Select(r => new SiteStayRoom(r.Id!, Money(Math.Round(r.Rate / nights, 2), free), Math.Round(r.Rate / nights, 2),
                    totals.Where(o => o.Id == r.Id).Max(o => o.Available), Money(r.Rate, free)))],
        };
    }

    /// <summary>"$9", "$12.50"; "250,000 VND" without a symbol.</summary>
    internal static string Money(decimal amount, CloudbedsAvailability free)
    {
        var text = amount.ToString(amount % 1 == 0 ? "#,0" : "#,0.00", CultureInfo.InvariantCulture);
        return !string.IsNullOrWhiteSpace(free.CurrencySymbol) ? $"{free.CurrencySymbol}{text}"
            : !string.IsNullOrWhiteSpace(free.CurrencyCode) ? $"{text} {free.CurrencyCode}"
            : text;
    }
}
