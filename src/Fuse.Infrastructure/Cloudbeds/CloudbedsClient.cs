using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Fuse.Application.Common.Cloudbeds;

namespace Fuse.Infrastructure.Cloudbeds;

/// <summary>Cloudbeds API v1.1 over a typed HttpClient (base address set at registration). GETs only.</summary>
internal sealed class CloudbedsClient(HttpClient http) : ICloudbedsClient
{
    public async Task<CloudbedsGuest?> GetGuestAsync(string propertyId, string apiKey, string guestId, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"getGuest?propertyID={Uri.EscapeDataString(propertyId)}&guestID={Uri.EscapeDataString(guestId)}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        using var response = await http.SendAsync(request, cancellationToken);
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
            return null;
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<Envelope>(cancellationToken);
        if (body is not { Success: true, Data: { } data })
            return null;

        return new CloudbedsGuest
        {
            FirstName = data.FirstName,
            LastName = data.LastName,
            Gender = data.Gender,
            Phone = data.Phone,
            Country = data.Country,
            BirthDate = data.BirthDate,
            DocumentType = data.DocumentType,
            DocumentNumber = data.DocumentNumber,
            DocumentIssueDate = data.DocumentIssueDate,
            DocumentIssuingCountry = data.DocumentIssuingCountry,
            DocumentExpirationDate = data.DocumentExpirationDate,
            CustomFields = data.CustomFields?.Select(f => new CloudbedsCustomField(f.CustomFieldName, f.CustomFieldValue)).ToList() ?? [],
        };
    }

    public async Task<IReadOnlyList<CloudbedsGuest>> ListGuestsByStatusAsync(string propertyId, string apiKey, string status, CancellationToken cancellationToken)
    {
        const int PageSize = 100;
        var guests = new List<CloudbedsGuest>();
        for (var page = 1; page <= 100; page++) // a bound: 10,000 guests
        {
            using var request = new HttpRequestMessage(HttpMethod.Get,
                $"getGuestsByStatus?propertyID={Uri.EscapeDataString(propertyId)}&status={Uri.EscapeDataString(status)}&pageNumber={page}&pageSize={PageSize}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            using var response = await http.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            var body = await response.Content.ReadFromJsonAsync<ListEnvelope>(cancellationToken);
            if (body is not { Success: true, Data: { Count: > 0 } data })
                break;
            guests.AddRange(data.Select(g => new CloudbedsGuest
            {
                GuestId = g.GuestId,
                Email = g.Email,
                FirstName = g.FirstName,
                LastName = g.LastName,
                Gender = g.Gender,
                Phone = g.Phone,
                Country = g.Country,
                BirthDate = g.BirthDate,
                DocumentType = g.DocumentType,
                DocumentNumber = g.DocumentNumber,
                DocumentIssueDate = g.DocumentIssueDate,
                DocumentIssuingCountry = g.DocumentIssuingCountry,
                DocumentExpirationDate = g.DocumentExpirationDate,
                CustomFields = g.CustomFields?.Select(f => new CloudbedsCustomField(f.CustomFieldName, f.CustomFieldValue)).ToList() ?? [],
            }));
            if (guests.Count >= body.Total || data.Count < PageSize)
                break;
        }
        return guests;
    }

    public Task<IReadOnlyList<CloudbedsReservation>> ListGuestReservationsAsync(string propertyId, string apiKey, string guestId, CancellationToken cancellationToken) =>
        ReservationsAsync(propertyId, apiKey, $"guestID={Uri.EscapeDataString(guestId)}&sortByRecent=true", true, cancellationToken);

    public Task<IReadOnlyList<CloudbedsReservation>> ListReservationsAsync(string propertyId, string apiKey, string? status, DateOnly? checkInFrom,
        DateOnly? checkInTo, CancellationToken cancellationToken, bool includeRooms = true) =>
        ReservationsAsync(propertyId, apiKey, string.Join("&", new[]
        {
            status is null ? null : $"status={Uri.EscapeDataString(status)}",
            checkInFrom is { } from ? $"checkInFrom={from:yyyy-MM-dd}" : null,
            checkInTo is { } to ? $"checkInTo={to:yyyy-MM-dd}" : null,
            "sortByRecent=false",
        }.OfType<string>()), includeRooms, cancellationToken);

    internal const int ReservationPageSize = 100;
    /// <summary>A bound: 6,000 reservations per ask (three months of check-ins at a busy hostel is already ~2,000+).</summary>
    internal const int MaxReservationPages = 60;
    /// <summary>Pages asked at once (per property), to stay well inside Cloudbeds' rate limits.</summary>
    internal const int ReservationPagesAtOnce = 4;

    /// <summary>
    /// Every page of getReservations: the first, whose <c>total</c> says how many more there are, then the rest at once
    /// (<see cref="ReservationPagesAtOnce"/> at a time), kept in page order. As before, stops at a page that's missing or
    /// short, and at <see cref="MaxReservationPages"/>.
    /// </summary>
    private async Task<IReadOnlyList<CloudbedsReservation>> ReservationsAsync(string propertyId, string apiKey, string filter, bool includeRooms,
        CancellationToken cancellationToken)
    {
        var first = await ReservationPageAsync(propertyId, apiKey, filter, includeRooms, 1, cancellationToken);
        if (first is null)
            return [];
        var reservations = new List<CloudbedsReservation>(first.Reservations);
        var pages = Math.Min(MaxReservationPages, (first.Total + ReservationPageSize - 1) / ReservationPageSize);
        if (first.Count < ReservationPageSize || pages <= 1)
            return reservations;

        using var gate = new SemaphoreSlim(ReservationPagesAtOnce); // WhenAll waits for every page, so nothing outlives it
        var rest = await Task.WhenAll(Enumerable.Range(2, pages - 1).Select(async page =>
        {
            await gate.WaitAsync(cancellationToken);
            try
            {
                return await ReservationPageAsync(propertyId, apiKey, filter, includeRooms, page, cancellationToken);
            }
            finally
            {
                gate.Release();
            }
        }));
        foreach (var page in rest)
        {
            if (page is null)
                break;
            reservations.AddRange(page.Reservations);
            if (page.Count < ReservationPageSize)
                break;
        }
        return reservations;
    }

    /// <param name="Total">Cloudbeds' count of all the matching reservations.</param>
    /// <param name="Count">Reservations on the page as sent (before any without an id are dropped).</param>
    private sealed record ReservationPage(int Total, int Count, IReadOnlyList<CloudbedsReservation> Reservations);

    /// <summary>One page; null when there's nothing (not this property's guest, or an empty / unsuccessful page).</summary>
    private async Task<ReservationPage?> ReservationPageAsync(string propertyId, string apiKey, string filter, bool includeRooms, int page,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"getReservations?propertyID={Uri.EscapeDataString(propertyId)}&{filter}{(includeRooms ? "&includeAllRooms=true" : "")}&pageNumber={page}&pageSize={ReservationPageSize}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        using var response = await http.SendAsync(request, cancellationToken);
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
            return null; // not this property's guest
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<ReservationEnvelope>(cancellationToken);
        if (body is not { Success: true, Data: { Count: > 0 } data })
            return null;
        return new(body.Total, data.Count, [.. data.Where(r => !string.IsNullOrEmpty(r.ReservationId)).Select(r => new CloudbedsReservation(
            r.ReservationId!, r.Status, Date(r.StartDate), Date(r.EndDate), r.Balance ?? 0, r.SourceName,
            [.. (r.Rooms ?? []).Where(room => room.RoomStatus != "cancelled" && !string.IsNullOrWhiteSpace(room.RoomTypeName))
                .Select(room => new CloudbedsRoom(room.RoomTypeName!.Trim(), string.IsNullOrWhiteSpace(room.RoomName) ? null : room.RoomName.Trim()))],
            r.GuestId, r.GuestName))]);
    }

    public async Task<CloudbedsAvailability> ListAvailableRoomTypesAsync(string propertyId, string apiKey, DateOnly checkIn, DateOnly checkOut,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"getAvailableRoomTypes?propertyIDs={Uri.EscapeDataString(propertyId)}&startDate={checkIn:yyyy-MM-dd}&endDate={checkOut:yyyy-MM-dd}&rooms=1&adults=1&children=0");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<AvailabilityEnvelope>(cancellationToken);
        var property = body is { Success: true, Data: { } data }
            ? data.FirstOrDefault(d => d.PropertyId == propertyId) ?? data.FirstOrDefault()
            : null;
        if (property is null)
            return new(null, null, [], Answered: false); // replied without an answer (success false, no data): not "nothing free"
        return new(property.Currency?.Code, property.Currency?.Symbol,
            [.. (property.Rooms ?? []).Where(r => !string.IsNullOrWhiteSpace(r.Name) && r.Rate is > 0)
                .Select(r => new CloudbedsRoomType(r.Name!.Trim(),
                    // Not every account sends isPrivate: a dorm says so in its name ("6 Bed Mixed Dorm").
                    r.IsPrivate ?? !r.Name!.Contains("dorm", StringComparison.OrdinalIgnoreCase),
                    r.Rate!.Value, r.Available ?? 0, r.Id, r.RateId,
                    string.IsNullOrWhiteSpace(r.RateName) || r.RateName.Trim().Equals("default", StringComparison.OrdinalIgnoreCase) ? null : r.RateName.Trim(),
                    Math.Max(1, r.MaxGuests ?? 1)))]);
    }

    public async Task<IReadOnlyList<CloudbedsRoomTypeDetails>> ListRoomTypesAsync(string propertyId, string apiKey, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"getRoomTypes?propertyIDs={Uri.EscapeDataString(propertyId)}&pageSize=100");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<RoomTypesEnvelope>(cancellationToken);
        if (body is not { Success: true, Data: { } data })
            return [];
        return [.. data.Where(r => !string.IsNullOrWhiteSpace(r.Id) && !string.IsNullOrWhiteSpace(r.Name))
            .Select(r => new CloudbedsRoomTypeDetails(r.Id!, r.Name!.Trim(), string.IsNullOrWhiteSpace(r.ShortName) ? null : r.ShortName.Trim(),
                r.Description, r.IsPrivate ?? !r.Name!.Contains("dorm", StringComparison.OrdinalIgnoreCase), r.MaxGuests ?? 1, r.Units ?? 0,
                [.. (r.Photos ?? []).Where(u => !string.IsNullOrWhiteSpace(u)).Select(u => u!)],
                [.. (r.Features ?? []).Where(f => !string.IsNullOrWhiteSpace(f)).Select(f => f!.Trim())]))];
    }

    private sealed record RoomTypesEnvelope(
        [property: JsonPropertyName("success")] bool Success,
        [property: JsonPropertyName("data")] IReadOnlyList<RoomTypeData>? Data);

    private sealed record RoomTypeData
    {
        [JsonPropertyName("roomTypeID"), JsonConverter(typeof(LooseString))] public string? Id { get; init; }
        [JsonPropertyName("roomTypeName")] public string? Name { get; init; }
        [JsonPropertyName("roomTypeNameShort"), JsonConverter(typeof(LooseString))] public string? ShortName { get; init; }
        [JsonPropertyName("roomTypeDescription")] public string? Description { get; init; }
        [JsonPropertyName("isPrivate"), JsonConverter(typeof(LooseBool))] public bool? IsPrivate { get; init; }
        [JsonPropertyName("maxGuests"), JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public int? MaxGuests { get; init; }
        [JsonPropertyName("roomTypeUnits"), JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public int? Units { get; init; }
        [JsonPropertyName("roomTypePhotos")] public IReadOnlyList<string?>? Photos { get; init; }
        [JsonPropertyName("roomTypeFeatures")] public IReadOnlyList<string?>? Features { get; init; }
    }

    private sealed record AvailabilityEnvelope(
        [property: JsonPropertyName("success")] bool Success,
        [property: JsonPropertyName("data")] IReadOnlyList<AvailabilityProperty>? Data);

    private sealed record AvailabilityProperty
    {
        [JsonPropertyName("propertyID"), JsonConverter(typeof(LooseString))] public string? PropertyId { get; init; }
        [JsonPropertyName("propertyCurrency")] public AvailabilityCurrency? Currency { get; init; }
        [JsonPropertyName("propertyRooms")] public IReadOnlyList<AvailableRoom>? Rooms { get; init; }
    }

    private sealed record AvailabilityCurrency
    {
        [JsonPropertyName("currencyCode")] public string? Code { get; init; }
        [JsonPropertyName("currencySymbol")] public string? Symbol { get; init; }
    }

    private sealed record AvailableRoom
    {
        [JsonPropertyName("roomTypeID"), JsonConverter(typeof(LooseString))] public string? Id { get; init; }
        [JsonPropertyName("roomTypeName")] public string? Name { get; init; }
        [JsonPropertyName("isPrivate"), JsonConverter(typeof(LooseBool))] public bool? IsPrivate { get; init; }
        [JsonPropertyName("roomRate"), JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal? Rate { get; init; }
        [JsonPropertyName("roomsAvailable"), JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public int? Available { get; init; }
        [JsonPropertyName("roomRateID"), JsonConverter(typeof(LooseString))] public string? RateId { get; init; }
        [JsonPropertyName("ratePlanNamePublic")] public string? RateName { get; init; }
        [JsonPropertyName("maxGuests"), JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public int? MaxGuests { get; init; }
    }

    /// <summary>true / false, "1" / "0", 1 / 0, or anything else (null).</summary>
    private sealed class LooseBool : JsonConverter<bool?>
    {
        public override bool? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.True: return true;
                case JsonTokenType.False: return false;
                case JsonTokenType.Number: return reader.GetDecimal() != 0;
                case JsonTokenType.String:
                    var text = reader.GetString();
                    return text is "1" or "true" ? true : text is "0" or "false" ? false : null;
                default:
                    reader.Skip();
                    return null;
            }
        }

        public override void Write(Utf8JsonWriter writer, bool? value, JsonSerializerOptions options)
        {
            if (value is { } b) writer.WriteBooleanValue(b); else writer.WriteNullValue();
        }
    }

    private static DateOnly? Date(string? value) =>
        DateOnly.TryParse(value?.Length > 10 ? value[..10] : value, System.Globalization.CultureInfo.InvariantCulture, out var date) ? date : null;

    private sealed record ReservationEnvelope(
        [property: JsonPropertyName("success")] bool Success,
        [property: JsonPropertyName("total")] int Total,
        [property: JsonPropertyName("data")] IReadOnlyList<ReservationData>? Data);

    private sealed record ReservationData
    {
        [JsonPropertyName("reservationID"), JsonConverter(typeof(LooseString))] public string? ReservationId { get; init; }
        [JsonPropertyName("status")] public string? Status { get; init; }
        [JsonPropertyName("startDate"), JsonConverter(typeof(LooseString))] public string? StartDate { get; init; }
        [JsonPropertyName("endDate"), JsonConverter(typeof(LooseString))] public string? EndDate { get; init; }
        [JsonPropertyName("balance"), JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal? Balance { get; init; }
        [JsonPropertyName("sourceName")] public string? SourceName { get; init; }
        [JsonPropertyName("guestID"), JsonConverter(typeof(LooseString))] public string? GuestId { get; init; }
        [JsonPropertyName("guestName")] public string? GuestName { get; init; }
        [JsonPropertyName("rooms")] public IReadOnlyList<ReservationRoom>? Rooms { get; init; }
    }

    private sealed record ReservationRoom
    {
        [JsonPropertyName("roomTypeName")] public string? RoomTypeName { get; init; }
        [JsonPropertyName("roomName"), JsonConverter(typeof(LooseString))] public string? RoomName { get; init; }
        [JsonPropertyName("roomStatus")] public string? RoomStatus { get; init; }
    }

    private sealed record ListEnvelope(
        [property: JsonPropertyName("success")] bool Success,
        [property: JsonPropertyName("total")] int Total,
        [property: JsonPropertyName("data")] IReadOnlyList<ListedGuest>? Data);

    /// <summary>getGuestsByStatus names every field "guest…" (getGuest doesn't).</summary>
    private sealed record ListedGuest
    {
        [JsonPropertyName("guestID"), JsonConverter(typeof(LooseString))] public string? GuestId { get; init; }
        [JsonPropertyName("guestEmail")] public string? Email { get; init; }
        [JsonPropertyName("guestFirstName")] public string? FirstName { get; init; }
        [JsonPropertyName("guestLastName")] public string? LastName { get; init; }
        [JsonPropertyName("guestGender")] public string? Gender { get; init; }
        [JsonPropertyName("guestPhone"), JsonConverter(typeof(LooseString))] public string? Phone { get; init; }
        [JsonPropertyName("guestCountry")] public string? Country { get; init; }
        [JsonPropertyName("guestBirthDate"), JsonConverter(typeof(LooseString))] public string? BirthDate { get; init; }
        [JsonPropertyName("guestDocumentType")] public string? DocumentType { get; init; }
        [JsonPropertyName("guestDocumentNumber"), JsonConverter(typeof(LooseString))] public string? DocumentNumber { get; init; }
        [JsonPropertyName("guestDocumentIssueDate"), JsonConverter(typeof(LooseString))] public string? DocumentIssueDate { get; init; }
        [JsonPropertyName("guestDocumentIssuingCountry")] public string? DocumentIssuingCountry { get; init; }
        [JsonPropertyName("guestDocumentExpirationDate"), JsonConverter(typeof(LooseString))] public string? DocumentExpirationDate { get; init; }
        [JsonPropertyName("customFields")] public IReadOnlyList<CustomField>? CustomFields { get; init; }
    }

    private sealed record Envelope([property: JsonPropertyName("success")] bool Success, [property: JsonPropertyName("data")] GuestData? Data);

    private sealed record GuestData
    {
        [JsonPropertyName("firstName")] public string? FirstName { get; init; }
        [JsonPropertyName("lastName")] public string? LastName { get; init; }
        [JsonPropertyName("gender")] public string? Gender { get; init; }
        [JsonPropertyName("phone")] public string? Phone { get; init; }
        [JsonPropertyName("country")] public string? Country { get; init; }
        [JsonPropertyName("birthDate"), JsonConverter(typeof(LooseString))] public string? BirthDate { get; init; }
        [JsonPropertyName("documentType")] public string? DocumentType { get; init; }
        [JsonPropertyName("documentNumber")] public string? DocumentNumber { get; init; }
        [JsonPropertyName("documentIssueDate"), JsonConverter(typeof(LooseString))] public string? DocumentIssueDate { get; init; }
        [JsonPropertyName("documentIssuingCountry")] public string? DocumentIssuingCountry { get; init; }
        [JsonPropertyName("documentExpirationDate"), JsonConverter(typeof(LooseString))] public string? DocumentExpirationDate { get; init; }
        [JsonPropertyName("customFields")] public IReadOnlyList<CustomField>? CustomFields { get; init; }
    }

    private sealed record CustomField(
        [property: JsonPropertyName("customFieldName"), JsonConverter(typeof(LooseString))] string? CustomFieldName,
        [property: JsonPropertyName("customFieldValue"), JsonConverter(typeof(LooseString))] string? CustomFieldValue);

    /// <summary>Cloudbeds sometimes sends dates and custom values as numbers, false or null: read anything as text.</summary>
    private sealed class LooseString : JsonConverter<string?>
    {
        public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.TokenType switch
        {
            JsonTokenType.String => reader.GetString(),
            JsonTokenType.Number => reader.GetDecimal().ToString(System.Globalization.CultureInfo.InvariantCulture),
            _ => SkipAndNull(ref reader),
        };

        private static string? SkipAndNull(ref Utf8JsonReader reader)
        {
            reader.Skip();
            return null;
        }

        public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options) => writer.WriteStringValue(value);
    }
}
