using Shouldly;
using Fuse.Admin.Pages.Tours;
using Fuse.Contracts.Tours;

namespace Fuse.Web.Tests;

/// <summary>
/// The Booking step's Generate from the tour: a starting booking confirmation email made from the tour's own fields (meeting
/// point, duration, know before you go, what's included, cancellation policy), which staff can then change as they like.
/// </summary>
public sealed class TourEmailDraftTests
{
    private static readonly DefaultIdType OldTown = Guid.NewGuid();
    private static readonly DefaultIdType Beach = Guid.NewGuid();

    private static readonly IReadOnlyList<PickupAddress> Pickups =
        [new(OldTown, "Hoi An Old Town", "126 Nguyễn Trường Tộ, Hội An"), new(Beach, "Beach & Bar", "1 An Bang")];

    private static TourInput Tour() => new()
    {
        Name = "Bamboo Boats",
        HourDuration = "4.5",
        PickupPropertyIds = [OldTown],
        ImportantInformation = "<p>Wear clothes you don't mind getting wet</p>",
        WhatsIncluded = "<ul><li>Bamboo basket boat ride</li></ul>",
    };

    [Fact]
    public void It_uses_the_tours_fields_in_order_with_the_hostel_and_the_standard_policy()
    {
        var html = TourEmailDraft.Compose(Tour(), Pickups, "<p>Standard policy</p>");

        html.ShouldBe(
            "<p><strong>Meeting point:</strong> Hoi An Old Town, 126 Nguyễn Trường Tộ, Hội An</p>"
            + "<p><strong>Duration:</strong> 4.5 hours</p>"
            + "<p><strong>Know before you go</strong></p><p>Wear clothes you don't mind getting wet</p>"
            + "<p><strong>What's included</strong></p><ul><li>Bamboo basket boat ride</li></ul>"
            + "<p><strong>Cancellation policy</strong></p><p>Standard policy</p>");
    }

    [Fact]
    public void The_tours_own_meeting_point_and_policy_win_and_text_is_escaped()
    {
        var tour = Tour() with { MeetingPoint = "Jetty <5> & café", CancellationPolicy = "<p>Own policy</p>" };

        var html = TourEmailDraft.Compose(tour, Pickups, "<p>Standard policy</p>");

        html.ShouldContain("<p><strong>Meeting point:</strong> Jetty &lt;5&gt; &amp; café</p>");
        html.ShouldContain("<p>Own policy</p>");
        html.ShouldNotContain("Standard policy");
    }

    [Fact]
    public void Several_hostels_are_listed_and_empty_fields_are_left_out()
    {
        var tour = new TourInput { Name = "Bar hop", DayDuration = "1", PickupPropertyIds = [OldTown, Beach], ImportantInformation = "<p><br></p>" };

        var html = TourEmailDraft.Compose(tour, Pickups, standardPolicy: null);

        html.ShouldBe("<p><strong>Meeting point:</strong> the hostel you're picked up from</p>"
                      + "<ul><li>Hoi An Old Town, 126 Nguyễn Trường Tộ, Hội An</li><li>Beach &amp; Bar, 1 An Bang</li></ul>"
                      + "<p><strong>Duration:</strong> 1 day</p>");
    }

    [Fact]
    public void Nothing_to_go_on_gives_nothing()
    {
        TourEmailDraft.Compose(new TourInput { Name = "Empty" }, Pickups, null).ShouldBe("");
    }
}
