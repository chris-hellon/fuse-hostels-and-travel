using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Fuse.Application.Features.Bookings;
using Fuse.Infrastructure.Persistence;

namespace Fuse.Web.Tests;

/// <summary>
/// The website's order confirmation shows each tour as its page does: where to meet (the tour's own meeting point, else
/// the pick up hostel's address), know before you go, what's included and the cancellation policy. The booking
/// confirmation email's text is only ever in the email.
/// </summary>
public sealed class ConfirmedOrderTests(TestApp app)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<Fuse.Contracts.Bookings.ConfirmedTour> ConfirmedTourAsync(string tourSql)
    {
        var api = await app.AdminApiAsync();
        var start = TestBookings.BusinessNow.Date.AddDays(15).AddHours(9);
        var (tourId, dateId) = await TestBookings.TourWithDepartureAsync(app, api, start, Ct);
        await using var scope = TestBookings.TenantScope(app);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.ExecuteSqlRawAsync($"UPDATE Catalog.Tours SET {tourSql} WHERE Id = {{0}}", new object[] { tourId }, Ct);
        var invoice = await TestBookings.BookAsync(app, tourId, dateId, start, DateTime.UtcNow, Ct);
        var bookingId = await db.Bookings.Where(b => b.InvoiceId == invoice).Select(b => b.Id).SingleAsync(Ct);
        return (await ConfirmedOrders.LoadAsync(db, bookingId, Ct)).Tours.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task A_tour_shows_where_to_meet_what_to_know_and_its_policy_but_never_the_email_text()
    {
        var tour = await ConfirmedTourAsync("""
            BookingConfirmationEmailDetails = '<p>Email only: your guide calls the night before</p>',
            ImportantInformation = '<p>Bring&nbsp;a towel</p>', CancellationPolicy = '<p>Own policy</p>',
            WhatsIncluded = '<ul><li>Lunch</li></ul>'
            """);

        tour.MeetingPoint.ShouldBe("Test Hostel, 1 Test Street"); // the booked pick up hostel's address
        tour.KnowBeforeYouGo.ShouldBe("<p>Bring a towel</p>");
        tour.CancellationPolicy.ShouldBe("<p>Own policy</p>");
        tour.Included.ShouldBe("<ul><li>Lunch</li></ul>");
        System.Text.Json.JsonSerializer.Serialize(tour).ShouldNotContain("Email only");
    }

    [Fact]
    public async Task A_tours_own_meeting_point_wins()
    {
        var tour = await ConfirmedTourAsync("MeetingPoint = N'The jetty, 5 Bạch Đằng'");

        tour.MeetingPoint.ShouldBe("The jetty, 5 Bạch Đằng");
    }
}
