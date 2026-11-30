using ClosedXML.Excel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Fuse.Contracts.Api;
using Fuse.Contracts.Bookings;
using Fuse.Contracts.Common;
using Fuse.Contracts.Dashboard;
using Fuse.Contracts.Identity;
using Fuse.Domain.Catalog.Bookings;
using Fuse.Domain.Identity;
using Fuse.Infrastructure.Persistence;
using Fuse.Shared.Enums;

namespace Fuse.Web.Tests;

/// <summary>Tour bookings: email search, the export's filters, part-paid refunds, the partner webhook, guest emails, un-cancel and suppliers.</summary>
public sealed class BookingFixTests(TestApp app)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private static DateTime Start => TestBookings.BusinessNow.Date.AddDays(7).AddHours(9);

    /// <summary>A booking (lead + one guest, $50 each) on a new tour, optionally supplied, with someone else on the tour.</summary>
    private async Task<(IApi Api, BookingRow Booking, DefaultIdType TourId, DefaultIdType TourDateId)> BookedAsync(bool paid, string? onTourEmail = null,
        string? supplierId = null)
    {
        var api = await app.AdminApiAsync();
        var (tourId, dateId) = await TestBookings.TourWithDepartureAsync(app, api, Start, Ct, supplierId);
        var reference = await TestBookings.BookAsync(app, tourId, dateId, Start, TestBookings.BusinessNow, Ct, paid, onTourEmail: onTourEmail);
        return (api, await RowAsync(api, reference), tourId, dateId);
    }

    private async Task<BookingRow> RowAsync(IApi api, int reference) =>
        (await api.Send(new SearchBookings { Keyword = reference.ToString(), PageSize = 100 }, Ct)).Items.Single(r => r.Reference == reference);

    private async Task ChangeAsync(DefaultIdType bookingId, Action<Booking> change)
    {
        await using var scope = TestBookings.TenantScope(app);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        change(await db.Bookings.Include(b => b.Items).SingleAsync(b => b.Id == bookingId, Ct));
        await db.SaveChangesAsync(Ct);
    }

    private async Task<int> SpacesAsync(DefaultIdType tourDateId)
    {
        await using var scope = TestBookings.TenantScope(app);
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().TourDates.Where(d => d.Id == tourDateId).Select(d => d.AvailableSpaces).SingleAsync(Ct);
    }

    private IReadOnlyList<Fuse.Application.Common.Mail.EmailMessage> To(string email, int reference) =>
        [.. app.Emails.Sent.Where(e => e.To.Contains(email) && e.Subject.Contains(reference.ToString()))];

    [Fact]
    public async Task Bookings_are_found_by_the_lead_bookers_or_a_guests_email_but_never_a_placeholder()
    {
        var api = await app.AdminApiAsync();
        var onTour = $"ontour-{Guid.NewGuid():N}@tests.invalid";
        await api.Send(new CreateGuest(new UserProfile { FirstName = "On", LastName = "Tour", Email = onTour }), Ct);
        var (_, row, _, _) = await BookedAsync(paid: true, onTourEmail: onTour);

        // Someone on the tour: by the start of their email.
        (await api.Send(new SearchBookings { Keyword = onTour[..20], PageSize = 100 }, Ct)).Items.ShouldHaveSingleItem().Id.ShouldBe(row.Id);

        // The lead booker: anywhere in the booking's email.
        var lead = Guid.NewGuid().ToString("N");
        await ChangeAsync(row.Id, b => b.SetGuestEmail($"lead-{lead}@tests.invalid"));
        (await api.Send(new SearchBookings { Keyword = lead, PageSize = 100 }, Ct)).Items.ShouldHaveSingleItem().Id.ShouldBe(row.Id);

        await ChangeAsync(row.Id, b => b.SetGuestEmail($"{lead}@travaloudguest.com"));
        (await api.Send(new SearchBookings { Keyword = lead, PageSize = 100 }, Ct)).Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task The_export_has_the_bookings_the_list_shows_for_its_source_and_search()
    {
        var api = await app.AdminApiAsync();
        var onTour = $"export-{Guid.NewGuid():N}@tests.invalid";
        await api.Send(new CreateGuest(new UserProfile { FirstName = "Export", LastName = "Guest", Email = onTour }), Ct);
        var (_, row, tourId, _) = await BookedAsync(paid: true, onTourEmail: onTour);
        var export = new ExportBookings { TourId = tourId, BookedFrom = DateTime.Today.AddDays(-1), BookedTo = DateTime.Today.AddDays(1) };

        async Task<int> RowsAsync(ExportBookings query)
        {
            var file = await api.Send(query, Ct);
            using var workbook = new XLWorkbook(new MemoryStream(file.Content));
            return workbook.Worksheets.First().RowsUsed().Skip(1).Count(r => r.Cell(1).Value.IsNumber && (int)r.Cell(1).GetDouble() == row.Reference);
        }

        (await RowsAsync(export)).ShouldBe(2); // the lead and the guest
        (await RowsAsync(export with { Source = "Website" })).ShouldBe(2);
        (await RowsAsync(export with { Source = "Online" })).ShouldBe(0);
        (await RowsAsync(export with { Keyword = onTour[..20] })).ShouldBe(2); // the list's email search: the whole booking
        (await RowsAsync(export with { Keyword = "no-such-booking-anywhere" })).ShouldBe(0);
    }

    [Fact]
    public async Task A_partly_paid_booking_refunds_and_cancels_up_to_what_was_paid()
    {
        var (api, row, _, _) = await BookedAsync(paid: false);
        await api.Send(new AddBookingPayment(row.Id, 20, BookingPaymentMethod.Cash, null), Ct);
        (await Should.ThrowAsync<BusinessRuleException>(() => api.Send(new RefundBooking(row.Id, 30), Ct).AsTask())).Message.ShouldContain("$20.00 paid so far");
        await api.Send(new RefundBooking(row.Id, 5), Ct);
        (await RowAsync(api, row.Reference)).Status.ShouldBe(BookingState.PartialRefund);

        var (_, all, _, _) = await BookedAsync(paid: false);
        await api.Send(new AddBookingPayment(all.Id, 20, BookingPaymentMethod.Cash, null), Ct);
        await api.Send(new RefundBooking(all.Id, 20), Ct);
        (await RowAsync(api, all.Reference)).Status.ShouldBe(BookingState.Refunded);

        var (_, cancel, _, dateId) = await BookedAsync(paid: false);
        await api.Send(new AddBookingPayment(cancel.Id, 20, BookingPaymentMethod.Cash, null), Ct);
        await Should.ThrowAsync<BusinessRuleException>(() => api.Send(new CancelBooking(cancel.Id, 21), Ct).AsTask());
        var before = await SpacesAsync(dateId);
        (await api.Send(new CancelBooking(cancel.Id, 20), Ct)).ShouldContain("$20.00 recorded as refunded");
        (await RowAsync(api, cancel.Reference)).Status.ShouldBe(BookingState.Cancelled);
        (await SpacesAsync(dateId)).ShouldBe(before + 2);
    }

    [Fact]
    public async Task The_payment_that_pays_a_booking_off_tells_the_partner_webhook()
    {
        await using (var scope = TestBookings.TenantScope(app))
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var guest = await users.FindByEmailAsync(TestApp.GuestEmail);
            guest!.CloudbedsGuestId = "cb-lead";
            await users.UpdateAsync(guest);
        }
        var (api, row, _, _) = await BookedAsync(paid: false);
        await api.Send(new AddBookingPayment(row.Id, 20, BookingPaymentMethod.Cash, null), Ct);
        app.Webhooks.Sent.Where(w => w.Booking == row.Id).ShouldBeEmpty(); // part paid: not yet
        await api.Send(new AddBookingPayment(row.Id, 30, BookingPaymentMethod.Cash, null), Ct);
        app.Webhooks.Sent.Where(w => w.Booking == row.Id).ShouldHaveSingleItem().CloudbedsIds.ShouldContain("cb-lead");
    }

    [Fact]
    public async Task Guests_are_emailed_when_their_booking_is_cancelled_or_refunded_but_never_at_a_placeholder()
    {
        var (api, refunded, _, _) = await BookedAsync(paid: true);
        await api.Send(new RefundBooking(refunded.Id, 20), Ct);
        var refund = To(TestApp.GuestEmail, refunded.Reference).ShouldHaveSingleItem();
        refund.Subject.ShouldEndWith($"Refund for Booking {refunded.Reference}");
        refund.HtmlBody.ShouldContain("we have refunded $20.00");

        var (_, cancelled, _, _) = await BookedAsync(paid: true);
        await api.Send(new CancelBooking(cancelled.Id, 10), Ct);
        var cancellation = To(TestApp.GuestEmail, cancelled.Reference).ShouldHaveSingleItem();
        cancellation.Subject.ShouldEndWith($"Booking Cancelled - {cancelled.Reference}");
        cancellation.HtmlBody.ShouldContain("has been cancelled");
        cancellation.HtmlBody.ShouldContain("We have refunded $10.00");

        // One tour of the booking, cancelled on its own.
        var (_, tour, _, _) = await BookedAsync(paid: true);
        var itemId = (await api.Send(new GetBookingOverview(tour.Id), Ct)).Items.Single().Id;
        await api.Send(new CancelBookingItem(itemId, 0), Ct);
        To(TestApp.GuestEmail, tour.Reference).ShouldHaveSingleItem().Subject.ShouldEndWith($"Booking Cancelled - {tour.Reference}");

        // A guest without an email has a placeholder on the booking: nothing goes to it.
        var (_, hidden, _, _) = await BookedAsync(paid: true);
        await ChangeAsync(hidden.Id, b => b.SetGuestEmail($"{Guid.NewGuid():N}@travaloudguest.com"));
        await api.Send(new RefundBooking(hidden.Id, 5), Ct);
        await api.Send(new CancelBooking(hidden.Id, 0), Ct);
        app.Emails.Sent.ShouldNotContain(e => e.To.Any(t => t.EndsWith("@travaloudguest.com")));
    }

    [Fact]
    public async Task Un_cancelling_brings_back_only_the_tours_the_booking_cancel_cancelled()
    {
        var (api, row, tourId, dateId) = await BookedAsync(paid: true);
        // A second tour on the booking (the lead alone), on the same departure.
        var firstId = (await api.Send(new GetBookingOverview(row.Id), Ct)).Items.Single().Id;
        await ChangeAsync(row.Id, b => b.Items.Add(
            new BookingItem(Start, Start.AddHours(2), 50, null, null, tourId, dateId, null, null, "Test Hostel", true, null, b.CreatedBy) { Guests = [] }));
        var secondId = (await api.Send(new GetBookingOverview(row.Id), Ct)).Items.Single(i => i.Id != firstId).Id;
        var start = await SpacesAsync(dateId);

        await api.Send(new CancelBookingItem(firstId, 0), Ct); // frees 2
        await api.Send(new CancelBooking(row.Id, 0), Ct); // frees 1
        (await SpacesAsync(dateId)).ShouldBe(start + 3);

        await api.Send(new UncancelBooking(row.Id), Ct);
        var items = (await api.Send(new GetBookingOverview(row.Id), Ct)).Items;
        items.Single(i => i.Id == firstId).Cancelled.ShouldBeTrue();
        items.Single(i => i.Id == secondId).Cancelled.ShouldBeFalse();
        (await SpacesAsync(dateId)).ShouldBe(start + 2); // only the second tour's place is taken again
        (await RowAsync(api, row.Reference)).Cancelled.ShouldBeFalse();
    }

    [Fact]
    public async Task Inactive_suppliers_arent_emailed()
    {
        var api = await app.AdminApiAsync();
        var supplierEmail = $"supplier-{Guid.NewGuid():N}@tests.invalid";
        var supplierId = await api.Send(new CreateSupplier(new UserProfile { FirstName = "Ina", LastName = "Ctive", Email = supplierEmail }, TestApp.Password, TestApp.Password), Ct);
        await using (var scope = TestBookings.TenantScope(app))
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var supplier = await users.FindByIdAsync(supplierId);
            supplier!.IsActive = false;
            await users.UpdateAsync(supplier);
        }
        var (_, row, _, _) = await BookedAsync(paid: true, supplierId: supplierId);
        await api.Send(new CancelBooking(row.Id, 0), Ct);
        await api.Send(new UncancelBooking(row.Id), Ct);
        app.Emails.Sent.ShouldNotContain(e => e.To.Contains(supplierEmail));
    }
}
