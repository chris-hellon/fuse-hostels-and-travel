using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Fuse.Admin.Pages.Tours;
using Fuse.Contracts.Api;
using Fuse.Contracts.Tours;
using Fuse.Infrastructure.Persistence;

namespace Fuse.Web.Tests;

/// <summary>
/// A tour's meeting point and cancellation policy are its own fields, each falling back when left empty: the meeting point
/// to the pick up hostel's address, the policy to the standard one every tour shares.
/// </summary>
public sealed class TourFallbackTests(TestApp app)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private const string Standard = "<p>Standard: full refund up to 7 days before.</p>";

    private async Task<TourDraft> LoadAsync(IApi api, DefaultIdType id) => TourDraft.From(await api.Send(new GetTourEditor(id), Ct));

    [Fact]
    public async Task A_tour_keeps_its_own_meeting_point_and_policy_and_blanks_mean_the_defaults()
    {
        var api = await app.AdminApiAsync();
        var (tourId, _) = await TestBookings.TourWithDepartureAsync(app, api, TestBookings.BusinessNow.AddDays(9), Ct);

        var tour = await LoadAsync(api, tourId);
        tour.Details.MeetingPoint.ShouldBeNull();
        tour.Details.CancellationPolicy.ShouldBeNull();

        tour.Details.MeetingPoint = "  The river jetty, 5 Bach Dang  ";
        tour.Details.CancellationPolicy = "<p>Own policy</p>";
        await api.Send(new UpdateTour(tourId, tour.ToChanges()), Ct);
        var saved = await LoadAsync(api, tourId);
        saved.Details.MeetingPoint.ShouldBe("The river jetty, 5 Bach Dang");
        saved.Details.CancellationPolicy.ShouldBe("<p>Own policy</p>");

        saved.Details.MeetingPoint = " ";
        saved.Details.CancellationPolicy = null;
        await api.Send(new UpdateTour(tourId, saved.ToChanges()), Ct);
        var cleared = await LoadAsync(api, tourId);
        cleared.Details.MeetingPoint.ShouldBeNull();
        cleared.Details.CancellationPolicy.ShouldBeNull();
    }

    [Fact]
    public async Task The_defaults_are_the_standard_policy_and_each_hostels_address()
    {
        var api = await app.AdminApiAsync();

        await api.Send(new SaveStandardCancellationPolicy(Standard), Ct);
        await api.Send(new SaveStandardCancellationPolicy(Standard), Ct); // one row, updated

        var defaults = await api.Send(new GetTourDefaults(), Ct);
        defaults.StandardCancellationPolicy.ShouldBe(Standard);
        defaults.Pickups.Single(p => p.Name == TestApp.SeedPropertyName).MeetingPoint.ShouldBe("Test Hostel, 1 Test Street");

        await using var scope = TestBookings.TenantScope(app);
        (await scope.ServiceProvider.GetRequiredService<AppDbContext>().TourSettings.CountAsync(Ct)).ShouldBe(1);

    }

    [Fact]
    public async Task Tours_keep_their_own_policy_unless_ticked_to_use_the_standard()
    {
        var api = await app.AdminApiAsync();
        var start = TestBookings.BusinessNow.AddDays(20);
        var (keptId, _) = await TestBookings.TourWithDepartureAsync(app, api, start, Ct);
        var (switchedId, _) = await TestBookings.TourWithDepartureAsync(app, api, start, Ct);
        var (plainId, _) = await TestBookings.TourWithDepartureAsync(app, api, start, Ct);
        foreach (var id in new[] { keptId, switchedId })
        {
            var tour = await LoadAsync(api, id);
            tour.Details.CancellationPolicy = "<p>Own: 3 days</p>";
            await api.Send(new UpdateTour(id, tour.ToChanges()), Ct);
        }

        var own = await api.Send(new ListOwnCancellationPolicies(), Ct);
        own.ShouldContain(t => t.TourId == keptId && t.Policy == "<p>Own: 3 days</p>");
        own.ShouldContain(t => t.TourId == switchedId);
        own.ShouldNotContain(t => t.TourId == plainId);

        await api.Send(new SaveStandardCancellationPolicy(Standard, [switchedId]), Ct);

        (await LoadAsync(api, keptId)).Details.CancellationPolicy.ShouldBe("<p>Own: 3 days</p>");
        (await LoadAsync(api, switchedId)).Details.CancellationPolicy.ShouldBeNull();
        (await LoadAsync(api, plainId)).Details.CancellationPolicy.ShouldBeNull();
        (await api.Send(new GetTourDefaults(), Ct)).StandardCancellationPolicy.ShouldBe(Standard);

        // Saving without any ticked changes no tour.
        await api.Send(new SaveStandardCancellationPolicy(Standard), Ct);
        (await LoadAsync(api, keptId)).Details.CancellationPolicy.ShouldBe("<p>Own: 3 days</p>");
    }

    [Fact]
    public async Task The_website_shows_the_standard_policy_for_a_tour_without_its_own()
    {
        var api = await app.AdminApiAsync();
        await api.Send(new SaveStandardCancellationPolicy(Standard), Ct);
        var (tourId, _) = await TestBookings.TourWithDepartureAsync(app, api, TestBookings.BusinessNow.AddDays(9), Ct);
        await using (var scope = TestBookings.TenantScope(app))
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database
                .ExecuteSqlRawAsync("UPDATE Catalog.Tours SET PublishToSite = 1 WHERE Id = {0}", new object[] { tourId }, Ct);
        var slug = Fuse.Shared.Text.Slugs.From((await LoadAsync(api, tourId)).Details.Name);

        var tour = await new Fuse.Web.Client.Api.HttpApi(app.Anonymous()).Send(new Fuse.Contracts.Site.GetSiteTour(slug), Ct);

        tour.MoreInfo.ShouldContain(new Fuse.Contracts.Site.SiteTourInfo("Cancellation policy", Standard));
    }
}
