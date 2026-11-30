using Fuse.Application.Features.Tours;
using Fuse.Contracts.Bookings;

namespace Fuse.Application.Features.Bookings;

/// <summary>
/// The last bookings paid online (by Stripe, or the booking app), kept in memory for the admin's Tour Bookings page to
/// show as they happen. Memory only: nothing is read from the database to ask, and a restart just starts it afresh
/// (the page's Reload still shows everything).
/// </summary>
public sealed class BookingActivityFeed
{
    private const int Kept = 100;
    private readonly Lock _gate = new();
    private readonly LinkedList<BookingActivityItem> _items = [];
    private long _sequence;

    public void Publish(DefaultIdType bookingId, int reference, string text)
    {
        lock (_gate)
        {
            _items.AddLast(new BookingActivityItem(++_sequence, bookingId, reference, text));
            if (_items.Count > Kept)
                _items.RemoveFirst();
        }
    }

    public BookingActivity Since(long after)
    {
        lock (_gate)
            return new BookingActivity(_sequence, after < 0 ? [] : [.. _items.Where(i => i.Sequence > after)]);
    }
}

internal sealed class GetBookingActivityHandler(BookingActivityFeed feed, SupplierScope scope) : IQueryHandler<GetBookingActivity, BookingActivity>
{
    public async ValueTask<BookingActivity> Handle(GetBookingActivity query, CancellationToken cancellationToken)
    {
        var activity = feed.Since(query.After);
        // Suppliers see only their own tours' bookings: they aren't told of others' (the list reloads for them anyway).
        return await scope.TourIdsAsync(cancellationToken) is null ? activity : activity with { Items = [] };
    }
}
