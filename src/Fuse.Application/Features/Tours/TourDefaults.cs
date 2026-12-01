using Fuse.Contracts.Tours;
using Fuse.Domain.Catalog.Tours;

namespace Fuse.Application.Features.Tours;

/// <summary>
/// What a tour falls back on: the standard cancellation policy (one <see cref="TourSettings"/> row) for a tour without its
/// own, and its pick up hostel's address for a tour without its own meeting point.
/// </summary>
internal static class TourFallbacks
{
    public static async Task<string?> StandardCancellationPolicyAsync(IAppDbContext db, CancellationToken cancellationToken) =>
        await db.TourSettings.AsNoTracking().OrderBy(s => s.CreatedOn).Select(s => s.StandardCancellationPolicy).FirstOrDefaultAsync(cancellationToken);

    public static async Task<IReadOnlyList<PickupAddress>> PickupsAsync(IAppDbContext db, CancellationToken cancellationToken) =>
        [
            .. (await db.Properties.AsNoTracking().OrderBy(p => p.Name)
                .Select(p => new { p.Id, p.Name, p.AddressLine1, p.AddressLine2 })
                .ToListAsync(cancellationToken))
            .Select(p => new PickupAddress(p.Id, p.Name, PickupAddress.Join(p.AddressLine1, p.AddressLine2))),
        ];

    /// <summary>Rich text with something in it (editors leave "&lt;p&gt;&lt;br&gt;&lt;/p&gt;" behind).</summary>
    public static bool HasText(string? html) =>
        !string.IsNullOrWhiteSpace(System.Text.RegularExpressions.Regex.Replace(html ?? "", "<[^>]*>|&nbsp;", ""));
}

internal sealed class GetTourDefaultsHandler(IAppDbContext db) : IQueryHandler<GetTourDefaults, TourDefaults>
{
    public async ValueTask<TourDefaults> Handle(GetTourDefaults query, CancellationToken cancellationToken) =>
        new(await TourFallbacks.StandardCancellationPolicyAsync(db, cancellationToken), await TourFallbacks.PickupsAsync(db, cancellationToken));
}

internal sealed class SaveStandardCancellationPolicyHandler(IAppDbContext db) : ICommandHandler<SaveStandardCancellationPolicy>
{
    public async ValueTask<Unit> Handle(SaveStandardCancellationPolicy command, CancellationToken cancellationToken)
    {
        var settings = await db.TourSettings.OrderBy(s => s.CreatedOn).FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
            db.TourSettings.Add(settings = new TourSettings());
        settings.SetStandardCancellationPolicy(TourFallbacks.HasText(command.Policy) ? command.Policy : null);
        if (command.UseStandardFor is { Count: > 0 } ids)
            foreach (var tour in await db.Tours.Where(t => ids.Contains(t.Id)).ToListAsync(cancellationToken))
                tour.UseStandardCancellationPolicy();
        await db.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}

internal sealed class ListOwnCancellationPoliciesHandler(IAppDbContext db) : IQueryHandler<ListOwnCancellationPolicies, IReadOnlyList<TourOwnPolicy>>
{
    public async ValueTask<IReadOnlyList<TourOwnPolicy>> Handle(ListOwnCancellationPolicies query, CancellationToken cancellationToken)
    {
        var tours = await db.Tours.AsNoTracking().Where(t => t.CancellationPolicy != null && t.CancellationPolicy != "")
            .OrderBy(t => t.Name)
            .Select(t => new { t.Id, t.Name, t.PublishToSite, t.CancellationPolicy })
            .ToListAsync(cancellationToken);
        return [.. tours.Where(t => TourFallbacks.HasText(t.CancellationPolicy)).Select(t => new TourOwnPolicy(t.Id, t.Name.Trim(), t.PublishToSite == true, t.CancellationPolicy!))];
    }
}
