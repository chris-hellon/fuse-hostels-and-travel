using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Fuse.Admin.Pages.Tours;
using Fuse.Contracts.Api;
using Fuse.Contracts.Bookings;
using Fuse.Contracts.Common;
using Fuse.Contracts.Dashboard;
using Fuse.Contracts.Identity;
using Fuse.Contracts.Locations;
using Fuse.Contracts.Packages;
using Fuse.Contracts.Tours;
using Fuse.Domain.Identity;
using Fuse.Infrastructure.Persistence;
using Fuse.Shared.Authorization;
using Fuse.Shared.Enums;

namespace Fuse.Web.Tests;

/// <summary>Edit on a tour, saved straight away: moved to another departure (any of its prices), guests or pick up changed, with places, price, emails and checks.</summary>
public sealed class BookingItemEditTests(TestApp app)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private static DateTime Day(int days, int hour = 9) => TestBookings.BusinessNow.Date.AddDays(days).AddHours(hour);

    /// <summary>
    /// A tour (supplied by a new supplier) with "Per person" ($25) on <paramref name="first"/>, and "Per person" and
    /// "Sunset" ($35) on <paramref name="second"/>, <paramref name="capacity"/> places each.
    /// </summary>
    private async Task<(DefaultIdType TourId, IReadOnlyList<DepartureOption> Departures, string SupplierEmail)> TourAsync(IApi api, DateTime first, DateTime second, int capacity = 10)
    {
        var supplierEmail = $"supplier-{Guid.NewGuid():N}@tests.invalid";
        var supplierId = await api.Send(new CreateSupplier(new UserProfile { FirstName = "Sue", LastName = "Plier", Email = supplierEmail }, TestApp.Password, TestApp.Password), Ct);
        var draft = TourDraft.New();
        draft.Details.Name = $"Moving tour {Guid.NewGuid():N}";
        draft.Details.Description = "<p>Tour</p>";
        draft.Details.HourDuration = "2";
        draft.Details.MaxCapacity = capacity;
        draft.Details.SupplierId = supplierId;
        draft.Details.LocationIds = [(await api.Send(new ListLocations(), Ct))[0].Id];
        draft.Details.PickupPropertyIds = [Guid.Parse((await api.Send(new ListPickupProperties(), Ct)).Single(p => p.Name == TestApp.SeedPropertyName).Id)];
        draft.SavePrice(null, new TourPriceInput { Title = "Per person", Price = 25, HourDuration = 2, PublishToWebsite = true });
        draft.SavePrice(null, new TourPriceInput { Title = "Sunset", Price = 35, HourDuration = 2, PublishToWebsite = true });
        draft.AddDates([first], [draft.Prices[0].Key], null);
        draft.AddDates([second], [draft.Prices[0].Key, draft.Prices[1].Key], null);
        var id = await api.Send(new CreateTour(draft.ToChanges()), Ct);
        return (id, await api.Send(new ListTourDepartures(id), Ct), supplierEmail);
    }

    /// <summary>A booking of the lead guest and one more on <paramref name="departure"/>: paid in cash, or unpaid.</summary>
    private async Task<(DefaultIdType BookingId, DefaultIdType ItemId, string GuestEmail)> BookAsync(IApi api, DefaultIdType tourId, DepartureOption departure, bool paid)
    {
        var email = $"mover-{Guid.NewGuid():N}@tests.invalid";
        var lead = await api.Send(new CreateGuest(new UserProfile { FirstName = "Mo", LastName = "Ver", Email = email }), Ct);
        var extra = await api.Send(new CreateGuest(new UserProfile { FirstName = "Plus", LastName = "One", Email = $"plus-{Guid.NewGuid():N}@tests.invalid" }), Ct);
        var id = await api.Send(new SaveBooking(new BookingEditor
        {
            Description = "Change date",
            GuestId = lead,
            BookingSource = "Online",
            PaymentMethod = paid ? BookingPaymentMethod.Cash : BookingPaymentMethod.Stripe,
            Lines =
            [
                new BookingLine
                {
                    Key = Guid.NewGuid(), IsNew = true, TourId = tourId, TourDateId = departure.Id, StartDate = departure.StartDate,
                    PickupLocation = TestApp.SeedPropertyName, GuestIds = [extra],
                },
            ],
        }), Ct);
        var itemId = (await api.Send(new GetBookingOverview(id), Ct)).Items.Single().Id;
        return (id, itemId, email);
    }

    private async Task<int> SpacesAsync(DefaultIdType tourDateId)
    {
        await using var scope = TestBookings.TenantScope(app);
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().TourDates.Where(d => d.Id == tourDateId).Select(d => d.AvailableSpaces).SingleAsync(Ct);
    }

    /// <summary>The tour as saved, changed by <paramref name="change"/>, ready to send.</summary>
    private async Task<EditBookingItem> EditAsync(IApi api, DefaultIdType bookingId, DefaultIdType itemId, Action<BookingLine> change)
    {
        var editor = await api.Send(new GetBookingEditor(bookingId), Ct);
        var line = editor.Lines.Single(l => l.Key == itemId);
        change(line);
        return new(itemId, line, editor.ConcurrencyVersion);
    }

    private Task<EditBookingItem> MoveAsync(IApi api, DefaultIdType bookingId, DefaultIdType itemId, DepartureOption to) =>
        EditAsync(api, bookingId, itemId, line => (line.TourDateId, line.StartDate) = (to.Id, to.StartDate));

    [Fact]
    public async Task A_paid_tour_moves_to_a_dearer_price_charging_the_difference_and_everyone_hears()
    {
        var api = await app.AdminApiAsync();
        var (tourId, departures, supplierEmail) = await TourAsync(api, Day(20), Day(21));
        var from = departures.Single(d => d.StartDate == Day(20));
        var sunset = departures.Single(d => d.StartDate == Day(21) && d.PriceTitle == "Sunset");
        var sameDay = departures.Single(d => d.StartDate == Day(21) && d.PriceTitle == "Per person");
        var (bookingId, itemId, guestEmail) = await BookAsync(api, tourId, from, paid: true);

        (await api.Send(new ListTourDepartures(tourId, IncludeFull: true), Ct)).Select(d => d.Id).ShouldBe([from.Id, sameDay.Id, sunset.Id], ignoreOrder: true);

        // Paid and dearer: staff must say how.
        var move = await MoveAsync(api, bookingId, itemId, sunset);
        (await Should.ThrowAsync<BusinessRuleException>(() => api.Send(move, Ct).AsTask())).Message.ShouldContain("Choose how to handle the difference");
        await api.Send(move with { PaidChange = PaidTotalChange.ChargeDifference }, Ct);

        var editor = await api.Send(new GetBookingEditor(bookingId), Ct);
        (editor.Lines.Single().TourDateId, editor.Lines.Single().Amount, editor.SavedTotal, editor.AmountOutstanding).ShouldBe((sunset.Id, 35m, 70m, (decimal?)20m));
        // The places moved (the 21st's price rows share them).
        (await SpacesAsync(from.Id), await SpacesAsync(sunset.Id), await SpacesAsync(sameDay.Id)).ShouldBe((10, 8, 8));

        var guest = app.Emails.Sent.Where(e => e.To.Contains(guestEmail) && e.Subject.Contains("Date Changed")).ShouldHaveSingleItem();
        guest.HtmlBody.ShouldContain("has moved from");
        guest.HtmlBody.ShouldContain("left to pay");
        app.Emails.Sent.Where(e => e.To.Contains(supplierEmail) && e.Subject.Contains("Booking Date Changed")).ShouldHaveSingleItem()
            .HtmlBody.ShouldContain("has moved from");
    }

    [Fact]
    public async Task A_same_price_move_needs_no_choice_clears_check_in_and_emails_only_when_asked()
    {
        var api = await app.AdminApiAsync();
        var (tourId, departures, supplierEmail) = await TourAsync(api, Day(22), Day(23));
        var from = departures.Single(d => d.StartDate == Day(22));
        var to = departures.Single(d => d.StartDate == Day(23) && d.PriceTitle == "Per person");
        var (bookingId, itemId, guestEmail) = await BookAsync(api, tourId, from, paid: true);
        await using (var scope = TestBookings.TenantScope(app))
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.BookingItems.SingleAsync(i => i.Id == itemId, Ct)).SetAttendance(true, false, false);
            await db.SaveChangesAsync(Ct);
        }
        (await api.Send(new GetBookingOverview(bookingId), Ct)).Items.Single().Status.ShouldBe(BookingState.CheckedIn);

        await api.Send(await MoveAsync(api, bookingId, itemId, to) with { EmailGuest = false, EmailSuppliers = false }, Ct);

        var overview = await api.Send(new GetBookingOverview(bookingId), Ct);
        overview.Items.Single().Status.ShouldBe(BookingState.Paid); // not checked in any more
        (await api.Send(new GetBookingEditor(bookingId), Ct)).SavedTotal.ShouldBe(50m);
        app.Emails.Sent.ShouldNotContain(e => (e.To.Contains(guestEmail) || e.To.Contains(supplierEmail)) && e.Subject.Contains("Date Changed"));
        // Same departure again: nothing to do.
        (await Should.ThrowAsync<BusinessRuleException>(async () => await api.Send(await MoveAsync(api, bookingId, itemId, to), Ct))).Message.ShouldContain("Nothing has changed");
    }

    [Fact]
    public async Task A_full_departure_is_listed_but_only_an_administrator_can_overfill_it()
    {
        var api = await app.AdminApiAsync();
        var (tourId, departures, _) = await TourAsync(api, Day(24), Day(25), capacity: 3);
        var from = departures.Single(d => d.StartDate == Day(24));
        var to = departures.Single(d => d.StartDate == Day(25) && d.PriceTitle == "Per person");
        await BookAsync(api, tourId, to, paid: false); // 1 place left on the 25th...
        var (bookingId, itemId, _) = await BookAsync(api, tourId, from, paid: false);

        (await api.Send(new ListTourDepartures(tourId, IncludeFull: true), Ct)).Single(d => d.Id == to.Id).AvailableSpaces.ShouldBe(1);

        var move = await MoveAsync(api, bookingId, itemId, to);
        (await Should.ThrowAsync<BusinessRuleException>(() => api.Send(move, Ct).AsTask())).Message.ShouldContain("1 space(s) left");
        var staff = await StaffApiAsync();
        await Should.ThrowAsync<ForbiddenException>(() => staff.Send(move with { AllowOverCapacity = true }, Ct).AsTask());

        await api.Send(move with { AllowOverCapacity = true }, Ct);
        (await SpacesAsync(to.Id), await SpacesAsync(from.Id)).ShouldBe((-1, 3));

        // ...and with none left, the wizard's list leaves it out unless asked for full ones.
        (await api.Send(new ListTourDepartures(tourId), Ct)).ShouldNotContain(d => d.Id == to.Id);
        (await api.Send(new ListTourDepartures(tourId, IncludeFull: true), Ct)).Single(d => d.Id == to.Id).AvailableSpaces.ShouldBe(-1);
    }

    [Fact]
    public async Task An_unpaid_tour_moves_to_a_cheaper_price_and_its_total_follows()
    {
        var api = await app.AdminApiAsync();
        var (tourId, departures, supplierEmail) = await TourAsync(api, Day(26), Day(27));
        var sunset = departures.Single(d => d.StartDate == Day(27) && d.PriceTitle == "Sunset");
        var cheaper = departures.Single(d => d.StartDate == Day(26));
        var (bookingId, itemId, _) = await BookAsync(api, tourId, sunset, paid: false);

        await api.Send(await MoveAsync(api, bookingId, itemId, cheaper), Ct);

        (await api.Send(new GetBookingEditor(bookingId), Ct)).SavedTotal.ShouldBe(50m);
        // Suppliers never heard of an unpaid booking, so they aren't told it moved.
        app.Emails.Sent.ShouldNotContain(e => e.To.Contains(supplierEmail));
    }

    [Fact]
    public async Task Another_price_at_the_same_time_is_an_update_not_a_move()
    {
        var api = await app.AdminApiAsync();
        var (tourId, departures, supplierEmail) = await TourAsync(api, Day(30), Day(31));
        var perPerson = departures.Single(d => d.StartDate == Day(31) && d.PriceTitle == "Per person");
        var sunset = departures.Single(d => d.StartDate == Day(31) && d.PriceTitle == "Sunset");
        var (bookingId, itemId, guestEmail) = await BookAsync(api, tourId, perPerson, paid: true);

        await api.Send(await MoveAsync(api, bookingId, itemId, sunset) with { PaidChange = PaidTotalChange.ChargeDifference }, Ct);

        (await api.Send(new GetBookingEditor(bookingId), Ct)).AmountOutstanding.ShouldBe(20m);
        app.Emails.Sent.Where(e => e.To.Contains(supplierEmail) && e.Subject.Contains("Booking Updated")).ShouldHaveSingleItem();
        app.Emails.Sent.ShouldNotContain(e => (e.To.Contains(guestEmail) || e.To.Contains(supplierEmail)) && e.Subject.Contains("Date Changed"));
    }

    [Fact]
    public async Task Changing_to_another_tour_tells_the_guest_which_tour_it_was()
    {
        var api = await app.AdminApiAsync();
        var (fromTour, fromDepartures, oldSupplier) = await TourAsync(api, Day(32), Day(33));
        var (toTour, toDepartures, newSupplier) = await TourAsync(api, Day(32), Day(33));
        var fromName = (await api.Send(new GetBookingEditor((await BookAsync(api, fromTour, fromDepartures[0], paid: false)).BookingId), Ct)).Lines[0].TourName;
        var (bookingId, itemId, guestEmail) = await BookAsync(api, fromTour, fromDepartures.Single(d => d.StartDate == Day(32)), paid: true);
        var to = toDepartures.Single(d => d.StartDate == Day(33) && d.PriceTitle == "Per person");

        await api.Send(await EditAsync(api, bookingId, itemId, line => (line.TourId, line.TourDateId, line.StartDate) = (toTour, to.Id, to.StartDate)), Ct);

        var reference = (await api.Send(new GetBookingEditor(bookingId), Ct)).Reference;
        var changed = app.Emails.Sent.Where(e => e.To.Contains(guestEmail) && e.Subject.EndsWith($"Booking Changed - {reference}")).ShouldHaveSingleItem();
        changed.HtmlBody.ShouldContain($"your {fromName} on");
        changed.HtmlBody.ShouldContain("has been changed to");
        // The old tour's supplier hears it's off; the new one's gets a confirmation.
        app.Emails.Sent.ShouldContain(e => e.To.Contains(oldSupplier) && e.Subject.Contains("Booking Cancelled"));
        app.Emails.Sent.ShouldContain(e => e.To.Contains(newSupplier) && e.Subject.Contains("Booking Confirmation"));
    }

    [Fact]
    public async Task A_part_paid_bookings_tours_say_partially_paid()
    {
        var api = await app.AdminApiAsync();
        var (tourId, departures, _) = await TourAsync(api, Day(34), Day(35));
        var (bookingId, _, _) = await BookAsync(api, tourId, departures[0], paid: false);
        await api.Send(new AddBookingPayment(bookingId, 10, BookingPaymentMethod.Cash, null), Ct);

        (await api.Send(new GetBookingOverview(bookingId), Ct)).Items.Single().Status.ShouldBe(BookingState.PartiallyPaid);
    }

    [Fact]
    public async Task Changing_guests_or_the_pick_up_saves_now_and_tells_the_suppliers_who_is_on_it()
    {
        var api = await app.AdminApiAsync();
        var (tourId, departures, supplierEmail) = await TourAsync(api, Day(28), Day(29));
        var on = departures.Single(d => d.StartDate == Day(28));
        var (bookingId, itemId, guestEmail) = await BookAsync(api, tourId, on, paid: false);
        var newcomer = await api.Send(new CreateGuest(new UserProfile { FirstName = "New", LastName = "Comer", Email = $"new-{Guid.NewGuid():N}@tests.invalid" }), Ct);

        // Unpaid: a third guest, priced in, its place taken; suppliers weren't told of an unpaid booking.
        await api.Send(await EditAsync(api, bookingId, itemId, line => line.GuestIds.Add(newcomer)), Ct);
        (await api.Send(new GetBookingEditor(bookingId), Ct)).SavedTotal.ShouldBe(75m);
        (await SpacesAsync(on.Id)).ShouldBe(7);
        app.Emails.Sent.ShouldNotContain(e => e.To.Contains(supplierEmail));

        // Paid now (a payment covers it): a new pick up goes to the supplier as "Booking Updated" with everyone on it.
        await api.Send(new AddBookingPayment(bookingId, 75, BookingPaymentMethod.Cash, null), Ct);
        await api.Send(await EditAsync(api, bookingId, itemId, line => line.PickupLocation = "Somewhere else"), Ct);
        var updated = app.Emails.Sent.Where(e => e.To.Contains(supplierEmail) && e.Subject.Contains("Booking Updated")).ShouldHaveSingleItem();
        updated.HtmlBody.ShouldContain("has been changed");
        updated.HtmlBody.ShouldContain("New Comer");
        // The guest only hears of a new date.
        app.Emails.Sent.ShouldNotContain(e => e.To.Contains(guestEmail) && e.Subject.Contains("Date Changed"));
    }

    private async Task<(string GuestId, int Reference)> ExtraGuestAsync(IApi api, DefaultIdType bookingId)
    {
        var editor = await api.Send(new GetBookingEditor(bookingId), Ct);
        return (editor.Lines.Single().GuestIds.Single(), editor.Reference);
    }

    private async Task<BookingEditor> BookingByReferenceAsync(IApi api, int reference) =>
        await api.Send(new GetBookingEditor((await api.Send(new SearchBookings { Keyword = reference.ToString(), PageSize = 10 }, Ct)).Items.Single(r => r.Reference == reference).Id), Ct);

    [Fact]
    public async Task An_unpaid_guest_moves_to_a_booking_of_their_own()
    {
        var api = await app.AdminApiAsync();
        var (tourId, departures, _) = await TourAsync(api, Day(36), Day(37));
        var from = departures.Single(d => d.StartDate == Day(36));
        var to = departures.Single(d => d.StartDate == Day(37) && d.PriceTitle == "Per person");
        var (bookingId, itemId, _) = await BookAsync(api, tourId, from, paid: false);
        var (extra, reference) = await ExtraGuestAsync(api, bookingId);
        var version = (await api.Send(new GetBookingEditor(bookingId), Ct)).ConcurrencyVersion;

        var newReference = await api.Send(new MoveGuestToNewBooking(itemId, extra, to.Id, version), Ct);

        var original = await api.Send(new GetBookingEditor(bookingId), Ct);
        (original.SavedTotal, original.Lines.Single().GuestIds.Count).ShouldBe((25m, 0));
        original.AdditionalNotes.ShouldContain($"moved to booking {newReference}");
        var theirs = await BookingByReferenceAsync(api, newReference);
        (theirs.GuestId, theirs.SavedTotal, theirs.IsPaid, theirs.Lines.Single().TourDateId).ShouldBe((extra, 25m, false, to.Id));
        theirs.Description.ShouldBe($"Moved from booking {reference}");
        (await SpacesAsync(from.Id), await SpacesAsync(to.Id)).ShouldBe((9, 9));
    }

    [Fact]
    public async Task A_paid_guests_payment_can_move_with_them_or_be_refunded()
    {
        var api = await app.AdminApiAsync();
        var (tourId, departures, supplierEmail) = await TourAsync(api, Day(38), Day(39));
        var from = departures.Single(d => d.StartDate == Day(38));
        var sunset = departures.Single(d => d.StartDate == Day(39) && d.PriceTitle == "Sunset");
        var perPerson = departures.Single(d => d.StartDate == Day(39) && d.PriceTitle == "Per person");

        // Moved with them to a dearer departure: they owe the difference; this booking keeps what was paid.
        var (keptId, keptItem, _) = await BookAsync(api, tourId, from, paid: true);
        var (keptGuest, _) = await ExtraGuestAsync(api, keptId);
        var moved = await api.Send(new MoveGuestToNewBooking(keptItem, keptGuest, sunset.Id, (await api.Send(new GetBookingEditor(keptId), Ct)).ConcurrencyVersion), Ct);
        var kept = await api.Send(new GetBookingEditor(keptId), Ct);
        (kept.SavedTotal, kept.IsPaid, kept.Lines.Single().Amount).ShouldBe((50m, true, 25m));
        var theirs = await BookingByReferenceAsync(api, moved);
        (theirs.SavedTotal, theirs.AmountOutstanding, theirs.IsPaid).ShouldBe((35m, (decimal?)10m, false));
        theirs.AdditionalNotes.ShouldBe($"Paid $25.00 on booking {kept.Reference}.");
        app.Emails.Sent.Where(e => e.To.Contains(supplierEmail) && e.Subject.Contains($"Booking Updated - {kept.Reference}")).ShouldHaveSingleItem();

        // Refunded instead: their share goes back, their new booking is unpaid.
        var (refundId, refundItem, _) = await BookAsync(api, tourId, from, paid: true);
        var (refundGuest, _) = await ExtraGuestAsync(api, refundId);
        var refundedTo = await api.Send(new MoveGuestToNewBooking(refundItem, refundGuest, perPerson.Id,
            (await api.Send(new GetBookingEditor(refundId), Ct)).ConcurrencyVersion, GuestMoveMoney.Refund), Ct);
        var refunded = await api.Send(new GetBookingEditor(refundId), Ct);
        refunded.SavedTotal.ShouldBe(25m);
        var unpaid = await BookingByReferenceAsync(api, refundedTo);
        (unpaid.SavedTotal, unpaid.IsPaid).ShouldBe((25m, false));
    }

    [Fact]
    public async Task A_guest_on_a_package_tour_moves_alone_at_their_package_price()
    {
        var api = await app.AdminApiAsync();
        var (tourA, departuresA, _) = await TourAsync(api, Day(44), Day(45));
        var (tourB, departuresB, _) = await TourAsync(api, Day(46), Day(47));
        var adult = Guid.NewGuid();
        var name = $"Combo {Guid.NewGuid():N}";
        var packageId = await api.Send(new SavePackage(null, new PackageChanges
        {
            Details = new PackageInput { Name = name },
            Tiers = [new() { Key = adult, Title = "Adult" }],
            Items =
            [
                new() { TourId = tourA, Quantity = 1, Prices = new() { [adult] = 15 } },
                new() { TourId = tourB, Quantity = 1, Prices = new() { [adult] = 12 } },
            ],
        }, null, false), Ct);
        var package = (await api.Send(new GetBookingCatalog(), Ct)).Packages.Single(p => p.Id == packageId);
        var lead = await api.Send(new CreateGuest(new UserProfile { FirstName = "Pack", LastName = "Lead", Email = $"pack-{Guid.NewGuid():N}@tests.invalid" }), Ct);
        var extra = await api.Send(new CreateGuest(new UserProfile { FirstName = "Pack", LastName = "Friend", Email = $"friend-{Guid.NewGuid():N}@tests.invalid" }), Ct);
        var key = Guid.NewGuid();
        var fromA = departuresA.Single(d => d.StartDate == Day(44));
        var fromB = departuresB.Single(d => d.StartDate == Day(46));
        BookingLine Line(DefaultIdType tour, DepartureOption departure) => new()
        {
            Key = Guid.NewGuid(), IsNew = true, TourId = tour, TourDateId = departure.Id, StartDate = departure.StartDate,
            PickupLocation = TestApp.SeedPropertyName, GuestIds = [extra], PackageKey = key,
        };
        var bookingId = await api.Send(new SaveBooking(new BookingEditor
        {
            Description = "Package move", GuestId = lead, BookingSource = "Online", PaymentMethod = BookingPaymentMethod.Cash,
            Lines = [Line(tourA, fromA), Line(tourB, fromB)],
            Packages = [new BookingPackageLine { Key = key, PackageId = packageId, PackageName = package.Name, TierId = package.Tiers.Single().Id, Edited = true }],
        }), Ct);
        var editor = await api.Send(new GetBookingEditor(bookingId), Ct);
        editor.SavedTotal.ShouldBe(54m);
        var itemA = editor.Lines.Single(l => l.TourId == tourA).Key;
        var to = departuresA.Single(d => d.StartDate == Day(45) && d.PriceTitle == "Sunset"); // $35 on its own

        var newReference = await api.Send(new MoveGuestToNewBooking(itemA, extra, to.Id, editor.ConcurrencyVersion), Ct);

        var original = await api.Send(new GetBookingEditor(bookingId), Ct);
        (original.SavedTotal, original.IsPaid, original.Packages.Count).ShouldBe((54m, true, 1));
        original.Lines.Single(l => l.TourId == tourA).GuestIds.ShouldBeEmpty();
        original.Lines.Single(l => l.TourId == tourB).GuestIds.ShouldBe([extra]);
        original.AdditionalNotes.ShouldContain($"out of the package \"{name}\" at its package price of $15.00");
        var theirs = await BookingByReferenceAsync(api, newReference);
        (theirs.SavedTotal, theirs.IsPaid, theirs.Lines.Single().Amount, theirs.Lines.Single().PackageKey, theirs.Packages.Count)
            .ShouldBe((15m, true, 15m, (DefaultIdType?)null, 0));
        theirs.AdditionalNotes.ShouldContain($"$15.00 is the price of this tour in the package \"{name}\" on booking {original.Reference}.");
    }

    [Fact]
    public async Task The_lead_guest_cant_be_moved_on_their_own()
    {
        var api = await app.AdminApiAsync();
        var (tourId, departures, _) = await TourAsync(api, Day(40), Day(41));
        var (bookingId, itemId, _) = await BookAsync(api, tourId, departures[0], paid: false);
        var editor = await api.Send(new GetBookingEditor(bookingId), Ct);
        (await Should.ThrowAsync<BusinessRuleException>(() => api.Send(new MoveGuestToNewBooking(itemId, editor.GuestId!, departures[^1].Id, editor.ConcurrencyVersion), Ct).AsTask()))
            .Message.ShouldContain("lead guest");
    }

    [Fact]
    public async Task The_manifest_and_calendar_find_a_guests_booking_and_tell_the_lead_apart()
    {
        var api = await app.AdminApiAsync();
        var (tourId, departures, _) = await TourAsync(api, Day(42), Day(43));
        var (bookingId, itemId, _) = await BookAsync(api, tourId, departures[0], paid: false);
        var editor = await api.Send(new GetBookingEditor(bookingId), Ct);

        var lead = await api.Send(new Fuse.Contracts.Manifest.FindManifestBooking(editor.Reference, tourId, departures[0].StartDate, null, editor.GuestId!), Ct);
        var extra = await api.Send(new Fuse.Contracts.Manifest.FindManifestBooking(editor.Reference, tourId, departures[0].StartDate, departures[0].Id, editor.Lines[0].GuestIds[0]), Ct);

        (lead.BookingId, lead.ItemId, lead.IsLead).ShouldBe((bookingId, itemId, true));
        (extra.ItemId, extra.IsLead).ShouldBe((itemId, false));
    }

    private async Task<IApi> StaffApiAsync()
    {
        var email = $"staff-{Guid.NewGuid():N}@tests.invalid";
        await using (var scope = TestBookings.TenantScope(app))
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = new ApplicationUser { UserName = email, Email = email, FirstName = "Tess", LastName = "Staff", FullName = "Tess Staff", IsActive = true, EmailConfirmed = true };
            (await users.CreateAsync(user, TestApp.Password)).Succeeded.ShouldBeTrue();
            await users.AddToRoleAsync(user, FuseRoles.TourManager);
        }
        return new Fuse.Web.Client.Api.HttpApi(await app.SignedInAsync(email, staffOnly: true));
    }
}
