using System.Globalization;
using Mediator;
using Fuse.Contracts.Common;
using Fuse.Contracts.Site;

namespace Fuse.Web.Api;

/// <summary>
/// Legacy /hostel-booking/{hostel}[/{userId}]?checkin=…&amp;checkout=…[&amp;room=…]: sends the guest to the hostel's Cloudbeds
/// booking page (the site's Book Now forms go here). The old user id segment is ignored; a signed-in guest's
/// details are filled in instead. With Site:HostelBooking = Embed, goes to our own page with Cloudbeds' booking
/// engine in it instead (/hostels/{hostel}/book, which reads the dates from its address). With Basket, a hostel connected to
/// Cloudbeds opens its own page's booking block at the dates (/hostels/{hostel}?checkin=…&amp;checkout=…#book).
/// </summary>
public static class HostelBookingEndpoint
{
    public const string Route = "/hostel-booking/{slug}/{userId?}";

    public static void MapHostelBooking(this IEndpointRouteBuilder app) =>
        app.MapGet(Route, async (HttpRequest request, ISender sender, Microsoft.Extensions.Options.IOptions<Application.Features.Site.SiteOptions> site,
                string slug, string? checkin, string? checkout, string? room, CancellationToken cancellationToken) =>
            {
                try
                {
                    if (site.Value.BasketHostelBooking && await StayPageAsync(sender, slug, cancellationToken) is { StayBookable: true } hostel)
                    {
                        // Booked on the hostel's own page, with tours (its booking block reads the dates).
                        var dates = string.Join("&", new[] { ("checkin", Date(checkin)?.ToString("yyyy-MM-dd")), ("checkout", Date(checkout)?.ToString("yyyy-MM-dd")) }
                            .Where(d => d.Item2 is not null).Select(d => $"{d.Item1}={d.Item2}"));
                        return Results.Redirect($"/hostels/{hostel.Slug}{(dates.Length > 0 ? "?" + dates : "")}#book");
                    }
                    if (site.Value.EmbedHostelBooking)
                    {
                        var engine = await sender.Send(new GetHostelBookingEngine(slug), cancellationToken);
                        var query = string.Join("&", new[] { ("checkin", Date(checkin)?.ToString("yyyy-MM-dd")), ("checkout", Date(checkout)?.ToString("yyyy-MM-dd")), ("room_type", Room(room)) }
                            .Where(d => d.Item2 is not null).Select(d => $"{d.Item1}={Uri.EscapeDataString(d.Item2!)}"));
                        return Results.Redirect($"/hostels/{engine.Slug}/book{(query.Length > 0 ? "?" + query : "")}");
                    }
                    return Results.Redirect(await sender.Send(new GetHostelBookingLink(slug, Date(checkin), Date(checkout), Room(room)), cancellationToken));
                }
                catch (NotFoundException)
                {
                    return Results.NotFound();
                }
            })
            .AllowAnonymous();

    /// <summary>The hostel's page by its slug, or null (an old link by name goes on as before).</summary>
    private static async Task<SiteHostel?> StayPageAsync(ISender sender, string slug, CancellationToken cancellationToken)
    {
        try
        {
            return await sender.Send(new GetSiteHostel(slug), cancellationToken);
        }
        catch (NotFoundException)
        {
            return null;
        }
    }

    /// <summary>A room type's short name in Cloudbeds ("DEL", "D"): letters and digits only, else none.</summary>
    private static string? Room(string? value) =>
        value is { Length: > 0 and <= 20 } && value.All(char.IsLetterOrDigit) ? value : null;

    private static DateOnly? Date(string? value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
}
