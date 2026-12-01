using System.Reflection;
using System.Security.Claims;
using Shouldly;
using Fuse.Admin.Help;
using Fuse.Shared.Authorization;

namespace Fuse.Web.Tests;

/// <summary>The admin's Help: every guide reads, links and points at real screenshots, permissions and pages.</summary>
public sealed class HelpGuideTests
{
    private static readonly string[] Resources =
        [.. typeof(FuseResource).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()!)];

    private static readonly string[] Actions =
        [.. typeof(FuseAction).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()!)];

    private static string AdminRoot([System.Runtime.CompilerServices.CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "Web", "Fuse.Admin"));

    /// <summary>Someone who may do anything (Help shows them every guide).</summary>
    private static ClaimsPrincipal Everyone() =>
        new(new ClaimsIdentity([.. Resources.SelectMany(r => Actions.Select(a => new Claim(FuseClaims.Permission, FusePermission.NameFor(a, r))))], "test"));

    [Fact]
    public void Every_area_has_guides_and_every_guide_reads()
    {
        HelpLibrary.Guides.Count.ShouldBeGreaterThan(40);
        foreach (var area in HelpLibrary.Areas)
            HelpLibrary.Guides.Count(g => g.Area == area.Key).ShouldBeGreaterThan(0, $"no guides in {area.Key}");
        foreach (var guide in HelpLibrary.Guides)
        {
            guide.Title.ShouldNotBeNullOrWhiteSpace(guide.Url);
            guide.Summary.ShouldNotBeNullOrWhiteSpace(guide.Url);
            guide.Html.ShouldNotBeNullOrWhiteSpace(guide.Url);
        }
        HelpLibrary.Guides.GroupBy(g => g.Url).Where(g => g.Count() > 1).Select(g => g.Key).ShouldBeEmpty();
    }

    [Fact]
    public void Permissions_are_real_actions_on_real_resources()
    {
        foreach (var guide in HelpLibrary.Guides.Where(g => g.Permission is not null))
        {
            Actions.ShouldContain(guide.Permission!.Value.Action, guide.Url);
            Resources.ShouldContain(guide.Permission!.Value.Resource, guide.Url);
        }
        foreach (var area in HelpLibrary.Areas)
            foreach (var resource in area.Resources)
                Resources.ShouldContain(resource, area.Key);
    }

    [Fact]
    public void Links_go_to_guides_that_exist_and_screenshots_are_there()
    {
        var shots = Path.Combine(AdminRoot(), "wwwroot", "help");
        foreach (var guide in HelpLibrary.Guides)
        {
            foreach (System.Text.RegularExpressions.Match link in System.Text.RegularExpressions.Regex.Matches(guide.Html, "href=\"/admin/help/([^/\"]+)/([^\"]+)\""))
                HelpLibrary.Guide(link.Groups[1].Value, link.Groups[2].Value).ShouldNotBeNull($"{guide.Url} links to a missing guide {link.Value}");
            foreach (System.Text.RegularExpressions.Match image in System.Text.RegularExpressions.Regex.Matches(guide.Html, $"src=\"{HelpLibrary.ScreenshotPath}([^\"]+)\""))
                File.Exists(Path.Combine(shots, image.Groups[1].Value)).ShouldBeTrue($"{guide.Url} shows a missing screenshot {image.Groups[1].Value}");
        }
    }

    [Fact]
    public void Whats_new_lists_this_release_and_links_to_real_guides()
    {
        HelpLibrary.Releases.ShouldNotBeEmpty();
        HelpLibrary.Releases[0].Changes.ShouldNotBeEmpty();
        foreach (var change in HelpLibrary.Releases.SelectMany(r => r.Changes))
        {
            new[] { "NEW", "IMPROVED", "FIXED" }.ShouldContain(change.Kind, change.Title);
            if (change.Guide is { } link)
                (link.Split('/') is [var area, var slug] ? HelpLibrary.Guide(area, slug) : null).ShouldNotBeNull($"What's new: {change.Title} → {link}");
        }
    }

    [Fact]
    public void Each_page_opens_one_guide_from_the_help_button()
    {
        HelpLibrary.Guides.SelectMany(g => g.Routes.Select(r => (r, g.Url))).GroupBy(x => x.r)
            .Where(g => g.Count() > 1).Select(g => $"{g.Key}: {string.Join(", ", g.Select(x => x.Url))}").ShouldBeEmpty();
        var user = Everyone();
        HelpLibrary.For(user, "/admin/bookings/tour-bookings").ShouldStartWith("/admin/help/tour-bookings/");
        HelpLibrary.For(user, "/admin/management/tours/packages").ShouldStartWith("/admin/help/packages/");
        HelpLibrary.For(user, "/admin/somewhere-unknown").ShouldBe("/admin/help");
    }

    [Fact]
    public void A_role_sees_only_the_areas_it_can_open()
    {
        var tourSeller = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(FuseClaims.Permission, FusePermission.NameFor(FuseAction.View, FuseResource.TourBookings))], "test"));
        HelpLibrary.Areas.Where(a => HelpLibrary.CanSee(tourSeller, a)).Select(a => a.Key)
            .ShouldBe(["account", "tour-bookings", "hostel-bookings", "manifest"], ignoreOrder: true);
        // A guide needing more than viewing is hidden from them.
        HelpLibrary.InArea(tourSeller, "tour-bookings").ShouldNotContain(g => g.Slug == "uncancel-a-booking");
        HelpLibrary.Search(tourSeller, "supplier").ShouldNotContain(g => g.Area == "suppliers");
    }

    [Fact]
    public void The_markdown_turns_into_the_guide_layout()
    {
        var html = HelpLibrary.Render("""
            Intro with **bold** and `⋮`.

            ## Steps
            1. First step.
              ![A caption](a-shot.png)
            2. Second, see [Cancel](tour-bookings/cancel-a-booking).

            > **Tip:** a tip.
            > **Warning:** careful <b>now</b>.
            - one
            - two
            """);
        html.ShouldContain("<p>Intro with <b>bold</b> and <kbd>⋮</kbd>.</p>");
        html.ShouldContain("<h4>Steps</h4><ol class=\"help-steps\"><li>First step.<figure class=\"help-shot\"><img src=\"/_content/Fuse.Admin/help/a-shot.png\"");
        html.ShouldContain("</figure></li><li>Second, see <a href=\"/admin/help/tour-bookings/cancel-a-booking\">Cancel</a>.</li></ol>");
        html.ShouldContain("<div class=\"help-box\"><b>Tip:</b> a tip.</div>");
        html.ShouldContain("<div class=\"help-box help-box--warning\"><b>Warning:</b> careful &lt;b&gt;now&lt;/b&gt;.</div>");
        html.ShouldContain("<ul><li>one</li><li>two</li></ul>");
    }

    [Fact]
    public void Every_dialog_and_wizard_help_button_opens_a_guide_that_exists()
    {
        var named = Directory.EnumerateFiles(AdminRoot(), "*.razor", SearchOption.AllDirectories)
            .SelectMany(file => System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(file), @"\b(?:Help|Guide)=""([a-z-]+/[a-z0-9-]+)""")
                .Select(m => (File: Path.GetFileName(file), Guide: m.Groups[1].Value)))
            .ToList();

        named.Count.ShouldBeGreaterThan(30);
        named.Where(n => n.Guide.Split('/') is not [var area, var slug] || HelpLibrary.Guide(area, slug) is null)
            .Select(n => $"{n.File}: {n.Guide}").ShouldBeEmpty();
    }

    /// <summary>The links and screenshots in a guide's HTML (what must match between languages).</summary>
    private static string[] Targets(string html) =>
        [.. System.Text.RegularExpressions.Regex.Matches(html, "(?:href|src)=\"([^\"]+)\"").Select(m => m.Groups[1].Value).Order()];

    [Fact]
    public void Every_guide_is_in_vietnamese_with_the_same_links_and_screenshots()
    {
        HelpLibrary.Translated("vi").Order().ShouldBe(HelpLibrary.Guides.Select(g => $"{g.Area}/{g.Slug}").Order(), "guides with no Vietnamese, or Vietnamese with no English guide");
        foreach (var english in HelpLibrary.Guides)
        {
            var vietnamese = HelpLibrary.Guide(english.Area, english.Slug, "vi")!;
            vietnamese.Title.ShouldNotBe(english.Title, english.Url);
            vietnamese.Html.ShouldNotBe(english.Html, english.Url);
            Targets(vietnamese.Html).ShouldBe(Targets(english.Html), $"{english.Url}: links or screenshots differ");
            (vietnamese.Order, vietnamese.Permission, vietnamese.Release).ShouldBe((english.Order, english.Permission, english.Release));
            System.Text.RegularExpressions.Regex.Count(vietnamese.Html, "help-box--warning").ShouldBe(
                System.Text.RegularExpressions.Regex.Count(english.Html, "help-box--warning"), $"{english.Url}: warning boxes differ");
        }
    }

    [Fact]
    public void Whats_new_in_vietnamese_has_the_same_releases_and_changes()
    {
        var english = HelpLibrary.ReleasesIn("en");
        var vietnamese = HelpLibrary.ReleasesIn("vi");
        vietnamese.Select(r => r.Id).ShouldBe(english.Select(r => r.Id));
        foreach (var (en, vi) in english.Zip(vietnamese))
        {
            vi.Changes.Select(c => (c.Kind, c.Guide)).ShouldBe(en.Changes.Select(c => (c.Kind, c.Guide)), en.Id);
            vi.Changes.Zip(en.Changes).Where(p => p.First.Title == p.Second.Title).Select(p => p.First.Title).ShouldBeEmpty(en.Id);
        }
    }
}
