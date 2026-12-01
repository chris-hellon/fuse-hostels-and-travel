using System.Text.Json;
using Fuse.Contracts.Site;
using Fuse.Site.Interop;

namespace Fuse.Site.Components.Booking;

/// <summary>
/// The visitor's basket (legacy's session basket): the tour departures they mean to book, and a stay at one hostel (with
/// Site:HostelBooking = Basket), kept in the browser until checkout. Owned by the layout and cascaded to pages. Prices here are for show; checkout prices on the server.
/// </summary>
public sealed class Basket
{
    private const string StorageKey = "fuse-basket";

    private List<BasketItem> _items = [];
    private FuseJs? _js;

    public IReadOnlyList<BasketItem> Items => _items;

    /// <summary>The booking made at checkout and waiting for payment (replaced if they check out again).</summary>
    public DefaultIdType? PendingBookingId { get; private set; }

    /// <summary>
    /// The staff member whose booking QR code a tour was added from (legacy's staff booking link): checkout credits
    /// the booking to them, and prices the basket as they would (tours shown only by QR code, prices not published to the website).
    /// </summary>
    public DefaultIdType? StaffId { get; private set; }
    /// <summary>The stay at one hostel for one set of dates, if any.</summary>
    public BasketStay? Stay { get; private set; }

    public int Count => _items.Count + (Stay?.Rooms.Count ?? 0);
    public decimal Total => _items.Sum(i => i.Total) + (Stay?.Total ?? 0);

    /// <summary>False until read from the browser (never while prerendering).</summary>
    public bool Loaded { get; private set; }

    public event Action? Changed;

    internal async Task LoadAsync(FuseJs js)
    {
        _js = js;
        var json = await js.InvokeAsync<string?>("readStorage", StorageKey);
        try
        {
            var stored = string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<Stored>(json);
            (_items, PendingBookingId, StaffId, Stay) = (stored?.Items ?? [], stored?.PendingBookingId, stored?.StaffId, stored?.Stay);
        }
        catch (JsonException)
        {
            (_items, PendingBookingId, StaffId, Stay) = ([], null, null, null); // an older or damaged basket
        }
        Loaded = true;
        Changed?.Invoke();
    }

    /// <summary>Adds a departure, or (as legacy) updates it if it's already in the basket. From a staff booking link,
    /// the whole basket is then credited to that staff member.</summary>
    public Task AddAsync(BasketItem item, DefaultIdType? staffId = null)
    {
        StaffId = staffId ?? StaffId;
        var at = _items.FindIndex(i => i.DepartureId == item.DepartureId);
        if (at >= 0)
            _items[at] = item;
        else
            _items.Add(item);
        return SaveAsync();
    }

    public Task RemoveAsync(DefaultIdType departureId)
    {
        _items.RemoveAll(i => i.DepartureId == departureId);
        return SaveAsync();
    }

    /// <summary>Paid: nothing left to book.</summary>
    public Task ClearAsync()
    {
        _items.Clear();
        (PendingBookingId, StaffId, Stay) = (null, null, null);
        return SaveAsync();
    }

    /// <summary>
    /// Sets how many of a room type at a rate the stay has (0 takes it off). A stay at another hostel or other dates is
    /// replaced (the page asks first); a stay with no rooms left is cleared.
    /// </summary>
    public Task SetStayRoomAsync(BasketStay stay, BasketStayRoom room)
    {
        var current = Stay is { } kept && kept.HostelId == stay.HostelId && kept.CheckIn == stay.CheckIn && kept.CheckOut == stay.CheckOut
            ? kept
            : stay with { Rooms = [] };
        var rooms = current.Rooms.Where(r => !(r.RoomTypeId == room.RoomTypeId && r.RateId == room.RateId)).ToList();
        if (room.Quantity > 0)
            rooms.Add(room);
        Stay = rooms.Count == 0 ? null : current with { Rooms = rooms };
        return SaveAsync();
    }

    public Task ClearStayAsync()
    {
        Stay = null;
        return SaveAsync();
    }

    /// <summary>The stay as the server prices it, or null.</summary>
    public BasketStayRequest? StayRequest() => Stay is { } stay
        ? new BasketStayRequest(stay.HostelId, stay.CheckIn, stay.CheckOut, [.. stay.Rooms.Select(r => new BasketStayRoomRequest(r.RoomTypeId, r.RateId, r.Quantity, r.Guests))])
        : null;

    public Task SetPendingBookingAsync(DefaultIdType bookingId)
    {
        PendingBookingId = bookingId;
        return SaveAsync();
    }

    public BasketItem? Find(DefaultIdType departureId) => _items.FirstOrDefault(i => i.DepartureId == departureId);

    /// <summary>
    /// The trip's hostel and days, for what's on while they're here: the stay's nights; else the tours' days (at a hostel
    /// where the first one is, when known). Null when the basket's empty.
    /// </summary>
    public (DefaultIdType? HostelId, DateOnly From, DateOnly Until)? TripDays()
    {
        if (Stay is { } stay)
            return (stay.HostelId, stay.CheckIn, stay.CheckOut);
        if (_items.Count == 0)
            return null;
        var first = _items.MinBy(i => i.Start)!;
        var last = _items.Max(i => i.Start);
        return (first.StayHostels.FirstOrDefault()?.Id, DateOnly.FromDateTime(first.Start), DateOnly.FromDateTime(last).AddDays(1));
    }

    /// <summary>A tour's page, through the staff booking link while the basket has one (a tour shown only by QR code
    /// has no public page).</summary>
    public string TourLink(string slug) => StaffId is { } staff ? $"/tours/staff-booking/{slug}/{staff}" : $"/tours/{slug}";

    private async Task SaveAsync()
    {
        Changed?.Invoke();
        if (_js is not null)
            await _js.InvokeVoidAsync("writeStorage", StorageKey,
                _items.Count == 0 && PendingBookingId is null && Stay is null ? null : JsonSerializer.Serialize(new Stored(_items, PendingBookingId, StaffId, Stay)));
    }

    private sealed record Stored(List<BasketItem> Items, DefaultIdType? PendingBookingId, DefaultIdType? StaffId = null, BasketStay? Stay = null);
}

/// <summary>A departure in the basket, with what the basket shows about it.</summary>
public sealed record BasketItem
{
    public DefaultIdType TourId { get; init; }
    public string TourName { get; init; } = "";
    public string TourSlug { get; init; } = "";
    public string? ImagePath { get; init; }
    public DefaultIdType DepartureId { get; init; }
    public DateTime Start { get; init; }
    public DateTime End { get; init; }
    public string PriceTitle { get; init; } = "";
    /// <summary>Per guest, when added (checkout uses the current price).</summary>
    public decimal UnitPrice { get; init; }
    public int Guests { get; init; }
    public string? Pickup { get; init; }
    /// <summary>The hostels in the tour's location a stay can be booked at (Your trip's "Add a bed"); none in older baskets.</summary>
    public IReadOnlyList<SiteStayHostel> StayHostels { get; init; } = [];

    public decimal Total => UnitPrice * Guests;
}

/// <summary>The basket's stay: one hostel, one set of dates, and its rooms (each a room type at one rate).</summary>
public sealed record BasketStay
{
    public DefaultIdType HostelId { get; init; }
    public string HostelName { get; init; } = "";
    public string HostelSlug { get; init; } = "";
    public DateOnly CheckIn { get; init; }
    public DateOnly CheckOut { get; init; }
    public IReadOnlyList<BasketStayRoom> Rooms { get; init; } = [];

    public int Nights => CheckOut.DayNumber - CheckIn.DayNumber;
    public decimal Total => Rooms.Sum(r => r.Total);
    /// <summary>Everyone staying: a dorm's beds, a private room's guests.</summary>
    public int Guests => Rooms.Sum(r => r.Private ? r.Guests * r.Quantity : r.Quantity);
}

/// <summary>A room type at one rate in the stay, with what the page showed (checkout prices it again).</summary>
public sealed record BasketStayRoom
{
    public string RoomTypeId { get; init; } = "";
    public string RoomTypeName { get; init; } = "";
    public bool Private { get; init; }
    public int MaxGuests { get; init; } = 1;
    public string RateId { get; init; } = "";
    public string RateName { get; init; } = "";
    /// <summary>Beds (a dorm) or rooms.</summary>
    public int Quantity { get; init; }
    /// <summary>A private room's guests (each room); a dorm's are its beds.</summary>
    public int Guests { get; init; } = 1;
    /// <summary>For the whole stay, a bed or a room.</summary>
    public decimal UnitPrice { get; init; }
    public decimal? StandardUnitPrice { get; init; }

    public decimal Total => UnitPrice * Quantity;
}
