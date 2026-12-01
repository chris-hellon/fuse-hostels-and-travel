using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Fuse.Admin.Pages.Tours;
using Fuse.Contracts.Api;
using Fuse.Contracts.Common;
using Fuse.Contracts.Locations;
using Fuse.Contracts.Tours;

namespace Fuse.Web.Tests;

/// <summary>
/// A tour's itineraries (each with its sections and their photos) are edited in the tour wizard's Itinerary step and saved
/// with the tour, like its prices: the editor sends the whole wanted list and anything left out is removed.
/// </summary>
public sealed class TourItineraryTests(TestApp app)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly FileUpload Png = new("image.png", "image/png", [0x89, 0x50, 0x4E, 0x47, 1, 2, 3]);

    private async Task<(IApi Api, TourDraft Draft)> NewTourAsync(Action<TourDraft>? setup = null)
    {
        var api = await app.AdminApiAsync();
        var pickups = await api.Send(new ListPickupProperties(), Ct);
        var locations = await api.Send(new ListLocations(), Ct);

        var draft = TourDraft.New();
        draft.Details.Name = $"Itinerary tour {Guid.NewGuid():N}";
        draft.Details.Description = "<p>Lovely</p>";
        draft.Details.DayDuration = "3";
        draft.Details.LocationIds = [locations[0].Id];
        draft.Details.PickupPropertyIds = [Guid.Parse(pickups.Single(p => p.Name == TestApp.SeedPropertyName).Id)];
        draft.SavePrice(null, new TourPriceInput { Title = "Per Person", Price = 150, DayDuration = 3 });
        setup?.Invoke(draft);

        var id = await api.Send(new CreateTour(draft.ToChanges()), Ct);
        return (api, await LoadAsync(api, id));
    }

    private async Task<TourDraft> LoadAsync(IApi api, DefaultIdType id) => TourDraft.From(await api.Send(new GetTourEditor(id), Ct));

    private Task SaveAsync(IApi api, TourDraft draft) => api.Send(new UpdateTour(draft.Id!.Value, draft.ToChanges()), Ct).AsTask();

    private static TourItinerarySectionEdit Day(int n, params TourItineraryImage[] images) => new()
    {
        Title = $"Day {n}",
        SubTitle = $"Stop {n}",
        Description = $"<p>What happens on day {n}</p>",
        Highlights = $"<ul><li>Highlight {n}</li></ul>",
        Images = [.. images],
    };

    private static TourItineraryEdit Itinerary(string header, params TourItinerarySectionEdit[] sections) => new()
    {
        Header = header,
        Title = $"{header} loop",
        Description = $"<p>The {header} version</p>",
        Sections = [.. sections],
    };

    [Fact]
    public async Task A_new_tours_itineraries_are_saved_with_it_in_order()
    {
        var (api, tour) = await NewTourAsync(d =>
        {
            d.SaveItinerary(null, Itinerary("3 Days", Day(1), Day(2), Day(3)));
            d.SaveItinerary(null, Itinerary("4 Days", Day(1)));
        });

        tour.Itineraries.Select(i => i.Header).ShouldBe(["3 Days", "4 Days"]);
        var first = tour.Itineraries[0];
        first.Id.ShouldNotBeNull();
        first.Title.ShouldBe("3 Days loop");
        first.Description.ShouldBe("<p>The 3 Days version</p>");
        first.Sections.Select(s => s.Title).ShouldBe(["Day 1", "Day 2", "Day 3"]);
        first.Sections[1].SubTitle.ShouldBe("Stop 2");
        first.Sections[1].Description.ShouldBe("<p>What happens on day 2</p>");
        first.Sections[1].Highlights.ShouldBe("<ul><li>Highlight 2</li></ul>");
        first.Sections.ShouldAllBe(s => s.Id != null);
    }

    [Fact]
    public async Task Section_photos_are_attached_on_save_and_removed_ones_go()
    {
        var (api, tour) = await NewTourAsync(d => d.SaveItinerary(null, Itinerary("3 Days", Day(1))));
        var a = await api.Send(new UploadTourImage(Png with { FileName = "a.png" }), Ct);
        var b = await api.Send(new UploadTourImage(Png with { FileName = "b.png" }), Ct);

        var edited = tour.Itineraries[0] with { Sections = [tour.Itineraries[0].Sections[0] with { Images = [new(null, a), new(null, b)] }] };
        tour.SaveItinerary(0, edited);
        await SaveAsync(api, tour);

        var saved = await LoadAsync(api, tour.Id!.Value);
        var photos = saved.Itineraries[0].Sections[0].Images;
        photos.Count.ShouldBe(2);
        photos.ShouldAllBe(p => p.Id != null);
        photos[0].Url.ShouldStartWith(a.Split('?')[0]);
        photos[1].Url.ShouldStartWith(b.Split('?')[0]);

        var section = saved.Itineraries[0].Sections[0];
        saved.SaveItinerary(0, saved.Itineraries[0] with { Sections = [section with { Images = [section.Images[1]] }] });
        await SaveAsync(api, saved);
        (await LoadAsync(api, tour.Id!.Value)).Itineraries[0].Sections[0].Images.ShouldHaveSingleItem().Url.ShouldStartWith(b.Split('?')[0]);
    }

    [Fact]
    public async Task Edits_reorder_clear_and_remove_and_nothing_else_is_lost()
    {
        var (api, tour) = await NewTourAsync(d =>
        {
            d.SaveItinerary(null, Itinerary("3 Days", Day(1), Day(2), Day(3)));
            d.SaveItinerary(null, Itinerary("4 Days", Day(1)));
            d.SaveItinerary(null, Itinerary("5 Days", Day(1)));
        });
        var keptId = tour.Itineraries[0].Id;

        var three = tour.Itineraries[0];
        tour.SaveItinerary(0, three with
        {
            Header = "Three days",
            Title = null,
            Sections = [three.Sections[2], three.Sections[0] with { SubTitle = "" }], // day 2 removed, day 3 first
        });
        tour.RemoveItinerary(tour.Itineraries[1]);
        tour.MoveItinerary(1, -1); // 5 Days before Three days
        await SaveAsync(api, tour);

        var saved = await LoadAsync(api, tour.Id!.Value);
        saved.Itineraries.Select(i => i.Header).ShouldBe(["5 Days", "Three days"]);
        var edited = saved.Itineraries[1];
        edited.Id.ShouldBe(keptId);
        edited.Title.ShouldBeNull();
        edited.Sections.Select(s => s.Title).ShouldBe(["Day 3", "Day 1"]);
        edited.Sections[1].SubTitle.ShouldBeNull();

        await using var scope = TestBookings.TenantScope(app);
        var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.AppDbContext>();
        (await db.TourItineraries.CountAsync(i => i.TourId == tour.Id, Ct)).ShouldBe(2);
        (await db.TourItinerarySections.CountAsync(s => s.TourItineraryId == keptId, Ct)).ShouldBe(2);
    }

    [Fact]
    public async Task A_save_without_itineraries_leaves_them_alone()
    {
        var (api, tour) = await NewTourAsync(d => d.SaveItinerary(null, Itinerary("3 Days", Day(1))));

        await api.Send(new UpdateTour(tour.Id!.Value, tour.ToChanges() with { Itineraries = null }), Ct);

        (await LoadAsync(api, tour.Id!.Value)).Itineraries.ShouldHaveSingleItem().Sections.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task An_itinerary_needs_a_header_and_each_section_a_title()
    {
        var (api, tour) = await NewTourAsync();

        tour.SaveItinerary(null, Itinerary("") with { });
        await Should.ThrowAsync<RequestValidationException>(() => SaveAsync(api, tour));

        tour.RemoveItinerary(tour.Itineraries[0]);
        tour.SaveItinerary(null, Itinerary("3 Days", Day(1) with { Title = " " }));
        await Should.ThrowAsync<RequestValidationException>(() => SaveAsync(api, tour));
    }

    [Fact]
    public async Task Photos_from_anywhere_else_are_refused()
    {
        var (api, tour) = await NewTourAsync();

        tour.SaveItinerary(null, Itinerary("3 Days", Day(1, new TourItineraryImage(null, "https://example.invalid/assets/images/evil.png"))));

        await Should.ThrowAsync<RequestValidationException>(() => SaveAsync(api, tour));
    }

    [Fact]
    public async Task Another_tours_sections_cannot_be_taken_over()
    {
        var (_, other) = await NewTourAsync(d => d.SaveItinerary(null, Itinerary("3 Days", Day(1))));
        var (api, tour) = await NewTourAsync();

        tour.SaveItinerary(null, Itinerary("Mine", other.Itineraries[0].Sections[0]));

        await Should.ThrowAsync<BusinessRuleException>(() => SaveAsync(api, tour));
    }
}
