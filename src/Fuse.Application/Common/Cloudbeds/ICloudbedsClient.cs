namespace Fuse.Application.Common.Cloudbeds;

/// <summary>The Cloudbeds PMS API (read-only calls). Each property has its own Cloudbeds account and API key.</summary>
public interface ICloudbedsClient
{
    /// <summary>The guest from one property's account; null when that account doesn't know the guest id.</summary>
    Task<CloudbedsGuest?> GetGuestAsync(string propertyId, string apiKey, string guestId, CancellationToken cancellationToken);

    /// <summary>All of a property's guests with a reservation in <paramref name="status"/> (e.g. "in_house",
    /// "not_checked_in"), every page (legacy getGuestsByStatus, for the guest import).</summary>
    Task<IReadOnlyList<CloudbedsGuest>> ListGuestsByStatusAsync(string propertyId, string apiKey, string status, CancellationToken cancellationToken);

    /// <summary>A property's reservations that the guest is on (as the main or an additional guest).</summary>
    Task<IReadOnlyList<CloudbedsReservation>> ListGuestReservationsAsync(string propertyId, string apiKey, string guestId, CancellationToken cancellationToken);

    /// <summary>A property's reservations in <paramref name="status"/> (checked_in = in house; confirmed = booked; null = any),
    /// optionally only those checking in between the two dates. Without <paramref name="includeRooms"/> Cloudbeds isn't asked
    /// for every room (smaller, quicker pages) and <see cref="CloudbedsReservation.Rooms"/> may be empty.</summary>
    Task<IReadOnlyList<CloudbedsReservation>> ListReservationsAsync(string propertyId, string apiKey, string? status, DateOnly? checkInFrom,
        DateOnly? checkInTo, CancellationToken cancellationToken, bool includeRooms = true);

    /// <summary>A property's room types free from <paramref name="checkIn"/> to <paramref name="checkOut"/> (one room or bed,
    /// one adult; getAvailableRoomTypes), each with its rate for the stay.</summary>
    Task<CloudbedsAvailability> ListAvailableRoomTypesAsync(string propertyId, string apiKey, DateOnly checkIn, DateOnly checkOut,
        CancellationToken cancellationToken);

    /// <summary>A property's room types as set up in Cloudbeds (getRoomTypes): names, descriptions, photos.</summary>
    Task<IReadOnlyList<CloudbedsRoomTypeDetails>> ListRoomTypesAsync(string propertyId, string apiKey, CancellationToken cancellationToken);
}

/// <summary>
/// A room type as Cloudbeds describes it. <see cref="ShortName"/> is the code staff give it ("D", "DEL"), which the site
/// groups rooms by; <see cref="Units"/> is how many rooms (a dorm: beds) it has. The description is HTML.
/// </summary>
public sealed record CloudbedsRoomTypeDetails(string Id, string Name, string? ShortName, string? Description, bool Private, int MaxGuests,
    int Units, IReadOnlyList<string> Photos, IReadOnlyList<string> Features);

/// <summary>What's free for a stay, in the property's currency (e.g. "USD", "$"). <see cref="Answered"/> is false when Cloudbeds
/// replied without an answer (success false, no data): not the same as nothing free.</summary>
public sealed record CloudbedsAvailability(string? CurrencyCode, string? CurrencySymbol, IReadOnlyList<CloudbedsRoomType> RoomTypes,
    bool Answered = true);

/// <summary>A room type that's free at one of its rates (each rate lists the type again): the rate for the stay, and how
/// many rooms (a dorm: beds) are left (shared by the type's rates). <see cref="RateName"/> is the rate's public name
/// ("EXCLUSIVE: 15% OFF – BOOK DIRECT"), null for the standard rate.</summary>
public sealed record CloudbedsRoomType(string Name, bool Private, decimal Rate, int Available, string? Id = null, string? RateId = null,
    string? RateName = null, int MaxGuests = 1);

/// <summary>The fields of Cloudbeds' <c>getReservations</c> we show. <see cref="Status"/> as Cloudbeds sends it
/// (not_confirmed, confirmed, canceled, checked_in, checked_out, no_show).</summary>
public sealed record CloudbedsReservation(string ReservationId, string? Status, DateOnly? StartDate, DateOnly? EndDate, decimal Balance,
    string? Source, IReadOnlyList<CloudbedsRoom> Rooms, string? GuestId = null, string? GuestName = null);

/// <summary>A room (or bed) on a reservation: its type ("6 Bed En-suite Dorm") and, once assigned, its name ("R307 - Bed 109").</summary>
public sealed record CloudbedsRoom(string TypeName, string? RoomName);

/// <summary>The fields of Cloudbeds' <c>getGuest</c> response that we use. Dates arrive as strings (sometimes blank).</summary>
public sealed record CloudbedsGuest
{
    /// <summary>Set by the guest lists (getGuest is asked by id).</summary>
    public string? GuestId { get; init; }
    public string? Email { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public string? Gender { get; init; }
    public string? Phone { get; init; }
    public string? Country { get; init; }
    public string? BirthDate { get; init; }
    public string? DocumentType { get; init; }
    public string? DocumentNumber { get; init; }
    public string? DocumentIssueDate { get; init; }
    public string? DocumentIssuingCountry { get; init; }
    public string? DocumentExpirationDate { get; init; }
    public IReadOnlyList<CloudbedsCustomField> CustomFields { get; init; } = [];
}

public sealed record CloudbedsCustomField(string? Name, string? Value);
