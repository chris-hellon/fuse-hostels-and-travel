using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;
using Fuse.Application.Common.Cloudbeds;
using Fuse.Contracts.Site;

namespace Fuse.Application.Features.Site;

/// <summary>
/// A hostel's Accommodation from its Cloudbeds account (read only): the room types, one card per short name (all the
/// "D" dorms on one card, a room with a code of its own on its own), dorms first. Kept for an hour; when Cloudbeds
/// doesn't answer, nothing (the page shows the admin's rooms) and asked again a couple of minutes later.
/// </summary>
internal sealed partial class ListSiteRoomsHandler(IAppDbContext db, ICloudbedsClient cloudbeds, IMemoryCache memory,
    ILogger<ListSiteRoomsHandler> logger) : IQueryHandler<ListSiteRooms, IReadOnlyList<SiteRoom>>
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);
    public static readonly TimeSpan RetryAfter = TimeSpan.FromMinutes(2);

    public static string CacheKey(DefaultIdType hostelId) => $"site:rooms:{hostelId}";

    public async ValueTask<IReadOnlyList<SiteRoom>> Handle(ListSiteRooms query, CancellationToken cancellationToken)
    {
        if (memory.TryGetValue(CacheKey(query.HostelId), out IReadOnlyList<SiteRoom>? cached) && cached is not null)
            return cached;

        var hostel = await db.Properties.AsNoTracking()
            .Where(p => p.Id == query.HostelId && p.PublishToSite == true)
            .Select(p => new { p.Name, p.CloudbedsPropertyId, p.CloudbedsApiKey })
            .FirstOrDefaultAsync(cancellationToken);
        if (hostel is null || string.IsNullOrWhiteSpace(hostel.CloudbedsPropertyId) || string.IsNullOrWhiteSpace(hostel.CloudbedsApiKey))
            return [];

        IReadOnlyList<SiteRoom> rooms;
        try
        {
            // Not the caller's token: the answer is kept for everyone.
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            rooms = Cards(await cloudbeds.ListRoomTypesAsync(hostel.CloudbedsPropertyId, hostel.CloudbedsApiKey, timeout.Token));
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            logger.LogWarning(e, "Cloudbeds didn't give {Hostel}'s room types; showing the admin's rooms", hostel.Name);
            rooms = [];
        }
        memory.Set(CacheKey(query.HostelId), rooms, rooms.Count > 0 ? Lifetime : RetryAfter);
        return rooms;
    }

    /// <summary>One card per short name (a type without one on its own), dorms first, else in Cloudbeds' order.</summary>
    internal static IReadOnlyList<SiteRoom> Cards(IReadOnlyList<CloudbedsRoomTypeDetails> types)
    {
        var groups = types.GroupBy(t => t.ShortName?.ToUpperInvariant() ?? $"#{t.Id}")
            .Select(g => g.ToList())
            .OrderBy(g => g.All(t => t.Private))
            .ToList();
        var kinds = groups.Select(GroupName).ToList();
        // Two groups of the same kind ("Dorms" twice): each named by the words its rooms share ("En-suite Female Dorms").
        var names = kinds.Select((kind, i) => groups[i].Count > 1 && kinds.Count(k => k == kind) > 1 && Shared(groups[i]) is { Length: > 0 } shared
            ? shared : kind).ToList();

        return [.. groups.Select((g, i) => new SiteRoom
        {
            Name = names[i],
            // The biggest room type's photo (the one most guests stay in).
            ImagePath = g.Where(t => t.Photos.Count > 0).OrderByDescending(t => t.Units).FirstOrDefault()?.Photos[0],
            Types = [.. g.Select(Type)],
        })];
    }

    private static string GroupName(List<CloudbedsRoomTypeDetails> group) =>
        group.Count == 1 ? group[0].Name : group.All(t => t.Private) ? "Private rooms" : "Dorms";

    /// <summary>The words in every room's name, but the bed counts: "6 Bed En-suite Female Dorm" → "En-suite Female Dorms".</summary>
    private static string Shared(List<CloudbedsRoomTypeDetails> group)
    {
        static string[] Words(string name) => name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var words = Words(group[0].Name)
            .Where(w => !w.All(char.IsDigit) && !w.Equals("bed", StringComparison.OrdinalIgnoreCase) && !w.Equals("beds", StringComparison.OrdinalIgnoreCase))
            .Where(w => group.All(t => Words(t.Name).Contains(w, StringComparer.OrdinalIgnoreCase)))
            .ToList();
        if (words.Count == 0)
            return "";
        var name = string.Join(' ', words);
        return name.EndsWith('s') ? name : name + "s";
    }

    private static SiteRoomType Type(CloudbedsRoomTypeDetails t)
    {
        var (intro, points) = Described(t.Description);
        return new SiteRoomType
        {
            Id = t.Id,
            Name = t.Name,
            Code = t.ShortName,
            Intro = intro,
            Points = points.Count > 0 ? points : t.Features,
            Images = t.Photos,
            Private = t.Private,
            Sleeps = t.MaxGuests,
        };
    }

    /// <summary>
    /// Cloudbeds' descriptions read "Room for you and your crew! 3 bunks = 6 beds | Private en-suite bathroom | …": the
    /// opening sentence, then the points between the bars. Without bars, all of it is the opening.
    /// </summary>
    internal static (string? Intro, IReadOnlyList<string> Points) Described(string? html)
    {
        var text = WhiteSpace().Replace(WebUtility.HtmlDecode(Tags().Replace(html ?? "", " ")), " ").Trim();
        if (text.Length == 0)
            return (null, []);
        var parts = text.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();
        if (parts.Count < 2)
            return (text, []);
        if (Opening().Match(parts[0]) is { Success: true } opening)
        {
            parts[0] = opening.Groups[2].Value;
            return (opening.Groups[1].Value, parts);
        }
        return (null, parts);
    }

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpace();

    /// <summary>Up to the last sentence's end before the first point: "Room for you … view!" and "3 bunks = 6 beds".</summary>
    [GeneratedRegex(@"^(.*[.!?])\s+(\S.*)$")]
    private static partial Regex Opening();
}
