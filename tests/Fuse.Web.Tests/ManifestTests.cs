using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Fuse.Contracts.Bookings;
using Fuse.Contracts.Dashboard;
using Fuse.Contracts.Manifest;

namespace Fuse.Web.Tests;

public sealed class ManifestTests(TestApp app)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Todays_guests_can_be_checked_in_marked_no_show_and_cancelled()
    {
        var api = await app.AdminApiAsync();
        var start = TestBookings.BusinessNow.Date.AddHours(12).AddMinutes(Random.Shared.Next(1, 59));
        var (tourId, dateId) = await TestBookings.TourWithDepartureAsync(app, api, start, Ct);
        var reference = await TestBookings.BookAsync(app, tourId, dateId, start, TestBookings.BusinessNow, Ct);

        (await api.Send(new ListManifestTours(), Ct)).ShouldContain(t => t.Id == tourId.ToString());
        (await api.Send(new ListManifestTimes(tourId), Ct)).ShouldBe([TimeOnly.FromDateTime(start)]);

        var rows = (await api.Send(new SearchManifest { TourId = tourId, StartTime = TimeOnly.FromDateTime(start) }, Ct)).Items;
        rows.Count.ShouldBe(2); // lead guest + additional guest
        rows.ShouldAllBe(r => r.Reference == reference && r.Status == BookingState.Paid);

        // One guest checks in; the other is a no show, then cancelled.
        var (lead, extra) = (rows[0], rows[1]);
        await api.Send(new SetGuestAttendance(reference, tourId, start, dateId, extra.GuestId, GuestAttendance.CheckedIn), Ct);
        await api.Send(new SetGuestAttendance(reference, tourId, start, dateId, lead.GuestId, GuestAttendance.NoShow), Ct);

        var after = (await api.Send(new SearchManifest { TourId = tourId }, Ct)).Items;
        after.Single(r => r.GuestId == extra.GuestId).Status.ShouldBe(BookingState.CheckedIn);
        after.Single(r => r.GuestId == lead.GuestId).Status.ShouldBe(BookingState.NoShow);

        await api.Send(new SetGuestAttendance(reference, tourId, start, dateId, lead.GuestId, GuestAttendance.Cancelled), Ct);
        // As legacy: a cancelled additional guest stays listed as Cancelled; cancelling the lead guest
        // cancels the booked tour, which takes it off the manifest.
        var cancelled = (await api.Send(new SearchManifest { TourId = tourId }, Ct)).Items.SingleOrDefault(r => r.GuestId == lead.GuestId);
        (cancelled is null || cancelled.Status == BookingState.Cancelled).ShouldBeTrue();

        (await api.Send(new ExportManifest(tourId, null, null), Ct)).Content.Take(2).ShouldBe("PK"u8.ToArray());
    }

    private async Task<int> SpacesAsync(DefaultIdType dateId)
    {
        await using var scope = TestBookings.TenantScope(app);
        return await scope.ServiceProvider.GetRequiredService<Fuse.Infrastructure.Persistence.AppDbContext>().TourDates
            .Where(d => d.Id == dateId).Select(d => d.AvailableSpaces).SingleAsync(Ct);
    }

    private async Task<(DefaultIdType Id, string GuestId)> BookingAsync(int reference)
    {
        await using var scope = TestBookings.TenantScope(app);
        var booking = await scope.ServiceProvider.GetRequiredService<Fuse.Infrastructure.Persistence.AppDbContext>().Bookings
            .Where(b => b.InvoiceId == reference).Select(b => new { b.Id, b.GuestId }).SingleAsync(Ct);
        return (booking.Id, booking.GuestId!);
    }

    [Fact]
    public async Task Cancelling_the_lead_guest_gives_the_booked_tours_spaces_back_once()
    {
        var api = await app.AdminApiAsync();
        var start = TestBookings.BusinessNow.Date.AddHours(13).AddMinutes(Random.Shared.Next(1, 59));
        var (tourId, dateId) = await TestBookings.TourWithDepartureAsync(app, api, start, Ct);
        var reference = await TestBookings.BookAsync(app, tourId, dateId, start, TestBookings.BusinessNow, Ct);
        var booking = await BookingAsync(reference);
        var rows = (await api.Send(new SearchManifest { TourId = tourId, StartTime = TimeOnly.FromDateTime(start) }, Ct)).Items;
        var lead = rows.Single(r => r.GuestId.Equals(booking.GuestId, StringComparison.OrdinalIgnoreCase));
        var extra = rows.Single(r => r != lead);
        var spaces = await SpacesAsync(dateId);

        // An additional guest's seat is still counted in the booked tour's head count, so it isn't freed on its own.
        await api.Send(new SetGuestAttendance(reference, tourId, start, dateId, extra.GuestId, GuestAttendance.Cancelled), Ct);
        (await SpacesAsync(dateId)).ShouldBe(spaces);

        // The lead guest cancels the booked tour (as legacy): its whole head count (lead + 1) comes back, and only once.
        await api.Send(new SetGuestAttendance(reference, tourId, start, dateId, lead.GuestId, GuestAttendance.Cancelled), Ct);
        (await SpacesAsync(dateId)).ShouldBe(spaces + 2);
        await api.Send(new SetGuestAttendance(reference, tourId, start, dateId, lead.GuestId, GuestAttendance.Cancelled), Ct);
        (await SpacesAsync(dateId)).ShouldBe(spaces + 2);

        // Un-cancelled, it takes them again.
        await api.Send(new SetGuestAttendance(reference, tourId, start, dateId, lead.GuestId, GuestAttendance.CheckedIn), Ct);
        (await SpacesAsync(dateId)).ShouldBe(spaces);

        // Cancelled on the manifest then the booking cancelled: the tour was already given back, so nothing more is.
        await api.Send(new SetGuestAttendance(reference, tourId, start, dateId, lead.GuestId, GuestAttendance.Cancelled), Ct);
        await api.Send(new CancelBooking(booking.Id, 0), Ct);
        (await SpacesAsync(dateId)).ShouldBe(spaces + 2);
    }
}
