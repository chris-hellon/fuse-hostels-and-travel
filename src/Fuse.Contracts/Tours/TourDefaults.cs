namespace Fuse.Contracts.Tours;

/// <summary>
/// What a tour uses for a field it leaves empty: the standard cancellation policy, and each pick up hostel's address
/// (its meeting point).
/// </summary>
public sealed record TourDefaults(string? StandardCancellationPolicy, IReadOnlyList<PickupAddress> Pickups);

/// <summary>A hostel guests are picked up from, and its address ("126 Nguyễn Trường Tộ, Hội An, Đà Nẵng").</summary>
public sealed record PickupAddress(DefaultIdType PropertyId, string Name, string? Address)
{
    /// <summary>"Hoi An Old Town, 126 Nguyễn Trường Tộ, Hội An, Đà Nẵng": the meeting point of a tour without its own.</summary>
    public string MeetingPoint => string.IsNullOrWhiteSpace(Address) ? Name : $"{Name}, {Address}";

    public static string? Join(params string?[] lines) =>
        lines.Where(l => !string.IsNullOrWhiteSpace(l)).Select(l => l!.Trim()).ToList() is { Count: > 0 } parts ? string.Join(", ", parts) : null;
}

[Get("tours/defaults"), Permission(FuseAction.View, FuseResource.Tours)]
public sealed record GetTourDefaults : IQuery<TourDefaults>;

/// <summary>
/// The policy of every tour without its own (rich text; empty clears it). Tours with their own keep it, except those in
/// <paramref name="UseStandardFor"/>, whose own policy is removed so they use this one.
/// </summary>
[Put("tours/standard-cancellation-policy"), Permission(FuseAction.Update, FuseResource.Tours)]
public sealed record SaveStandardCancellationPolicy(string? Policy, IReadOnlyList<DefaultIdType>? UseStandardFor = null) : ICommand;

/// <summary>A tour with a cancellation policy of its own (rich text), for the standard policy's list.</summary>
public sealed record TourOwnPolicy(DefaultIdType TourId, string Name, bool Published, string Policy);

/// <summary>Every tour with its own cancellation policy, by name.</summary>
[Get("tours/own-cancellation-policies"), Permission(FuseAction.View, FuseResource.Tours)]
public sealed record ListOwnCancellationPolicies : IQuery<IReadOnlyList<TourOwnPolicy>>;
