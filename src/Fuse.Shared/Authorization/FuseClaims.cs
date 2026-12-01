namespace Fuse.Shared.Authorization;

public static class FuseClaims
{
    public const string Tenant = "tenant";
    public const string Fullname = "fullName";
    public const string Permission = "permission";
    public const string ImageUrl = "image_url";
    public const string IpAddress = "ipAddress";
    /// <summary>The admin language the person chose ("vi"); none is English. Kept as a user claim, so it follows them.</summary>
    public const string Language = "language";
    /// <summary>The What's New release the person has read ("2026-12"): the welcome page shows until they have read the newest.</summary>
    public const string WhatsNewSeen = "whats_new_seen";
    /// <summary>When they read it (UTC, ISO 8601), for the Staff list's "Read What's New" column.</summary>
    public const string WhatsNewSeenOn = "whats_new_seen_on";
    /// <summary>How often they've put the newest release off: "{release}:{count}" (Remind me later works three times).</summary>
    public const string WhatsNewLater = "whats_new_later";

    /// <summary>How often <paramref name="release"/> has been put off, from a <see cref="WhatsNewLater"/> claim (another release: none).</summary>
    public static int WhatsNewLaterCount(string? claim, string release) =>
        claim?.Split(':') is [var r, var n] && r == release && int.TryParse(n, out var count) ? count : 0;
}
