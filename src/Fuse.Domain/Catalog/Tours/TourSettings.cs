namespace Fuse.Domain.Catalog.Tours;

/// <summary>Settings shared by every tour (one row): the standard cancellation policy, used by each tour without its own.</summary>
public class TourSettings : AuditableEntity, IAggregateRoot
{
    /// <summary>Rich text.</summary>
    public string? StandardCancellationPolicy { get; private set; }

    public void SetStandardCancellationPolicy(string? html) => StandardCancellationPolicy = html.NormalizeRichText();
}
