namespace Fuse.UI;

/// <summary>
/// Opens the admin's help panel from anywhere, e.g. the ? on an edit dialog (dialogs are drawn outside the layout, so
/// they can't reach its help button directly). The layout's help button listens and shows the guide asked for.
/// </summary>
public sealed class HelpRequests
{
    /// <summary>Raised with the guide ("tours/tour-dates"), or null for the current page's guide.</summary>
    public event Action<string?>? Opened;

    public void Open(string? guide = null) => Opened?.Invoke(guide);
}
