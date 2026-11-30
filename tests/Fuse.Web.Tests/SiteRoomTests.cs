using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Fuse.Application.Common.Cloudbeds;
using Fuse.Contracts.Site;
using Fuse.Infrastructure.Persistence;

namespace Fuse.Web.Tests;

/// <summary>A hostel's Accommodation from Cloudbeds: its room types, a card per short name.</summary>
public sealed class SiteRoomTests(TestApp app)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private Fuse.Web.Client.Api.HttpApi Anonymous => new(app.Anonymous());

    private FakeCloudbeds Cloudbeds => (FakeCloudbeds)app.Services.GetRequiredService<ICloudbedsClient>();

    private async Task<DefaultIdType> HostelAsync(string cloudbedsId)
    {
        var id = DefaultIdType.NewGuid();
        await using var scope = TestBookings.TenantScope(app);
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.ExecuteSqlRawAsync("""
            DECLARE @now datetime2 = SYSUTCDATETIME(), @empty uniqueidentifier = '00000000-0000-0000-0000-000000000000';
            INSERT INTO Catalog.Properties (Id, Name, Description, AddressLine1, TelephoneNumber, PublishToSite, CloudbedsKey, CloudbedsPropertyId, CloudbedsApiKey, TenantId, CreatedBy, CreatedOn, LastModifiedBy)
            VALUES ({0}, {1}, 'A hostel', '1 Test Street', '000', 1, 'abc123', {2}, 'key', 'fuse', @empty, @now, @empty);
            """, new object[] { id, $"Rooms Hostel {cloudbedsId}", cloudbedsId }, Ct);
        return id;
    }

    private static CloudbedsRoomTypeDetails Type(string id, string name, string? code, bool isPrivate, int units, string? description = null, params string[] photos) =>
        new(id, name, code, description, isPrivate, isPrivate ? 2 : 1, units, photos, ["Air-conditioning"]);

    [Fact]
    public async Task Room_types_sharing_a_short_name_are_one_card_and_dorms_come_first()
    {
        var run = Guid.NewGuid().ToString("N")[..8];
        var hostel = await HostelAsync($"cb-rooms-{run}");
        Cloudbeds.RoomTypes[$"cb-rooms-{run}"] =
        [
            Type("1", "Deluxe Double Room", "P", true, 2, "<span>Bright and spacious! 1 double bed | Private en-suite bathroom</span><br>", "double.jpg"),
            Type("2", "6 Bed En-suite Dorm", "D", false, 54, "<span>Room for you &amp; your crew! 3 bunks = 6 beds | Lockers</span>", "six.jpg", "six-2.jpg"),
            Type("3", "8 Bed En-suite Female Dorm", "D", false, 8, null, "female.jpg"),
            Type("4", "Suite Twin Room", "SUI", true, 1, "Plain words, no bars."),
        ];

        var rooms = await Anonymous.Send(new ListSiteRooms(hostel), Ct);

        rooms.Select(r => r.Name).ShouldBe(["Dorms", "Deluxe Double Room", "Suite Twin Room"]);
        var dorms = rooms[0];
        dorms.Types.Select(t => t.Id).ShouldBe(["2", "3"]);
        dorms.ImagePath.ShouldBe("six.jpg"); // the biggest dorm's photo
        var six = dorms.Types[0];
        six.Intro.ShouldBe("Room for you & your crew!");
        six.Points.ShouldBe(["3 bunks = 6 beds", "Lockers"]);
        six.Images.ShouldBe(["six.jpg", "six-2.jpg"]);
        dorms.Types[1].Points.ShouldBe(["Air-conditioning"]); // no description: its features
        rooms[1].Types.Single().Private.ShouldBeTrue();
        rooms[2].Types.Single().Intro.ShouldBe("Plain words, no bars.");
    }

    [Fact]
    public async Task Two_groups_of_dorms_are_named_by_the_words_their_rooms_share()
    {
        var run = Guid.NewGuid().ToString("N")[..8];
        var hostel = await HostelAsync($"cb-named-{run}");
        Cloudbeds.RoomTypes[$"cb-named-{run}"] =
        [
            Type("1", "6 Bed Mixed Dorm", "D", false, 6),
            Type("2", "8 Bed Mixed Dorm", "D", false, 8),
            Type("3", "6 Bed En-suite Female Dorm", "FD", false, 6),
            Type("4", "8 Bed En-suite Female Dorm", "FD", false, 8),
        ];

        (await Anonymous.Send(new ListSiteRooms(hostel), Ct)).Select(r => r.Name).ShouldBe(["Mixed Dorms", "En-suite Female Dorms"]);
    }

    [Fact]
    public async Task No_cards_when_Cloudbeds_does_not_answer_so_the_page_shows_the_admins_rooms()
    {
        var hostel = await HostelAsync("cb-down");
        (await Anonymous.Send(new ListSiteRooms(hostel), Ct)).ShouldBeEmpty();
    }
}
