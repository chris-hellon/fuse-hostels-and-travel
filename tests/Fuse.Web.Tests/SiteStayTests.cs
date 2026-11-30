using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Fuse.Application.Common.Cloudbeds;
using Fuse.Contracts.Site;
using Fuse.Infrastructure.Persistence;

namespace Fuse.Web.Tests;

/// <summary>Stay the night: each bookable hostel's cheapest dorm bed and private room for a night, from Cloudbeds.</summary>
public sealed class SiteStayTests(TestApp app)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private Fuse.Web.Client.Api.HttpApi Anonymous => new(app.Anonymous());

    private FakeCloudbeds Cloudbeds => (FakeCloudbeds)app.Services.GetRequiredService<ICloudbedsClient>();

    private static DateOnly Tonight => DateOnly.FromDateTime(TestBookings.BusinessNow);

    private async Task HostelAsync(string name, string cloudbedsId)
    {
        await using var scope = TestBookings.TenantScope(app);
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.ExecuteSqlRawAsync("""
            DECLARE @now datetime2 = SYSUTCDATETIME(), @empty uniqueidentifier = '00000000-0000-0000-0000-000000000000';
            INSERT INTO Catalog.Properties (Id, Name, Description, AddressLine1, TelephoneNumber, PublishToSite, CloudbedsKey, CloudbedsPropertyId, CloudbedsApiKey, TenantId, CreatedBy, CreatedOn, LastModifiedBy)
            VALUES (NEWID(), {0}, 'A hostel', '1 Test Street', '000', 1, 'abc123', {1}, 'key', 'fuse', @empty, @now, @empty);
            """, new object[] { name, cloudbedsId }, Ct);
    }

    private void Fresh(DateOnly night) =>
        app.Services.GetRequiredService<IMemoryCache>().Remove(Application.Features.Site.ListSiteStaysHandler.CacheKey(night, night.AddDays(1)));

    [Fact]
    public async Task A_night_lists_each_hostels_cheapest_dorm_bed_and_private_room()
    {
        var run = Guid.NewGuid().ToString("N")[..8];
        await HostelAsync($"Stay Priced {run}", $"cb-priced-{run}");
        await HostelAsync($"Stay Full {run}", $"cb-full-{run}");
        await HostelAsync($"Stay Down {run}", "cb-down");
        Cloudbeds.Availability[$"cb-priced-{run}"] = new("USD", "$",
        [
            new("6 Bed Mixed Dorm", false, 11m, 2),
            new("10 Bed Mixed Dorm", false, 9m, 1),
            new("10 Bed Mixed Dorm", false, 7.65m, 1), // its Book direct rate: the same bed, cheaper
            new("Double Room", true, 32.5m, 4),
            new("Twin Room", true, 30m, 0),
        ]);
        Cloudbeds.Availability[$"cb-full-{run}"] = new("USD", "$", [new("6 Bed Mixed Dorm", false, 11m, 0)]);
        var night = Tonight.AddDays(3);
        Fresh(night);

        var stays = await Anonymous.Send(new ListSiteStays(night), Ct);

        var priced = stays.Single(s => s.Hostel.Name == $"Stay Priced {run}");
        priced.DormFrom.ShouldBe("$7.65");
        priced.PrivateFrom.ShouldBe("$32.50"); // the twin's full
        priced.From.ShouldBe("$7.65");
        priced.BedsLeft.ShouldBe(3); // each type's beds once, not once per rate
        priced.Full.ShouldBeFalse();
        priced.Hostel.Slug.ShouldNotBeNullOrEmpty();

        stays.Single(s => s.Hostel.Name == $"Stay Full {run}").Full.ShouldBeTrue();
        var down = stays.Single(s => s.Hostel.Name == $"Stay Down {run}");
        (down.DormFrom, down.PrivateFrom, down.Full).ShouldBe((null, null, false)); // listed, so its button still shows
    }

    [Fact]
    public async Task A_longer_stay_is_priced_a_night_with_each_rooms_total()
    {
        var run = Guid.NewGuid().ToString("N")[..8];
        await HostelAsync($"Stay Long {run}", $"cb-long-{run}");
        // Cloudbeds' rates are for the whole stay: two nights here.
        Cloudbeds.Availability[$"cb-long-{run}"] = new("USD", "$",
        [
            new("6 Bed En-suite Dorm", false, 24m, 21, "494844"),
            new("6 Bed En-suite Dorm", false, 20.4m, 21, "494844"), // its Book direct rate
            new("Deluxe Double Room", true, 80m, 2, "495349"),
        ]);
        var night = Tonight.AddDays(5);
        app.Services.GetRequiredService<IMemoryCache>().Remove(Application.Features.Site.ListSiteStaysHandler.CacheKey(night, night.AddDays(2)));

        var stay = (await Anonymous.Send(new ListSiteStays(night, night.AddDays(2)), Ct)).Single(s => s.Hostel.Name == $"Stay Long {run}");

        stay.DormFrom.ShouldBe("$10.20");
        stay.PrivateFrom.ShouldBe("$40");
        var dorm = stay.Rooms.Single(r => r.RoomTypeId == "494844");
        (dorm.From, dorm.Amount, dorm.Total, dorm.Left).ShouldBe(("$10.20", 10.2m, "$20.40", 21));
    }

    [Fact]
    public async Task A_stay_of_more_than_the_most_nights_has_no_stays()
    {
        var night = Tonight.AddDays(1);
        (await Anonymous.Send(new ListSiteStays(night, night.AddDays(ListSiteStays.MaxNights + 1)), Ct)).ShouldBeEmpty();
        (await Anonymous.Send(new ListSiteStays(night, night), Ct)).ShouldBeEmpty();
    }

    [Fact]
    public async Task The_booking_link_opens_on_the_room_type_and_dates()
    {
        var run = Guid.NewGuid().ToString("N")[..8];
        await HostelAsync($"Stay Link {run}", $"cb-link-{run}");
        var chrome = await Anonymous.Send(new GetSiteChrome(), Ct);
        var slug = chrome.BookableHostels.Single(h => h.Name == $"Stay Link {run}").Slug;
        var night = Tonight.AddDays(3);

        var link = await Anonymous.Send(new GetHostelBookingLink(slug, night, night.AddDays(1), "DEL"), Ct);

        link.ShouldBe($"https://hotels.cloudbeds.com/reservation/abc123#&checkin={night:yyyy-MM-dd}&checkout={night.AddDays(1):yyyy-MM-dd}&room_type=DEL");
    }

    [Fact]
    public async Task A_night_gone_has_no_stays()
    {
        (await Anonymous.Send(new ListSiteStays(Tonight.AddDays(-1)), Ct)).ShouldBeEmpty();
    }
}
