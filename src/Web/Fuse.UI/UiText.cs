using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using MudBlazor;

namespace Fuse.UI;

/// <summary>
/// The admin's static text in the signed-in person's language: <c>@L["Save tour"]</c>, keyed by the English. Anything
/// with no translation shows in English. Only the words change: dates, times and money keep their usual format.
/// The admin's layout picks the language (the person's account setting) and the phrases (Fuse.Admin's Text/vi.json);
/// it lives here, not in Fuse.Admin, because the admin is downloaded only when someone opens it and these services
/// must be registered when the app starts.
/// </summary>
public sealed partial class UiText
{
    public const string English = "en";
    public const string Vietnamese = "vi";

    private IReadOnlyDictionary<string, string> _phrases = Empty;
    private IReadOnlyDictionary<string, string> _mud = Empty;
    private IReadOnlyDictionary<string, string> _messages = Empty;
    private IReadOnlyList<(Regex Pattern, string Translation)> _templates = [];
    private static readonly IReadOnlyDictionary<string, string> Empty = new Dictionary<string, string>();

    public string Language { get; private set; } = English;

    public bool IsVietnamese => Language == Vietnamese;

    /// <summary>
    /// Switches to <paramref name="language"/> with its phrases (English → translation), MudBlazor's own, and the
    /// server's messages (see <see cref="Message"/>).
    /// </summary>
    public void Use(string? language, IReadOnlyDictionary<string, string> phrases, IReadOnlyDictionary<string, string> mud,
        IReadOnlyDictionary<string, string>? messages = null)
    {
        Language = Normalize(language);
        (_phrases, _mud, _messages) = Language == English ? (Empty, Empty, Empty) : (phrases, mud, messages ?? Empty);
        _templates = [.. _messages.Where(m => m.Key.Contains('{')).Select(m => (Template(m.Key), m.Value))];
    }

    /// <summary>
    /// A message from the server or a validator ("This tour is cancelled.", "The refund can't be more than the tour's
    /// $20.00."): its translation, with its values put back where the translation has them; as it is when there's none.
    /// </summary>
    public string Message(string? english)
    {
        if (string.IsNullOrEmpty(english) || Language == English)
            return english ?? "";
        if (_messages.TryGetValue(english, out var exact) || _phrases.TryGetValue(english, out exact))
            return exact;
        foreach (var (pattern, translation) in _templates)
            if (pattern.Match(english) is { Success: true } m)
                return Placeholder().Replace(translation, p => m.Groups["v" + p.Value[1..^1]].Value);
        return english;
    }

    /// <summary>"The refund can't be more than the tour's {0}." → a pattern that captures {0}.</summary>
    private static Regex Template(string english)
    {
        var seen = new HashSet<string>();
        var pattern = string.Concat(Placeholder().Split(english).Select(part =>
            Value().Match(part) is { Success: true } v
                ? seen.Add(v.Groups[1].Value) ? $"(?<v{v.Groups[1].Value}>.+?)" : $"\\k<v{v.Groups[1].Value}>"
                : Regex.Escape(part)));
        return new Regex($"^{pattern}$", RegexOptions.Singleline);
    }

    public static string Normalize(string? language) => language == Vietnamese ? Vietnamese : English;

    public string this[string english] => _phrases.TryGetValue(english, out var text) ? text : english;

    /// <summary>A phrase with values in it: <c>L.Format("{0} guests", count)</c>.</summary>
    public string Format(string english, params object?[] values) => string.Format(this[english], values);

    /// <summary>
    /// A sentence with markup around some of its values, kept whole so it translates as one:
    /// <c>@L.Rich("{0} leaves {1}", UiText.Bold(name), tour)</c>. Text values are encoded as usual; a
    /// <see cref="RenderFragment"/> value (e.g. <see cref="Bold"/>) is rendered as it is.
    /// </summary>
    public RenderFragment Rich(string english, params object?[] values) => builder =>
    {
        var sequence = 0;
        foreach (var part in Placeholder().Split(this[english]))
        {
            if (Value().Match(part) is { Success: true } m && int.Parse(m.Groups[1].Value) is var i && i < values.Length)
            {
                if (values[i] is RenderFragment fragment)
                    builder.AddContent(sequence++, fragment);
                else
                    builder.AddContent(sequence++, values[i]?.ToString());
            }
            else if (part.Length > 0)
                builder.AddContent(sequence++, part);
        }
    };

    /// <summary>A value in bold, for <see cref="Rich"/>.</summary>
    public static RenderFragment Bold(object? value) => Tag("b", value);

    /// <summary>A value in an element of its own (strong, b, kbd…), for <see cref="Rich"/>.</summary>
    public static RenderFragment Tag(string element, object? value) => builder =>
    {
        builder.OpenElement(0, element);
        builder.AddContent(1, value?.ToString());
        builder.CloseElement();
    };

    internal string? Mud(string key) => _mud.TryGetValue(key, out var text) ? text : null;

    [GeneratedRegex(@"(\{\d+\})")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"^\{(\d+)\}$")]
    private static partial Regex Value();
}

/// <summary>MudBlazor's own words (Rows per page, Today, Close…) from <see cref="UiText"/>, English when none.</summary>
public sealed class UiMudLocalizer(UiText text) : MudLocalizer
{
    public override LocalizedString this[string key] =>
        text.Mud(key) is { } value ? new LocalizedString(key, value) : new LocalizedString(key, key, resourceNotFound: true);
}
