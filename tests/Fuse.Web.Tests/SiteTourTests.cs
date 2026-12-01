using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Fuse.Contracts.Common;
using Fuse.Contracts.Site;
using Fuse.Infrastructure.Persistence;
using Fuse.Shared.Text;

namespace Fuse.Web.Tests;

/// <summary>The public tours: a tour's page and the departures visitors can book.</summary>
public sealed class SiteTourTests(TestApp app)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<(DefaultIdType TourId, DefaultIdType DepartureId, string Slug)> PublishedTourAsync()
    {
        var api = await app.AdminApiAsync();
        var start = TestBookings.BusinessNow.Date.AddDays(3).AddHours(9);
        var (tourId, departureId) = await TestBookings.TourWithDepartureAsync(app, api, start, Ct);
        await using var scope = TestBookings.TenantScope(app);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.ExecuteSqlRawAsync("UPDATE Catalog.Tours SET PublishToSite = 1 WHERE Id = {0}", new object[] { tourId }, Ct);
        var name = await db.Tours.Where(t => t.Id == tourId).Select(t => t.Name).SingleAsync(Ct);
        return (tourId, departureId, Slugs.From(name));
    }

    [Fact]
    public async Task A_published_tour_has_a_page_with_its_web_prices_pickups_and_departures()
    {
        var (tourId, departureId, slug) = await PublishedTourAsync();
        var anonymous = new Fuse.Web.Client.Api.HttpApi(app.Anonymous());

        var tour = await anonymous.Send(new GetSiteTour(slug), Ct);
        tour.Id.ShouldBe(tourId);
        tour.Duration.ShouldBe("2 Hours");
        tour.Prices.Select(p => p.Price).ShouldBe([25m]);
        tour.Pickups.ShouldBe([TestApp.SeedPropertyName]);

        var departures = await anonymous.Send(new ListSiteTourDepartures(tourId), Ct);
        departures.Single().Id.ShouldBe(departureId);
        departures.Single().Price.ShouldBe(25m);

        var response = await app.Anonymous().GetAsync($"/tours/{slug}", Ct);
        var html = await response.Content.ReadAsStringAsync(Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        html.ShouldContain("BOOK YOUR TOUR");
        (await app.Anonymous().GetAsync("/tours/no-such-tour", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Departures_at_prices_not_for_the_website_are_not_offered()
    {
        var (tourId, _, _) = await PublishedTourAsync();
        await using (var scope = TestBookings.TenantScope(app))
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.ExecuteSqlRawAsync("UPDATE Catalog.TourPrices SET InHouseOnly = 1 WHERE TourId = {0}", new object[] { tourId }, Ct);
        }
        var anonymous = new Fuse.Web.Client.Api.HttpApi(app.Anonymous());

        (await anonymous.Send(new ListSiteTourDepartures(tourId), Ct)).ShouldBeEmpty();
    }

    [Fact]
    public async Task The_tours_page_lists_published_tours()
    {
        var (_, _, slug) = await PublishedTourAsync();

        var html = await app.Anonymous().GetStringAsync("/tours", Ct);

        html.ShouldContain("<title>Tours - Fuse Hostels &amp; Travel</title>");
        html.ShouldContain($"href=\"/tours/{slug}\"");
    }

    [Fact]
    public async Task Legacy_tour_links_with_a_date_or_departure_still_open_the_tour()
    {
        var (_, departureId, slug) = await PublishedTourAsync();

        foreach (var path in new[] { $"/tours/{slug}/2026-10-10/2", $"/tours/{slug}/{departureId}/3", $"/tours/{slug}/{departureId}" })
            (await app.Anonymous().GetAsync(path, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK, path);
    }

    [Fact]
    public async Task An_event_booked_as_a_tour_shows_its_price_and_books_each_dates_departure()
    {
        var (tourId, departureId, slug) = await PublishedTourAsync();
        var api = await app.AdminApiAsync();
        var departureDay = TestBookings.BusinessNow.Date.AddDays(3); // the helper's departure day
        var name = $"Bar Hop {Guid.NewGuid():N}";
        await api.Send(new Fuse.Contracts.Events.SaveEvent(null, new Fuse.Contracts.Events.EventInput
        {
            Name = name, StartDate = departureDay.AddDays(-1).AddHours(18.5), PublishToSite = true, AllProperties = true, TourId = tourId,
            RecurrenceType = Shared.Events.EventRecurrenceType.Daily, RecurrenceInterval = 1, RecurrenceEndDate = departureDay,
        }, null, false), Ct);

        var ev = (await new Fuse.Web.Client.Api.HttpApi(app.Anonymous()).Send(new GetSiteEvent(Slugs.From(name)), Ct)).Event;

        ev.Booking.ShouldNotBeNull().TourSlug.ShouldBe(slug);
        ev.Booking.Price.ShouldBe(25m);
        ev.Booking.Online.ShouldBeTrue();
        ev.Upcoming.Single(d => d.Start.Date == departureDay).DepartureId.ShouldBe(departureId);
        ev.Upcoming.Single(d => d.Start.Date == departureDay).Price.ShouldBe(25m);

        // The calendar has the same price and departure.
        var calendar = await new Fuse.Web.Client.Api.HttpApi(app.Anonymous())
            .Send(new ListSiteEventOccurrences(departureDay, departureDay.AddDays(1), EventId: ev.Id), Ct);
        calendar.ShouldHaveSingleItem().Date.ShouldNotBeNull().Price.ShouldBe(25m);
        calendar[0].Date!.DepartureId.ShouldBe(departureId);
        calendar[0].Booking.ShouldNotBeNull().TourSlug.ShouldBe(slug);
        ev.Upcoming.Single(d => d.Start.Date == departureDay.AddDays(-1)).DepartureId.ShouldBeNull(); // no departure that day
        (await api.Send(new Fuse.Contracts.Events.GetEventEditor(ev.Id), Ct)).Details.TourId.ShouldBe(tourId);
    }

    [Fact]
    public async Task A_hidden_tour_is_bookable_only_through_a_published_event_and_stays_unlisted()
    {
        var (tourId, departureId, slug) = await PublishedTourAsync();
        await using (var scope = TestBookings.TenantScope(app))
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database
                .ExecuteSqlRawAsync("UPDATE Catalog.Tours SET PublishToSite = 0 WHERE Id = {0}", new object[] { tourId }, Ct);
        var anonymous = new Fuse.Web.Client.Api.HttpApi(app.Anonymous());

        await Should.ThrowAsync<NotFoundException>(() => anonymous.Send(new GetSiteTour(slug), Ct).AsTask());
        (await anonymous.Send(new QuoteBasket([new BasketLineRequest(departureId, 1, null)]), Ct)).Lines[0].Problem.ShouldNotBeNull();

        var api = await app.AdminApiAsync();
        (await api.Send(new Fuse.Contracts.Events.ListEventTours(), Ct)).ShouldContain(t => t.Id == tourId.ToString() && t.Name.EndsWith("(not on website)"));
        await api.Send(new Fuse.Contracts.Events.SaveEvent(null, new Fuse.Contracts.Events.EventInput
        {
            Name = $"Bar Hop {Guid.NewGuid():N}", StartDate = TestBookings.BusinessNow.Date.AddDays(3).AddHours(18), PublishToSite = true, AllProperties = true, TourId = tourId,
        }, null, false), Ct);

        var tour = await anonymous.Send(new GetSiteTour(slug), Ct);
        tour.Listed.ShouldBeFalse();
        (await anonymous.Send(new ListSiteTourDepartures(tourId), Ct)).ShouldContain(d => d.Id == departureId);
        (await anonymous.Send(new QuoteBasket([new BasketLineRequest(departureId, 1, null)]), Ct)).Lines[0].Problem.ShouldBeNull();
        (await anonymous.Send(new ListSiteTours(), Ct)).ShouldNotContain(t => t.Id == tourId);
    }

    [Fact]
    public async Task An_event_following_its_tour_is_on_at_each_departure_less_the_days_hidden()
    {
        var (tourId, departureId, _) = await PublishedTourAsync();
        var api = await app.AdminApiAsync();
        var departure = TestBookings.BusinessNow.Date.AddDays(3).AddHours(9); // the helper's
        // A second departure a day later.
        var second = TestBookings.BusinessNow.Date.AddDays(4).AddHours(9);
        await using (var scope = TestBookings.TenantScope(app))
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.ExecuteSqlRawAsync(
                "INSERT INTO Catalog.TourDates (Id, TourId, TourPriceId, StartDate, EndDate, AvailableSpaces, TenantId, CreatedBy, CreatedOn, LastModifiedBy, ConcurrencyVersion) " +
                "SELECT NEWID(), TourId, TourPriceId, {0}, {1}, AvailableSpaces, TenantId, CreatedBy, CreatedOn, LastModifiedBy, ConcurrencyVersion FROM Catalog.TourDates WHERE Id = {2}",
                new object[] { second, second.AddHours(3), departureId }, Ct);
        var name = $"Bar Hop {Guid.NewGuid():N}";
        var id = await api.Send(new Fuse.Contracts.Events.SaveEvent(null, new Fuse.Contracts.Events.EventInput
        {
            Name = name, StartDate = TestBookings.BusinessNow.Date, PublishToSite = true, AllProperties = true, TourId = tourId, FollowsTourDates = true,
            CancelledDates = [second.Date],
        }, null, false), Ct);

        var ev = (await new Fuse.Web.Client.Api.HttpApi(app.Anonymous()).Send(new GetSiteEvent(Slugs.From(name)), Ct)).Event;

        ev.Upcoming.ShouldHaveSingleItem().Start.ShouldBe(departure); // the hidden day is left out
        ev.Upcoming[0].DepartureId.ShouldBe(departureId);
        (await api.Send(new Fuse.Contracts.Events.ListEventTourDepartures(tourId), Ct)).Select(d => d.Start).ShouldBe([departure, second]);
        var editor = await api.Send(new Fuse.Contracts.Events.GetEventEditor(id), Ct);
        (editor.Details.FollowsTourDates, editor.Details.CancelledDates.Single()).ShouldBe((true, second.Date));
    }

    [Fact]
    public async Task An_event_whose_tour_cannot_be_booked_online_offers_an_enquiry()
    {
        var (tourId, _, _) = await PublishedTourAsync();
        await using (var scope = TestBookings.TenantScope(app))
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database
                .ExecuteSqlRawAsync("UPDATE Catalog.TourPrices SET PublishToWebsite = 0 WHERE TourId = {0}", new object[] { tourId }, Ct);
        var name = $"Bar Hop {Guid.NewGuid():N}";
        await (await app.AdminApiAsync()).Send(new Fuse.Contracts.Events.SaveEvent(null, new Fuse.Contracts.Events.EventInput
        {
            Name = name, StartDate = TestBookings.BusinessNow.Date.AddDays(3).AddHours(18), PublishToSite = true, AllProperties = true, TourId = tourId,
        }, null, false), Ct);

        var booking = (await new Fuse.Web.Client.Api.HttpApi(app.Anonymous()).Send(new GetSiteEvent(Slugs.From(name)), Ct)).Event.Booking;

        booking.ShouldNotBeNull();
        // Still priced (the tour's price), but booked by enquiry.
        (booking.Online, booking.Price, booking.TourId).ShouldBe((false, 25m, tourId));
        booking.TourName.ShouldNotBeNullOrEmpty();
    }

    private Fuse.Web.Client.Api.HttpApi Site => new(app.Anonymous());

    private async Task SqlAsync(string sql, params object[] args)
    {
        await using var scope = TestBookings.TenantScope(app);
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.ExecuteSqlRawAsync(sql, args, Ct);
    }

    [Fact]
    public async Task A_tours_page_carries_what_guests_need_to_know()
    {
        var (tourId, _, slug) = await PublishedTourAsync();
        await SqlAsync("""
            UPDATE Catalog.Tours SET WhatsIncluded = '<ul><li>Bamboo boats</li><li><span>Cooking class</span></li></ul>',
                BookingConfirmationEmailDetails = '<p>Meet at Fuse Old Town</p>', TelephoneNumber = '+84 708 203084', MinCapacity = 1, MaxCapacity = 50,
                ImportantInformation = '<p>Bring&nbsp;water</p>', CancellationPolicy = '<p>Own policy</p>',
                TermsAndConditions = '<p>Waiver terms</p>', WaiverRequired = 0, Description = N'<p>This&nbsp;half-day&nbsp;trip</p>'
            WHERE Id = {0};
            DECLARE @now datetime2 = SYSUTCDATETIME(), @empty uniqueidentifier = '00000000-0000-0000-0000-000000000000';
            INSERT INTO Catalog.TourImages (Id, TourId, ImagePath, ThumbnailImagePath, SortOrder, CreatedBy, CreatedOn, LastModifiedBy)
            VALUES (NEWID(), {0}, 'https://img/2.jpg', 'https://img/2t.jpg', 2, @empty, @now, @empty),
                   (NEWID(), {0}, 'https://img/1.jpg', 'https://img/1t.jpg', 1, @empty, @now, @empty);
            """, tourId);

        var tour = await Site.Send(new GetSiteTour(slug), Ct);

        tour.Included.ShouldBe(["Bamboo boats", "Cooking class"]);
        (tour.Phone, tour.GroupSize).ShouldBe(("+84 708 203084", "Up to 50"));
        tour.MeetingPoints.ShouldBe(["Test Hostel, 1 Test Street"]); // the pick up hostel's address
        tour.MeetingAtHostels.ShouldBeTrue(); // addresses: the page links them to a map
        tour.KnowBeforeYouGo.ShouldBe("<p>Bring water</p>"); // non-breaking spaces made ordinary, so it wraps
        tour.Description.ShouldBe("<p>This half-day trip</p>"); // the description too
        tour.Images.ShouldBe(["https://img/1.jpg", "https://img/2.jpg"]);
        tour.MoreInfo.ShouldBe([new SiteTourInfo("Cancellation policy", "<p>Own policy</p>")]); // no waiver: no waiver terms
        System.Text.Json.JsonSerializer.Serialize(tour).ShouldNotContain("Meet at Fuse Old Town"); // the email's text is only for the email
        tour.LocationName.ShouldNotBeNullOrEmpty();

        await SqlAsync("UPDATE Catalog.Tours SET WaiverRequired = 1, MeetingPoint = N'The jetty, 5 Bạch Đằng' WHERE Id = {0}", tourId);
        tour = await Site.Send(new GetSiteTour(slug), Ct);
        tour.MoreInfo.Select(m => m.Title).ShouldBe(["Cancellation policy", "Waiver terms & conditions"]);
        tour.MeetingPoints.ShouldBe(["The jetty, 5 Bạch Đằng"]);
        tour.MeetingAtHostels.ShouldBeFalse(); // staff's own words, maybe not an address: no map link
    }

    [Fact]
    public async Task A_tours_page_shows_its_itineraries_in_order()
    {
        var (tourId, _, slug) = await PublishedTourAsync();
        var api = await app.AdminApiAsync();
        var draft = Fuse.Admin.Pages.Tours.TourDraft.From(await api.Send(new Fuse.Contracts.Tours.GetTourEditor(tourId), Ct));
        draft.SaveItinerary(null, new Fuse.Contracts.Tours.TourItineraryEdit
        {
            Header = "Half day", Title = "Market and boats", Description = "<p>Intro</p>",
            Sections =
            [
                new() { Title = "Market", SubTitle = "With your chef", Description = "<p>Shop&nbsp;for food</p>", Highlights = "<ul><li>Spices</li></ul>" },
                new() { Title = "Boats" },
            ],
        });
        await api.Send(new Fuse.Contracts.Tours.UpdateTour(tourId, draft.ToChanges()), Ct);

        var itinerary = (await Site.Send(new GetSiteTour(slug), Ct)).Itineraries.ShouldHaveSingleItem();

        (itinerary.Header, itinerary.Title, itinerary.Introduction).ShouldBe(("Half day", "Market and boats", "<p>Intro</p>"));
        itinerary.Sections.Select(s => s.Title).ShouldBe(["Market", "Boats"]);
        itinerary.Sections[0].ShouldBe(new SiteItinerarySection("Market", "With your chef", "<p>Shop for food</p>", "<ul><li>Spices</li></ul>", []));
        itinerary.Sections[1].Description.ShouldBeNull();
    }

    [Fact]
    public async Task A_duration_of_zero_days_is_left_out()
    {
        var (tourId, _, slug) = await PublishedTourAsync();
        await SqlAsync("UPDATE Catalog.Tours SET DayDuration = '0', HourDuration = '2.5' WHERE Id = {0}", tourId);

        (await Site.Send(new GetSiteTour(slug), Ct)).Duration.ShouldBe("2.5 Hours");
    }

    [Fact]
    public async Task No_group_limit_shows_no_group_size()
    {
        var (tourId, _, slug) = await PublishedTourAsync();
        await SqlAsync("UPDATE Catalog.Tours SET MaxCapacity = 99999 WHERE Id = {0}", tourId);

        (await Site.Send(new GetSiteTour(slug), Ct)).GroupSize.ShouldBeNull();
    }

    [Fact]
    public async Task A_tours_page_suggests_other_tours_there_and_its_hostels_to_stay_at()
    {
        var (tourId, _, slug) = await PublishedTourAsync();
        var (otherId, _, _) = await PublishedTourAsync(); // the same location (the tests' first)
        await SqlAsync("UPDATE Catalog.Tours SET Name = {1} WHERE Id = {0}", otherId, $"0 First {otherId:N}"); // among the three shown (by name)
        var hostel = DefaultIdType.NewGuid();
        var location = (await (await app.AdminApiAsync()).Send(new Fuse.Contracts.Locations.ListLocations(), Ct))[0].Id;
        await SqlAsync("""
            DECLARE @now datetime2 = SYSUTCDATETIME(), @empty uniqueidentifier = '00000000-0000-0000-0000-000000000000';
            INSERT INTO Catalog.Properties (Id, Name, Description, AddressLine1, TelephoneNumber, PublishToSite, CloudbedsKey, CloudbedsPropertyId, CloudbedsApiKey, UrlSlug, TenantId, CreatedBy, CreatedOn, LastModifiedBy)
            VALUES ({0}, {1}, 'A hostel', '1 Test Street', '000', 1, 'abc123', 'cb-tour-stay', 'key', {1}, 'fuse', @empty, @now, @empty);
            INSERT INTO Catalog.PropertyDestinationLookups (Id, PropertyId, DestinationId, CreatedBy, CreatedOn, LastModifiedBy)
            VALUES (NEWID(), {0}, {2}, @empty, @now, @empty);
            """, hostel, $"tour-stay-{hostel:N}", location);

        var tour = await Site.Send(new GetSiteTour(slug), Ct);

        tour.MoreTours.ShouldContain(t => t.Id == otherId && t.FromPrice == 25m);
        tour.MoreTours.ShouldNotContain(t => t.Id == tourId);
        tour.MoreTours.Count.ShouldBeLessThanOrEqualTo(3);
        tour.StayHostels.ShouldContain(h => h.Id == hostel && h.Slug == $"tour-stay-{hostel:N}");
    }
}
