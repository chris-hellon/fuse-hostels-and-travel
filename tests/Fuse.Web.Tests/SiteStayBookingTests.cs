using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Fuse.Admin.Pages.Tours;
using Fuse.Application.Common.Cloudbeds;
using Fuse.Contracts.Api;
using Fuse.Contracts.Locations;
using Fuse.Contracts.Tours;
using Fuse.Domain.Catalog.Properties;
using Fuse.Contracts.Site;
using Fuse.Infrastructure.Persistence;

namespace Fuse.Web.Tests;

/// <summary>Booking a stay on the website (step 1, the basket): a hostel's rooms and rates for a stay, its tours, the basket's stay.</summary>
public sealed class SiteStayBookingTests(TestApp app)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly Lock HostLock = new();
    private static Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program>? _basketHost;

    /// <summary>A host with Site:HostelBooking = Basket (stays are only offered then), shared by these tests.</summary>
    private Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> BasketHost
    {
        get
        {
            lock (HostLock)
                return _basketHost ??= app.WithWebHostBuilder(b => b.UseSetting("Site:HostelBooking", "Basket"));
        }
    }

    private Fuse.Web.Client.Api.HttpApi Anonymous
    {
        get
        {
            var client = BasketHost.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            client.DefaultRequestHeaders.Add(Fuse.Contracts.Api.ApiHeaders.Marker, "1");
            return new(client);
        }
    }

    private FakeCloudbeds Cloudbeds => (FakeCloudbeds)BasketHost.Services.GetRequiredService<ICloudbedsClient>();

    private static DateOnly Tonight => DateOnly.FromDateTime(TestBookings.BusinessNow);

    /// <summary>A published hostel connected to Cloudbeds property <paramref name="cloudbedsId"/> (also its slug).</summary>
    private async Task<DefaultIdType> HostelAsync(string cloudbedsId)
    {
        var id = DefaultIdType.NewGuid();
        await using var scope = TestBookings.TenantScope(app);
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.ExecuteSqlRawAsync("""
            DECLARE @now datetime2 = SYSUTCDATETIME(), @empty uniqueidentifier = '00000000-0000-0000-0000-000000000000';
            INSERT INTO Catalog.Properties (Id, Name, Description, AddressLine1, TelephoneNumber, PublishToSite, CloudbedsKey, CloudbedsPropertyId, CloudbedsApiKey, UrlSlug, TenantId, CreatedBy, CreatedOn, LastModifiedBy)
            VALUES ({0}, {1}, 'A hostel', '1 Test Street', '000', 1, 'abc123', {2}, 'key', {2}, 'fuse', @empty, @now, @empty);
            """, new object[] { id, $"Stay Hostel {cloudbedsId}", cloudbedsId }, Ct);
        return id;
    }

    /// <summary>A 6 bed dorm (45 beds) at its standard rate ($60 for 5 nights) and Book direct ($51), as Old Town answers.</summary>
    private static CloudbedsAvailability OldTown(string currency = "USD", int left = 45) => new(currency, "$",
    [
        new("6 Bed En-suite Dorm", false, 60m, left, "494844", "r1", null),
        new("6 Bed En-suite Dorm", false, 51m, left, "494844", "r2", "EXCLUSIVE: 15% OFF – BOOK DIRECT"),
    ]);

    private static string Run() => Guid.NewGuid().ToString("N")[..8];

    private static (DateOnly In, DateOnly Out) FiveNights => (Tonight.AddDays(20), Tonight.AddDays(25));

    [Fact]
    public async Task A_stay_lists_each_room_type_with_every_rate_cheapest_first()
    {
        var property = $"cb-stay-{Run()}";
        var hostel = await HostelAsync(property);
        Cloudbeds.Availability[property] = OldTown();

        var stay = await Anonymous.Send(new GetSiteStayOptions(hostel, FiveNights.In, FiveNights.Out), Ct);

        (stay.Nights, stay.Problem).ShouldBe((5, (string?)null));
        var dorm = stay.Rooms.ShouldHaveSingleItem();
        (dorm.RoomTypeId, dorm.Name, dorm.Private, dorm.Left).ShouldBe(("494844", "6 Bed En-suite Dorm", false, 45));
        dorm.Rates.Select(r => (r.RateId, r.Name, r.StayPrice, r.NightPrice, r.StandardNightPrice, r.PercentOff)).ShouldBe([
            ("r2", "EXCLUSIVE: 15% OFF – BOOK DIRECT", 51m, 10.20m, (decimal?)12.00m, (int?)15),
            ("r1", "Standard rate", 60m, 12.00m, null, null)]);
    }

    [Fact]
    public async Task A_room_type_cloudbeds_left_out_is_sold_out_last()
    {
        var property = $"cb-stay-{Run()}";
        var hostel = await HostelAsync(property);
        Cloudbeds.Availability[property] = OldTown();
        Cloudbeds.RoomTypes[property] =
        [
            new("494844", "6 Bed En-suite Dorm", "D", "<span>Room for your crew | 3 bunks</span>", false, 1, 45, ["https://img/dorm.jpg"], []),
            new("9", "Deluxe Double Room", "DEL", "A double", true, 2, 3, ["https://img/double.jpg"], []),
        ];

        var stay = await Anonymous.Send(new GetSiteStayOptions(hostel, FiveNights.In, FiveNights.Out), Ct);

        stay.Rooms.Select(r => r.Name).ShouldBe(["6 Bed En-suite Dorm", "Deluxe Double Room"]);
        stay.Rooms[0].Description.ShouldBe("Room for your crew");
        stay.Rooms[0].Photo.ShouldBe("https://img/dorm.jpg");
        var sold = stay.Rooms[1];
        (sold.Left, sold.Rates.Count, sold.Private, sold.MaxGuests, sold.Photo).ShouldBe((0, 0, true, 2, "https://img/double.jpg"));
    }

    [Fact]
    public async Task Cloudbeds_down_gives_a_problem_and_no_rooms()
    {
        var hostel = await HostelAsync("cb-down");

        var stay = await Anonymous.Send(new GetSiteStayOptions(hostel, FiveNights.In, FiveNights.Out), Ct);

        stay.Rooms.ShouldBeEmpty();
        stay.Problem.ShouldBe("Prices aren't available right now. Please try again shortly.");
    }

    [Fact]
    public async Task A_hostel_not_in_usd_isnt_offered()
    {
        var property = $"cb-stay-{Run()}";
        var hostel = await HostelAsync(property);
        Cloudbeds.Availability[property] = OldTown("VND");

        var stay = await Anonymous.Send(new GetSiteStayOptions(hostel, FiveNights.In, FiveNights.Out), Ct);

        stay.Rooms.ShouldBeEmpty();
        stay.Problem.ShouldBe("Booking this hostel online isn't available yet.");
    }

    [Fact]
    public async Task Bad_dates_offer_nothing()
    {
        var property = $"cb-stay-{Run()}";
        var hostel = await HostelAsync(property);
        Cloudbeds.Availability[property] = OldTown();

        foreach (var (checkIn, checkOut) in new[]
                 {
                     (Tonight.AddDays(5), Tonight.AddDays(5)), (Tonight.AddDays(5), Tonight.AddDays(4)), (Tonight.AddDays(-1), Tonight.AddDays(2)),
                     (Tonight.AddDays(1), Tonight.AddDays(2 + ListSiteStays.MaxNights)),
                 })
        {
            var stay = await Anonymous.Send(new GetSiteStayOptions(hostel, checkIn, checkOut), Ct);
            stay.Rooms.ShouldBeEmpty();
            stay.Problem.ShouldBe("Choose your check-in and check-out dates.");
        }
    }

    /// <summary>A published tour in the first location with a departure at each of <paramref name="starts"/>.</summary>
    private async Task<DefaultIdType> TourAsync(IApi api, params DateTime[] starts)
    {
        var draft = TourDraft.New();
        draft.Details.Name = $"Stay tour {Guid.NewGuid():N}";
        draft.Details.Description = "<p>Tour</p>";
        draft.Details.ShortDescription = "Paddle out at sunrise.";
        draft.Details.HourDuration = "2";
        draft.Details.LocationIds = [(await api.Send(new ListLocations(), Ct))[0].Id];
        draft.Details.PickupPropertyIds = [Guid.Parse((await api.Send(new ListPickupProperties(), Ct)).Single(p => p.Name == TestApp.SeedPropertyName).Id)];
        draft.SavePrice(null, new TourPriceInput { Title = "Per person", Price = 25, HourDuration = 2, PublishToWebsite = true });
        draft.AddDates([.. starts], [draft.Prices[0].Key], null);
        var tourId = await api.Send(new CreateTour(draft.ToChanges()), Ct);
        await using var scope = TestBookings.TenantScope(app);
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database
            .ExecuteSqlRawAsync("UPDATE Catalog.Tours SET PublishToSite = 1 WHERE Id = {0}", new object[] { tourId }, Ct);
        return tourId;
    }

    [Fact]
    public async Task A_stays_tours_are_the_hostels_tours_departing_during_it()
    {
        var api = await app.AdminApiAsync();
        var hostel = await HostelAsync($"cb-stay-{Run()}");
        await using (var scope = TestBookings.TenantScope(app))
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.PropertyDestinationLookups.Add(new PropertyDestinationLookup(hostel, (await api.Send(new ListLocations(), Ct))[0].Id));
            await db.SaveChangesAsync(Ct);
        }
        var (checkIn, checkOut) = FiveNights;
        DateTime At(DateOnly day) => day.ToDateTime(new TimeOnly(9, 0));
        var during = await TourAsync(api, At(checkIn), At(checkOut.AddDays(-1)), At(checkOut));
        var after = await TourAsync(api, At(checkOut.AddDays(3)));

        var tours = await Anonymous.Send(new ListSiteStayTours(hostel, checkIn, checkOut), Ct);

        var tour = tours.Single(t => t.TourId == during);
        tour.Departures.Select(d => d.Start).ShouldBe([At(checkIn), At(checkOut.AddDays(-1))]);
        (tour.ShortDescription, tour.Duration).ShouldBe(("Paddle out at sunrise.", "2 hours")); // shown in place: no leaving the page
        tours.ShouldNotContain(t => t.TourId == after);
        tours.Select(t => t.Name).ShouldBe(tours.Select(t => t.Name).OrderBy(n => n)); // the Tours page's order
    }

    private async Task<(DefaultIdType Hostel, string Property)> OldTownAsync(int left = 45)
    {
        var property = $"cb-stay-{Run()}";
        var hostel = await HostelAsync(property);
        Cloudbeds.Availability[property] = OldTown(left: left);
        return (hostel, property);
    }

    private Task<BasketQuote> QuoteAsync(DefaultIdType hostel, params BasketStayRoomRequest[] rooms) =>
        Anonymous.Send(new QuoteBasket([], null, new BasketStayRequest(hostel, FiveNights.In, FiveNights.Out, rooms)), Ct).AsTask();

    [Fact]
    public async Task A_basket_stay_is_priced_by_cloudbeds_not_the_browser()
    {
        var (hostel, _) = await OldTownAsync();

        var quote = await QuoteAsync(hostel, new BasketStayRoomRequest("494844", "r2", 2, 2));

        var stay = quote.Stay.ShouldNotBeNull();
        (stay.Nights, stay.Problem, stay.Total, stay.Saving).ShouldBe((5, (string?)null, 102m, 18m));
        var room = stay.Rooms.ShouldHaveSingleItem();
        (room.RoomTypeName, room.RateName, room.UnitPrice, room.StandardUnitPrice, room.Quantity, room.Guests, room.Problem)
            .ShouldBe(("6 Bed En-suite Dorm", "EXCLUSIVE: 15% OFF – BOOK DIRECT", 51m, (decimal?)60m, 2, 2, (string?)null));
        (quote.Total, quote.Bookable, quote.PaymentAvailable).ShouldBe((102m, true, false));
    }

    [Fact]
    public async Task A_room_types_rates_share_its_beds()
    {
        var (hostel, _) = await OldTownAsync(left: 45);

        var over = await QuoteAsync(hostel, new BasketStayRoomRequest("494844", "r2", 30, 30), new BasketStayRoomRequest("494844", "r1", 20, 20));
        var fits = await QuoteAsync(hostel, new BasketStayRoomRequest("494844", "r2", 30, 30), new BasketStayRoomRequest("494844", "r1", 15, 15));

        over.Stay!.Rooms.ShouldAllBe(r => r.Problem == "Only 45 beds left for these dates.");
        over.Bookable.ShouldBeFalse();
        fits.Stay!.Rooms.ShouldAllBe(r => r.Problem == null);
        fits.Stay.Total.ShouldBe(30 * 51m + 15 * 60m);
    }

    [Fact]
    public async Task A_rate_gone_or_a_type_sold_out_is_a_problem_on_its_line()
    {
        var (hostel, property) = await OldTownAsync();
        Cloudbeds.RoomTypes[property] = [new("9", "Deluxe Double Room", "DEL", null, true, 2, 3, [], [])];

        var quote = await QuoteAsync(hostel, new BasketStayRoomRequest("494844", "gone", 1, 1), new BasketStayRoomRequest("9", "r9", 1, 2));

        quote.Stay!.Rooms.Select(r => r.Problem).ShouldBe(["This rate isn't available for your dates any more.", "Sold out for your dates."]);
        (quote.Stay.Total, quote.Bookable).ShouldBe((0m, false));
    }

    [Fact]
    public async Task A_stay_when_cloudbeds_is_down_is_a_problem_not_a_price()
    {
        var hostel = await HostelAsync("cb-down");

        var quote = await QuoteAsync(hostel, new BasketStayRoomRequest("494844", "r2", 2, 2));

        quote.Stay!.Problem.ShouldBe("Prices aren't available right now. Please try again shortly.");
        (quote.Stay.Total, quote.Total, quote.Bookable).ShouldBe((0m, 0m, false));
    }

    [Fact]
    public async Task A_private_rooms_guests_are_kept_within_its_size()
    {
        var property = $"cb-stay-{Run()}";
        var hostel = await HostelAsync(property);
        Cloudbeds.Availability[property] = new("USD", "$", [new("Deluxe Double Room", true, 300m, 2, "9", "r9", null, 2)]);

        var quote = await QuoteAsync(hostel, new BasketStayRoomRequest("9", "r9", 1, 5), new BasketStayRoomRequest("9", "r9", 1, 0));

        quote.Stay!.Rooms.Select(r => r.Guests).ShouldBe([2, 2]);
    }

    [Fact]
    public async Task With_basket_booking_the_booking_link_opens_the_hostel_page_at_its_dates()
    {
        var property = $"cb-stay-{Run()}";
        await HostelAsync(property);
        using var client = BasketHost.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync($"/hostel-booking/{property}?checkin=2026-12-18&checkout=2026-12-23", Ct);

        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().ShouldBe($"/hostels/{property}?checkin=2026-12-18&checkout=2026-12-23#book");
    }

    [Fact]
    public async Task The_chrome_says_whether_stays_are_booked_on_the_site()
    {
        (await new Fuse.Web.Client.Api.HttpApi(app.Anonymous()).Send(new GetSiteChrome(), Ct)).StayBooking.ShouldBeFalse();
        (await Anonymous.Send(new GetSiteChrome(), Ct)).StayBooking.ShouldBeTrue();
    }

    [Fact]
    public async Task A_connected_hostels_page_says_so()
    {
        var property = $"cb-stay-{Run()}";
        await HostelAsync(property);

        (await Anonymous.Send(new GetSiteHostel(property), Ct)).StayBookable.ShouldBeTrue();
    }

    [Fact]
    public async Task Without_basket_booking_no_stay_is_offered()
    {
        var property = $"cb-stay-{Run()}";
        var hostel = await HostelAsync(property);
        var site = new Fuse.Web.Client.Api.HttpApi(app.Anonymous()); // Site:HostelBooking as live: not Basket

        var stay = await site.Send(new GetSiteStayOptions(hostel, FiveNights.In, FiveNights.Out), Ct);
        var tours = await site.Send(new ListSiteStayTours(hostel, FiveNights.In, FiveNights.Out), Ct);
        var quote = await site.Send(new QuoteBasket([], null, new BasketStayRequest(hostel, FiveNights.In, FiveNights.Out, [new("494844", "r2", 1, 1)])), Ct);

        (stay.Problem, stay.Rooms.Count, tours.Count).ShouldBe(("Booking a stay online isn't available yet.", 0, 0));
        (quote.Stay!.Problem, quote.Bookable).ShouldBe(("Booking a stay online isn't available yet.", false));
    }

    [Fact]
    public async Task A_stay_at_a_hostel_no_longer_bookable_is_a_problem_not_a_broken_basket()
    {
        var quote = await QuoteAsync(DefaultIdType.NewGuid(), new BasketStayRoomRequest("494844", "r2", 2, 2));

        quote.Stay!.Problem.ShouldBe("This hostel can't be booked online any more.");
        (quote.Stay.Total, quote.Bookable).ShouldBe((0m, false));
    }

    [Fact]
    public async Task An_unsuccessful_cloudbeds_answer_is_unavailable_not_sold_out()
    {
        var property = $"cb-stay-{Run()}";
        var hostel = await HostelAsync(property);
        Cloudbeds.Availability[property] = new(null, null, [], Answered: false);
        Cloudbeds.RoomTypes[property] = [new("494844", "6 Bed En-suite Dorm", "D", null, false, 1, 45, [], [])];

        var stay = await Anonymous.Send(new GetSiteStayOptions(hostel, FiveNights.In, FiveNights.Out), Ct);

        (stay.Problem, stay.Rooms.Count).ShouldBe(("Prices aren't available right now. Please try again shortly.", 0));
    }
}
