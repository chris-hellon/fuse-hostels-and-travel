using System.Text.Json;
using Fuse.UI;

namespace Fuse.Admin.Text;

/// <summary>
/// The admin's translations: Text/{language}.json (built into this assembly), each { "text": { English: translation },
/// "mud": { MudBlazor key: translation }, "messages": { server message: translation } }. Text is keyed by its English wording, so a phrase with no translation yet
/// simply shows in English.
/// </summary>
public static class AdminPhrases
{
    /// <param name="Messages">The server's and validators' messages (English, {0} for a value → translation).</param>
    public sealed record Catalog(IReadOnlyDictionary<string, string> Text, IReadOnlyDictionary<string, string> Mud,
        IReadOnlyDictionary<string, string> Messages);

    private static readonly Lazy<Catalog> VietnameseCatalog = new(() => Load(UiText.Vietnamese));

    public static Catalog Vietnamese => VietnameseCatalog.Value;

    /// <summary>Points <paramref name="text"/> at the person's language (their account's language claim).</summary>
    public static void Use(UiText text, string? language)
    {
        var catalog = UiText.Normalize(language) == UiText.Vietnamese ? Vietnamese : null;
        text.Use(language, catalog?.Text ?? Empty, catalog?.Mud ?? Empty, catalog?.Messages);
    }

    private static readonly IReadOnlyDictionary<string, string> Empty = new Dictionary<string, string>();

    private static Catalog Load(string language)
    {
        using var stream = typeof(AdminPhrases).Assembly.GetManifestResourceStream($"text/{language}.json")
            ?? throw new InvalidOperationException($"Text/{language}.json isn't built into Fuse.Admin.");
        var file = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(stream) ?? [];
        return new Catalog(file.GetValueOrDefault("text") ?? [], file.GetValueOrDefault("mud") ?? [], file.GetValueOrDefault("messages") ?? []);
    }
}
