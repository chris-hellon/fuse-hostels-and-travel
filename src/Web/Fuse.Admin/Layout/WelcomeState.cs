namespace Fuse.Admin.Layout;

/// <summary>
/// Whether the What's New welcome page is showing (the layout shows it in place of the page; the language switch is
/// highlighted meanwhile). Cascaded by the layout: the admin is downloaded lazily, so it can't add services of its own.
/// </summary>
public sealed class WelcomeState
{
    public bool Showing { get; private set; }

    public event Action? Changed;

    public void Set(bool showing)
    {
        if (Showing == showing)
            return;
        Showing = showing;
        Changed?.Invoke();
    }
}
