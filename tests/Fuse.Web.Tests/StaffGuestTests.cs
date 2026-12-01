using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Fuse.Contracts.Bookings;
using Fuse.Contracts.Calendar;
using Fuse.Contracts.Dashboard;
using Fuse.Contracts.Manifest;

namespace Fuse.Web.Tests;

/// <summary>
/// A staff account can be booked as a guest. Guest endpoints refuse staff accounts ("Guest not found."), so every
/// booking list flags a staff guest and the admin opens their staff profile instead.
/// </summary>
public sealed class StaffGuestTests(TestApp app)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_staff_lead_guest_is_flagged_on_every_booking_view()
    {
        var api = await app.AdminApiAsync();
        var start = TestBookings.BusinessNow.Date.AddHours(15).AddMinutes(Random.Shared.Next(1, 59));
        var (tourId, dateId) = await TestBookings.TourWithDepartureAsync(app, api, start, Ct);
        // The admin (staff) is the lead guest; a customer is the additional guest.
        var reference = await TestBookings.BookAsync(app, tourId, dateId, start, TestBookings.BusinessNow, Ct,
            guestEmail: TestApp.AdminEmail, onTourEmail: TestApp.GuestEmail);
        var (bookingId, staffId, guestId) = await BookingAsync(reference);

        var row = (await api.Send(new SearchBookings { TourId = tourId }, Ct)).Items.ShouldHaveSingleItem();
        row.GuestId.ShouldBe(staffId, StringCompareShould.IgnoreCase);
        row.GuestIsStaff.ShouldBeTrue();

        var overview = await api.Send(new GetBookingOverview(bookingId), Ct);
        overview.GuestIsStaff.ShouldBeTrue();
        var guests = overview.Items.ShouldHaveSingleItem().Guests;
        guests.Single(g => g.GuestId.Equals(staffId, StringComparison.OrdinalIgnoreCase)).GuestIsStaff.ShouldBeTrue();
        guests.Single(g => g.GuestId.Equals(guestId, StringComparison.OrdinalIgnoreCase)).GuestIsStaff.ShouldBeFalse();

        (await api.Send(new GetBookingEditor(bookingId), Ct)).GuestIsStaff.ShouldBeTrue();

        var manifest = (await api.Send(new SearchManifest { TourId = tourId }, Ct)).Items;
        manifest.Single(r => r.GuestId.Equals(staffId, StringComparison.OrdinalIgnoreCase)).GuestIsStaff.ShouldBeTrue();
        manifest.Single(r => r.GuestId.Equals(guestId, StringComparison.OrdinalIgnoreCase)).GuestIsStaff.ShouldBeFalse();

        var departure = await api.Send(new ListDepartureGuests(tourId, start), Ct);
        departure.Single(g => staffId.Equals(g.GuestId, StringComparison.OrdinalIgnoreCase)).GuestIsStaff.ShouldBeTrue();
        departure.Single(g => guestId.Equals(g.GuestId, StringComparison.OrdinalIgnoreCase)).GuestIsStaff.ShouldBeFalse();

        var departures = (await api.Send(new SearchDepartures { TourId = tourId, PageSize = 50 }, Ct)).Items;
        departures.Where(r => staffId.Equals(r.GuestId, StringComparison.OrdinalIgnoreCase)).ShouldNotBeEmpty();
        departures.Where(r => staffId.Equals(r.GuestId, StringComparison.OrdinalIgnoreCase)).ShouldAllBe(r => r.GuestIsStaff);
        departures.Where(r => !staffId.Equals(r.GuestId, StringComparison.OrdinalIgnoreCase)).ShouldAllBe(r => !r.GuestIsStaff);

        (await api.Send(new SearchTodaysBookings { TourId = tourId }, Ct)).Items
            .Single(b => b.Reference == reference).GuestIsStaff.ShouldBeTrue();
    }

    [Fact]
    public async Task A_customer_lead_guest_is_not_flagged()
    {
        var api = await app.AdminApiAsync();
        var start = TestBookings.BusinessNow.Date.AddHours(16).AddMinutes(Random.Shared.Next(1, 59));
        var (tourId, dateId) = await TestBookings.TourWithDepartureAsync(app, api, start, Ct);
        var reference = await TestBookings.BookAsync(app, tourId, dateId, start, TestBookings.BusinessNow, Ct,
            onTourEmail: TestApp.GuestEmail);
        var (bookingId, _, _) = await BookingAsync(reference);

        (await api.Send(new SearchBookings { TourId = tourId }, Ct)).Items.ShouldHaveSingleItem().GuestIsStaff.ShouldBeFalse();
        var overview = await api.Send(new GetBookingOverview(bookingId), Ct);
        overview.GuestIsStaff.ShouldBeFalse();
        overview.Items.SelectMany(i => i.Guests).ShouldAllBe(g => !g.GuestIsStaff);
        (await api.Send(new GetBookingEditor(bookingId), Ct)).GuestIsStaff.ShouldBeFalse();
        (await api.Send(new SearchManifest { TourId = tourId }, Ct)).Items.ShouldAllBe(r => !r.GuestIsStaff);
        (await api.Send(new ListDepartureGuests(tourId, start), Ct)).ShouldAllBe(g => !g.GuestIsStaff);
        (await api.Send(new SearchTodaysBookings { TourId = tourId }, Ct)).Items.ShouldAllBe(b => !b.GuestIsStaff);
    }

    /// <returns>The booking, its lead guest and its additional guest.</returns>
    private async Task<(DefaultIdType Id, string LeadId, string ExtraId)> BookingAsync(int reference)
    {
        await using var scope = TestBookings.TenantScope(app);
        var booking = await scope.ServiceProvider.GetRequiredService<Fuse.Infrastructure.Persistence.AppDbContext>().Bookings
            .Where(b => b.InvoiceId == reference)
            .Select(b => new { b.Id, b.GuestId, Extra = b.Items.SelectMany(i => i.Guests!).Select(g => g.GuestId).First() })
            .SingleAsync(Ct);
        return (booking.Id, booking.GuestId!, booking.Extra.ToString());
    }
}
