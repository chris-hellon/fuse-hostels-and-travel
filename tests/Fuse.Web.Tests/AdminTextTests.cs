using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Fuse.Admin.Text;
using Fuse.Contracts.Api;
using Fuse.Contracts.Auth;
using Fuse.Contracts.Identity;
using Fuse.Shared.Authorization;
using Fuse.Shared.Globalization;
using Fuse.UI;

namespace Fuse.Web.Tests;

/// <summary>
/// The admin in Vietnamese: every phrase the admin wraps in L[...] has a translation in Text/vi.json, with the same
/// values in it; the language is saved on the person's account; and anything untranslated shows in English.
/// </summary>
public sealed partial class AdminTextTests(TestApp app)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string AdminRoot([System.Runtime.CompilerServices.CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "Web", "Fuse.Admin"));

    /// <summary>Every phrase the admin's code asks for: L["…"], L.Format("…", …) and L.Rich("…", …).</summary>
    private static Dictionary<string, string> UsedPhrases()
    {
        var used = new Dictionary<string, string>();
        foreach (var file in Directory.EnumerateFiles(AdminRoot(), "*.*", SearchOption.AllDirectories)
                     .Where(f => (f.EndsWith(".razor") || f.EndsWith(".cs")) && !f.Contains("/obj/") && !f.Contains("/bin/")))
        {
            var text = File.ReadAllText(file);
            foreach (Match m in Phrase().Matches(text))
                used.TryAdd(Regex.Unescape(m.Groups[1].Value), $"{Path.GetRelativePath(AdminRoot(), file)}:{text[..m.Index].Count(c => c == '\n') + 1}");
        }
        // Looked up by value (@L[BookingStates.Label(state)], @L[gender], @L[area.Title]...), so not written out in the admin's code.
        foreach (var state in Enum.GetValues<Fuse.Contracts.Dashboard.BookingState>())
            used.TryAdd(Fuse.Contracts.Dashboard.BookingStates.Label(state), "BookingStates.Label");
        foreach (var gender in Genders.Options)
            used.TryAdd(gender, "Genders.Options");
        foreach (var area in Fuse.Admin.Help.HelpLibrary.Areas)
            foreach (var phrase in new[] { area.Title, area.Summary, area.Group })
                used.TryAdd(phrase, "HelpLibrary.Areas");
        foreach (var kind in new[] { "NEW", "IMPROVED", "FIXED" })
            used.TryAdd(kind, "What's New kinds");
        foreach (var status in Enum.GetValues<Fuse.Contracts.Enquiries.EnquiryStatus>())
            used.TryAdd(Fuse.Contracts.Enquiries.EnquiryStatuses.Label(status), "EnquiryStatuses.Label");
        foreach (var day in Enum.GetValues<DayOfWeek>())
            used.TryAdd(day.ToString()[..3], "Weekday chips");
        foreach (var month in System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat.MonthNames.Where(m => m.Length > 0))
            used.TryAdd(month, "FuseCalendar month names");
        return used;
    }

    [Fact]
    public void Every_phrase_the_admin_uses_has_a_vietnamese_translation_with_the_same_values()
    {
        var vietnamese = AdminPhrases.Vietnamese.Text;
        var used = UsedPhrases();
        used.Count.ShouldBeGreaterThan(100);

        used.Where(u => !vietnamese.ContainsKey(u.Key)).Select(u => $"{u.Value}: {u.Key}").ShouldBeEmpty("no Vietnamese for these");
        foreach (var (english, translation) in vietnamese)
        {
            translation.ShouldNotBeNullOrWhiteSpace(english);
            Values(translation).ShouldBe(Values(english), $"\"{english}\" → \"{translation}\" has different values");
        }
    }

    [Fact]
    public void The_translations_hold_nothing_the_admin_no_longer_uses()
    {
        var used = UsedPhrases();
        AdminPhrases.Vietnamese.Text.Keys.Where(k => !used.ContainsKey(k)).ShouldBeEmpty();
    }

    [Fact]
    public void Anything_untranslated_shows_in_english_and_english_shows_as_written()
    {
        var text = new UiText();
        AdminPhrases.Use(text, "vi");
        text.IsVietnamese.ShouldBeTrue();
        text["Not a phrase anyone translated"].ShouldBe("Not a phrase anyone translated");
        text["Cancel"].ShouldBe(AdminPhrases.Vietnamese.Text["Cancel"]);

        AdminPhrases.Use(text, null);
        text.IsVietnamese.ShouldBeFalse();
        text["Cancel"].ShouldBe("Cancel");
        AdminPhrases.Use(text, "fr");
        text.Language.ShouldBe(UiText.English);
    }

    [Fact]
    public async Task A_rich_sentence_keeps_its_values_and_markup_and_encodes_text()
    {
        var text = new UiText();
        var html = await RenderAsync(text.Rich("{0} moves to {1}", UiText.Bold("Ann"), "<script>"));
        html.ShouldBe("<b>Ann</b> moves to &lt;script&gt;");
    }

    [Fact]
    public async Task The_language_is_saved_on_the_account_and_back_to_english_removes_it()
    {
        var admin = await app.SignedInAsync(TestApp.AdminEmail, staffOnly: true);
        try
        {
            (await admin.PostAsJsonAsync(AuthRoutes.Language, new SetLanguageRequest("vi"), Ct)).EnsureSuccessStatusCode();
            var me = await admin.GetFromJsonAsync<CurrentUserInfo>(AuthRoutes.Me, ApiJson.Options, Ct);
            me!.Claims.ShouldContain(c => c.Type == FuseClaims.Language && c.Value == "vi");
            me.Claims.ShouldContain(c => c.Type == FuseClaims.Tenant); // still signed in to the same tenant

            // Another device: signing in again brings it back.
            var elsewhere = await app.SignedInAsync(TestApp.AdminEmail, staffOnly: true);
            (await elsewhere.GetFromJsonAsync<CurrentUserInfo>(AuthRoutes.Me, ApiJson.Options, Ct))!
                .Claims.ShouldContain(c => c.Type == FuseClaims.Language && c.Value == "vi");
        }
        finally
        {
            (await admin.PostAsJsonAsync(AuthRoutes.Language, new SetLanguageRequest("en"), Ct)).EnsureSuccessStatusCode();
        }
        (await admin.GetFromJsonAsync<CurrentUserInfo>(AuthRoutes.Me, ApiJson.Options, Ct))!
            .Claims.ShouldNotContain(c => c.Type == FuseClaims.Language);
    }

    [Fact]
    public void Messages_translate_with_their_values_put_back_and_keep_their_placeholders()
    {
        var text = new UiText();
        AdminPhrases.Use(text, "vi");
        text.Message("The refund can't be more than the tour's $20.00.").ShouldBe("Số tiền hoàn không được lớn hơn $20.00 của tour.");
        text.Message("This tour is cancelled.").ShouldBe("Tour này đã bị hủy.");
        text.Message("A message nobody translated.").ShouldBe("A message nobody translated.");
        foreach (var (english, translation) in AdminPhrases.Vietnamese.Messages)
            Values(translation).ShouldBe(Values(english), $"\"{english}\" → \"{translation}\" has different values");

        AdminPhrases.Use(text, "en");
        text.Message("This tour is cancelled.").ShouldBe("This tour is cancelled.");
    }

    [Fact]
    public async Task The_servers_messages_come_back_in_the_persons_language()
    {
        var admin = await app.SignedInAsync(TestApp.AdminEmail, staffOnly: true);
        var api = new Fuse.Web.Client.Api.HttpApi(admin);
        try
        {
            (await admin.PostAsJsonAsync(AuthRoutes.Language, new SetLanguageRequest("vi"), Ct)).EnsureSuccessStatusCode();
            var vietnamese = await Should.ThrowAsync<Fuse.Contracts.Common.NotFoundException>(
                () => api.Send(new Fuse.Contracts.Bookings.GetBookingEditor(DefaultIdType.NewGuid()), Ct).AsTask());
            vietnamese.Message.ShouldBe("Không tìm thấy đặt chỗ.");
        }
        finally
        {
            (await admin.PostAsJsonAsync(AuthRoutes.Language, new SetLanguageRequest("en"), Ct)).EnsureSuccessStatusCode();
        }
        var english = await Should.ThrowAsync<Fuse.Contracts.Common.NotFoundException>(
            () => api.Send(new Fuse.Contracts.Bookings.GetBookingEditor(DefaultIdType.NewGuid()), Ct).AsTask());
        english.Message.ShouldBe("Booking not found.");
    }

    [Fact]
    public async Task Got_it_on_the_welcome_page_is_saved_on_the_account_and_stops_it_showing()
    {
        var release = Fuse.Admin.Help.HelpLibrary.CurrentRelease!;
        var admin = await app.SignedInAsync(TestApp.AdminEmail, staffOnly: true);
        try
        {
            Fuse.Admin.Layout.WhatsNewWelcome.ShouldShow(await PrincipalAsync(admin)).ShouldBeTrue("an admin who hasn't read it");

            (await admin.PostAsJsonAsync(AuthRoutes.WhatsNewSeen, new SetWhatsNewSeenRequest(release), Ct)).EnsureSuccessStatusCode();
            Fuse.Admin.Layout.WhatsNewWelcome.ShouldShow(await PrincipalAsync(admin)).ShouldBeFalse("read");

            // Another device: signing in again keeps it read.
            var elsewhere = await app.SignedInAsync(TestApp.AdminEmail, staffOnly: true);
            Fuse.Admin.Layout.WhatsNewWelcome.ShouldShow(await PrincipalAsync(elsewhere)).ShouldBeFalse("read on another device");
        }
        finally
        {
            (await admin.PostAsJsonAsync(AuthRoutes.WhatsNewSeen, new SetWhatsNewSeenRequest("never"), Ct)).EnsureSuccessStatusCode();
        }
        // An older release read: the newest shows again.
        Fuse.Admin.Layout.WhatsNewWelcome.ShouldShow(await PrincipalAsync(admin)).ShouldBeTrue("an older release read");
        (await admin.PostAsJsonAsync(AuthRoutes.WhatsNewSeen, new SetWhatsNewSeenRequest(""), Ct)).StatusCode.ShouldBe(System.Net.HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Remind_me_later_is_counted_per_release_and_who_has_read_it_shows_in_the_staff_list()
    {
        var release = Fuse.Admin.Help.HelpLibrary.CurrentRelease!;
        var admin = await app.SignedInAsync(TestApp.AdminEmail, staffOnly: true);
        int Later(System.Security.Claims.ClaimsPrincipal p) => FuseClaims.WhatsNewLaterCount(p.FindFirst(FuseClaims.WhatsNewLater)?.Value, release);

        (await admin.PostAsJsonAsync(AuthRoutes.WhatsNewLater, new SetWhatsNewSeenRequest("older"), Ct)).EnsureSuccessStatusCode();
        var before = Later(await PrincipalAsync(admin)); // another release's count doesn't carry over
        before.ShouldBe(0);
        (await admin.PostAsJsonAsync(AuthRoutes.WhatsNewLater, new SetWhatsNewSeenRequest(release), Ct)).EnsureSuccessStatusCode();
        (await admin.PostAsJsonAsync(AuthRoutes.WhatsNewLater, new SetWhatsNewSeenRequest(release), Ct)).EnsureSuccessStatusCode();
        Later(await PrincipalAsync(admin)).ShouldBe(2);
        Fuse.Admin.Layout.WhatsNewWelcome.ShouldShow(await PrincipalAsync(admin)).ShouldBeTrue("put off is not read");

        var api = new Fuse.Web.Client.Api.HttpApi(admin);
        async Task<UserSummary> Me() => (await api.Send(new SearchStaff { Keyword = TestApp.AdminEmail, PageSize = 5 }, Ct)).Items.Single(u => u.Email == TestApp.AdminEmail);
        try
        {
            (await admin.PostAsJsonAsync(AuthRoutes.WhatsNewSeen, new SetWhatsNewSeenRequest(release), Ct)).EnsureSuccessStatusCode();
            var read = await Me();
            read.WhatsNewRead.ShouldBe(release);
            read.WhatsNewReadOn!.Value.ShouldBe(DateTime.UtcNow, TimeSpan.FromMinutes(5));
        }
        finally
        {
            (await admin.PostAsJsonAsync(AuthRoutes.WhatsNewSeen, new SetWhatsNewSeenRequest("never"), Ct)).EnsureSuccessStatusCode();
            (await admin.PostAsJsonAsync(AuthRoutes.WhatsNewLater, new SetWhatsNewSeenRequest("older"), Ct)).EnsureSuccessStatusCode();
        }
        (await Me()).WhatsNewRead.ShouldBe("never");
    }

    [Fact]
    public async Task Guests_never_get_the_welcome_page()
    {
        var guest = await app.SignedInAsync(TestApp.GuestEmail);
        Fuse.Admin.Layout.WhatsNewWelcome.ShouldShow(await PrincipalAsync(guest)).ShouldBeFalse();
        Fuse.Admin.Layout.WhatsNewWelcome.ShouldShow(new System.Security.Claims.ClaimsPrincipal()).ShouldBeFalse();
    }

    /// <summary>The person as the admin sees them (the claims /me gives the browser).</summary>
    private async Task<System.Security.Claims.ClaimsPrincipal> PrincipalAsync(HttpClient client)
    {
        var me = (await client.GetFromJsonAsync<CurrentUserInfo>(AuthRoutes.Me, ApiJson.Options, Ct))!;
        return new(new System.Security.Claims.ClaimsIdentity(me.Claims.Select(c => new System.Security.Claims.Claim(c.Type, c.Value)), "Cookie",
            System.Security.Claims.ClaimTypes.Name, System.Security.Claims.ClaimTypes.Role));
    }

    [Fact]
    public async Task Signed_out_people_cannot_set_a_language()
    {
        var response = await app.Anonymous().PostAsJsonAsync(AuthRoutes.Language, new SetLanguageRequest("vi"), Ct);
        ((int)response.StatusCode).ShouldBeOneOf(401, 302, 403);
    }

    private static string[] Values(string text) => [.. Placeholder().Matches(text).Select(m => m.Value).Distinct().Order()];

    private static async Task<string> RenderAsync(RenderFragment fragment)
    {
        await using var renderer = new Microsoft.AspNetCore.Components.Web.HtmlRenderer(
            new ServiceCollection().BuildServiceProvider(),
            Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance);
        return await renderer.Dispatcher.InvokeAsync(async () =>
            (await renderer.RenderComponentAsync<Host>(ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(Host.ChildContent)] = fragment })))
            .ToHtmlString());
    }

    private sealed class Host : ComponentBase
    {
        [Parameter] public RenderFragment? ChildContent { get; set; }
        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, ChildContent);
    }

    [GeneratedRegex(@"\bL(?:\[|\.Format\(|\.Rich\()\s*""((?:[^""\\]|\\.)*)""")]
    private static partial Regex Phrase();

    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex Placeholder();

}
