using Fuse.Contracts.Auth;

namespace Fuse.UI.Auth;

/// <summary>
/// Sign-in, registration and sign-out for components. Runs only in the browser (it must receive
/// the auth cookie on a real HTTP response); on success the app's authentication state updates
/// in place, with no page reload.
/// </summary>
public interface IAuthClient
{
    Task SignInAsync(SignInRequest request, CancellationToken cancellationToken = default);

    Task RegisterAsync(RegisterGuestRequest request, CancellationToken cancellationToken = default);

    Task SignOutAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves the admin language on the person's account (it follows them to other devices).</summary>
    Task SetLanguageAsync(string language, CancellationToken cancellationToken = default);

    /// <summary>Saves on the person's account that they've read this What's New release.</summary>
    Task SetWhatsNewSeenAsync(string release, CancellationToken cancellationToken = default);

    /// <summary>Counts a "Remind me later" on this What's New release on the person's account (it works three times).</summary>
    Task PutOffWhatsNewAsync(string release, CancellationToken cancellationToken = default);
}
