using Fuse.Application.Features.Identity;
using Fuse.Application.Features.Site;
using Fuse.Contracts.Bookings;
using Fuse.Domain.Catalog.Bookings;
using Fuse.Domain.Identity;

namespace Fuse.Application.Features.Bookings;

/// <summary>
/// A paid booking as the site's order confirmation page shows it: each (not cancelled) tour with its photo, times, who's
/// going, pick up (and a map link to it), where to meet, the tour's contact, duration, know before you go, what's included
/// and cancellation policy, as on the tour's page. The booking confirmation email's text is only ever in the email.
/// </summary>
internal static class ConfirmedOrders
{
    public static async Task<ConfirmedOrder> LoadAsync(IAppDbContext db, DefaultIdType bookingId, CancellationToken cancellationToken)
    {
        var booking = await db.Bookings.AsNoTracking().AsSplitQuery()
            .Include(b => b.Items).ThenInclude(i => i.Guests)
            .Include(b => b.Items).ThenInclude(i => i.Tour)
            .Include(b => b.Items).ThenInclude(i => i.BookingPackage)
            .Include(b => b.Payments)
            .FirstAsync(b => b.Id == bookingId, cancellationToken);
        var items = booking.Items.Where(i => i.TourId != null && i.Cancelled != true).OrderBy(i => i.StartDate).ToList();

        var guestIds = items.SelectMany(i => i.Guests ?? []).Where(g => g.DeletedOn == null).Select(g => g.GuestId.ToString()).Distinct().ToList();
        var names = await db.Users.AsNoTracking().Where(u => guestIds.Contains(u.Id))
            .Select(u => new { u.Id, u.FirstName, u.LastName, u.FullName })
            .ToDictionaryAsync(u => u.Id, u => PersonNames.Display(u.FirstName, u.LastName, u.FullName), StringComparer.OrdinalIgnoreCase, cancellationToken);

        // Pick ups are the hostels' names: their address and Google place make the map link.
        var pickups = items.Select(i => i.PickupLocation).Where(p => !string.IsNullOrWhiteSpace(p)).Distinct().ToList();
        var places = await db.Properties.AsNoTracking().Where(p => pickups.Contains(p.Name))
            .Select(p => new { p.Name, p.AddressLine1, p.AddressLine2, p.GoogleMapsPlaceId })
            .ToListAsync(cancellationToken);

        var standardPolicy = await Tours.TourFallbacks.StandardCancellationPolicyAsync(db, cancellationToken);
        string? MeetingPoint(BookingItem item)
        {
            if (!string.IsNullOrWhiteSpace(item.Tour?.MeetingPoint))
                return item.Tour.MeetingPoint.Trim();
            var place = places.FirstOrDefault(p => string.Equals(p.Name, item.PickupLocation, StringComparison.OrdinalIgnoreCase));
            return place is null ? null : new Fuse.Contracts.Tours.PickupAddress(Guid.Empty, place.Name, Fuse.Contracts.Tours.PickupAddress.Join(place.AddressLine1, place.AddressLine2)).MeetingPoint;
        }

        string? MapUrl(BookingItem item)
        {
            var place = places.FirstOrDefault(p => string.Equals(p.Name, item.PickupLocation, StringComparison.OrdinalIgnoreCase));
            var address = place is not null
                ? string.Join(", ", new[] { place.AddressLine1, place.AddressLine2 }.Where(a => !string.IsNullOrWhiteSpace(a)))
                : item.Tour?.Address;
            if (string.IsNullOrWhiteSpace(address))
                return null;
            var url = $"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString(address)}";
            return place?.GoogleMapsPlaceId is { Length: > 0 } placeId ? $"{url}&query_place_id={Uri.EscapeDataString(placeId)}" : url;
        }

        return new ConfirmedOrder
        {
            GuestName = booking.GuestName ?? "",
            EmailHint = Hint(PlaceholderEmails.Visible(booking.GuestEmail)),
            Total = booking.TotalAmount,
            AmountOutstanding = booking.AmountOutstanding is > 0 ? booking.AmountOutstanding : null,
            PaidOn = booking.Payments.Where(p => !p.Refunded).Max(p => p.PaymentDate),
            Tours =
            [
                .. items.Select(i => new ConfirmedTour
                {
                    TourName = i.Tour?.Name ?? "Tour",
                    TourSlug = i.Tour is { PublishToSite: true } tour ? SiteCache.Slug(tour.UrlSlug, tour.Name) : null,
                    ImagePath = i.Tour?.ImagePath,
                    Start = i.StartDate,
                    End = i.EndDate,
                    GuestCount = BookingStatuses.GuestCount(i),
                    Amount = i.Amount,
                    Pickup = string.IsNullOrWhiteSpace(i.PickupLocation) ? null : i.PickupLocation,
                    PackageName = i.BookingPackage?.PackageName,
                    GuestNames =
                    [
                        booking.GuestName ?? "Guest",
                        .. (i.Guests ?? []).Where(g => g.DeletedOn == null).Select(g => names.GetValueOrDefault(g.GuestId.ToString()) ?? "Guest"),
                    ],
                    Phone = string.IsNullOrWhiteSpace(i.Tour?.TelephoneNumber) ? null : i.Tour.TelephoneNumber,
                    Duration = Duration(i.Tour?.DayDuration, "day") ?? Duration(i.Tour?.HourDuration, "hour"),
                    MeetingPoint = MeetingPoint(i),
                    KnowBeforeYouGo = Spaces(Html(i.Tour?.ImportantInformation)),
                    CancellationPolicy = Spaces(Html(Tours.TourFallbacks.HasText(i.Tour?.CancellationPolicy) ? i.Tour!.CancellationPolicy : standardPolicy)),
                    Included = Spaces(Html(i.Tour?.WhatsIncluded)),
                    MapUrl = MapUrl(i),
                }),
            ],
        };
    }

    /// <summary>"4 hours", "1 day", or null when not set (or zero).</summary>
    internal static string? Duration(string? value, string unit) =>
        decimal.TryParse(value, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var amount) && amount > 0
            ? $"{amount:0.##} {unit}{(amount == 1 ? "" : "s")}"
            : null;

    /// <summary>Rich text worth showing: null when it's empty markup ("&lt;p&gt;&lt;br&gt;&lt;/p&gt;").</summary>
    internal static string? Html(string? html) =>
        string.IsNullOrWhiteSpace(System.Text.RegularExpressions.Regex.Replace(html ?? "", "<[^>]*>|&nbsp;", "")) ? null : html;

    /// <summary>Non-breaking spaces made ordinary: text pasted into the editors often has one between every word, which stops it wrapping.</summary>
    internal static string? Spaces(string? html) => html?.Replace("&nbsp;", " ").Replace('\u00a0', ' ');

    /// <summary>"a•••@example.com".</summary>
    private static string? Hint(string? email)
    {
        var at = email?.IndexOf('@') ?? -1;
        return at < 1 ? null : $"{email![0]}•••{email[at..]}";
    }
}
