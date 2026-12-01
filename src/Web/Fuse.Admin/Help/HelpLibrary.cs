using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using MudBlazor;
using Fuse.Shared.Authorization;

namespace Fuse.Admin.Help;

/// <summary>An admin area in Help: a card on the home page and the guides in it (Help/{language}/{Key}/*.md).</summary>
/// <param name="Resources">Who sees it: anyone who can view one of these (none: everyone signed in).</param>
/// <param name="Routes">The admin pages it covers, for the ? button (the longest match wins).</param>
public sealed record HelpArea(string Key, string Title, string Group, string Icon, string Summary, string[] Resources, string[] Routes);

/// <summary>
/// A guide: its front matter and its body, already turned into HTML. <see cref="Permission"/> ("Delete TourBookings") is
/// what it takes to do what it describes: the guide is shown only to those who have it.
/// </summary>
public sealed record HelpGuide(string Area, string Slug, string Title, string Summary, int Order, (string Action, string Resource)? Permission,
    int? Minutes, string? Release, string[] Routes, string Html, string Text)
{
    public string Url => $"/admin/help/{Area}/{Slug}";
}

/// <summary>A What's New entry: NEW, IMPROVED or FIXED, linking to its guide ("area/slug").</summary>
public sealed record HelpChange(string Kind, string Title, string? Guide, string Text);

/// <summary>A release in What's New: "2026-12", "December 2026", "The new Fuse · release 1".</summary>
public sealed record HelpRelease(string Id, string Title, string? Subtitle, IReadOnlyList<HelpChange> Changes);

/// <summary>
/// The admin's Help: guides written as Markdown files in Help/en (built into this assembly), shown to each person for the
/// areas their role can open. The Markdown is a small, fixed subset (see <see cref="Render"/>). Help/vi holds the same
/// guides in Vietnamese (title, summary and text only: order, permission, routes and release always come from the English);
/// a guide not translated yet shows in English.
/// </summary>
public static partial class HelpLibrary
{
    public const string English = "en";
    public static readonly string[] Languages = [English, "vi"];
    /// <summary>Where the guides' screenshots are served from (Fuse.Admin's wwwroot/help).</summary>
    public const string ScreenshotPath = "/_content/Fuse.Admin/help/";

    public static readonly IReadOnlyList<HelpArea> Areas =
    [
        new("account", "Signing in & your account", "Getting started", Icons.Material.Filled.ManageAccounts,
            "Sign in, reset your password, verify your email and manage your account.", [], ["/admin/account"]),
        new("dashboard", "The dashboard", "Getting started", Icons.Material.Filled.Dashboard,
            "Today at a glance: the stats, today's departures and selling a tour.", [FuseResource.Dashboard], ["/admin"]),

        new("tour-bookings", "Tour bookings", "Bookings", Icons.Material.Outlined.ConfirmationNumber,
            "Make, find, change, pay, cancel and un-cancel tour bookings.", [FuseResource.TourBookings], ["/admin/bookings/tour-bookings"]),
        new("hostel-bookings", "Hostel bookings", "Bookings", Icons.Material.Filled.Hotel,
            "Cloudbeds reservations and the tours each guest has booked.", [FuseResource.TourBookings], ["/admin/bookings/hostel-bookings"]),
        new("calendar", "Calendar", "Bookings", Icons.Material.Outlined.CalendarMonth,
            "Departures by day, week and month, and what's booked on each.", [FuseResource.Calendar], ["/admin/calendar"]),
        new("manifest", "Manifest", "Bookings", Icons.Material.Filled.Checklist,
            "Each departure's guest list, checking guests in, and the manifest emails.", [FuseResource.TourBookings], ["/admin/manifest"]),

        new("enquiries", "General & tour enquiries", "Enquiries", Icons.Material.Outlined.Forum,
            "Reply from the admin, follow the conversation and set its status.", [FuseResource.Enquiries],
            ["/admin/enquiries/general-enquiries", "/admin/enquiries/tours-enquiries"]),
        new("job-applications", "Jobs & applications", "Enquiries", Icons.Material.Filled.PostAdd,
            "Job vacancies on the site, and the applications they bring in.", [FuseResource.JobVacancies, FuseResource.Enquiries],
            ["/admin/enquiries/job-vacancies", "/admin/management/job-vacancies"]),

        new("tours", "Tours & locations", "Management", Icons.Material.Filled.Route,
            "Tours, their prices and dates, tour categories and locations.", [FuseResource.Tours, FuseResource.Locations],
            ["/admin/management/tours", "/admin/management/locations"]),
        new("packages", "Packages & pack incentives", "Management", Icons.Material.Filled.Inventory2,
            "Tours sold together, and the incentives for selling them.", [FuseResource.Packages, FuseResource.PackIncentives],
            ["/admin/management/tours/packages", "/admin/management/tours/pack-incentives"]),
        new("suppliers", "Suppliers", "Management", Icons.Material.Filled.Handshake,
            "The companies who run tours, their sign-ins and the emails they get.", [FuseResource.Suppliers],
            ["/admin/management/tours/suppliers"]),
        new("hostels", "Hostels", "Management", Icons.Material.Filled.LocationCity,
            "Each hostel's page, rooms, photos and Cloudbeds details.", [FuseResource.Properties], ["/admin/management/properties"]),
        new("events", "Events", "Management", Icons.Material.Filled.Event,
            "Events and their categories, and how they show on the site.", [FuseResource.Events],
            ["/admin/management/events", "/admin/management/event-categories"]),
        new("site-content", "Travel guides & galleries", "Management", Icons.Material.Filled.NoteAdd,
            "The site's travel guides (blogs & tips) and photo galleries.", [FuseResource.TravelGuides, FuseResource.Gallery],
            ["/admin/management/travel-guides", "/admin/management/galleries"]),
        new("pages-seo", "Pages & SEO", "Management", Icons.Material.Filled.Pageview,
            "The site's pages, pop-ups, redirects and search engine settings.", [FuseResource.Pages, FuseResource.Seo],
            ["/admin/management/page-management"]),

        new("guests", "Guests", "People & reports", Icons.Material.Filled.Groups,
            "Guest profiles, their bookings and their Cloudbeds stays.", [FuseResource.Guests], ["/admin/guests"]),
        new("staff", "Staff & permissions", "People & reports", Icons.Material.Filled.PeopleAlt,
            "Staff accounts, their roles, and what each role can do.", [FuseResource.Users, FuseResource.Roles],
            ["/admin/staff", "/admin/permissions"]),
        new("reports", "Reports", "People & reports", Icons.Material.Filled.Analytics,
            "Payments, staff bookings and in-house guests with no tours.", [FuseResource.Reports], ["/admin/reports"]),
    ];

    private static readonly Lazy<Dictionary<string, IReadOnlyList<HelpGuide>>> AllGuides = new(LoadAllGuides);
    private static readonly Lazy<Dictionary<string, IReadOnlyList<HelpRelease>>> AllReleases = new(() =>
        Languages.ToDictionary(l => l, l => LoadReleases(l) is { Count: > 0 } releases ? releases : LoadReleases(English)));

    /// <summary>The English guides.</summary>
    public static IReadOnlyList<HelpGuide> Guides => AllGuides.Value[English];
    public static IReadOnlyList<HelpRelease> Releases => AllReleases.Value[English];

    /// <summary>The guides in <paramref name="language"/> (each falling back to English until it's translated).</summary>
    public static IReadOnlyList<HelpGuide> GuidesIn(string? language) => AllGuides.Value.GetValueOrDefault(language ?? English) ?? Guides;

    /// <summary>What's New in <paramref name="language"/> (English until it's translated).</summary>
    public static IReadOnlyList<HelpRelease> ReleasesIn(string? language) => AllReleases.Value.GetValueOrDefault(language ?? English) ?? Releases;

    /// <summary>The guides translated into <paramref name="language"/> ("area/slug"), for the tests.</summary>
    public static IReadOnlySet<string> Translated(string language) =>
        LoadGuides(language).Select(g => $"{g.Area}/{g.Slug}").ToHashSet();

    /// <summary>The newest release (What's New's badge counts its changes).</summary>
    public static string? CurrentRelease => Releases.FirstOrDefault()?.Id;

    public static bool CanSee(ClaimsPrincipal user, HelpArea area) =>
        area.Resources.Length == 0 || area.Resources.Any(r => user.HasPermission(FuseAction.View, r));

    public static bool CanSee(ClaimsPrincipal user, HelpGuide guide) =>
        Area(guide.Area) is { } area && CanSee(user, area)
        && (guide.Permission is not { } needed || user.HasPermission(needed.Action, needed.Resource));

    public static HelpArea? Area(string key) => Areas.FirstOrDefault(a => a.Key.Equals(key, StringComparison.OrdinalIgnoreCase));

    public static IReadOnlyList<HelpGuide> InArea(ClaimsPrincipal user, string area, string? language = null) =>
        [.. GuidesIn(language).Where(g => g.Area.Equals(area, StringComparison.OrdinalIgnoreCase) && CanSee(user, g)).OrderBy(g => g.Order).ThenBy(g => g.Title)];

    public static HelpGuide? Guide(string area, string slug, string? language = null) =>
        GuidesIn(language).FirstOrDefault(g => g.Area.Equals(area, StringComparison.OrdinalIgnoreCase) && g.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase));

    /// <summary>A change is shown when its guide is one the person can see (or it has none).</summary>
    public static bool CanSee(ClaimsPrincipal user, HelpChange change) =>
        change.Guide is not { } link || (Split(link) is var (area, slug) && Guide(area, slug) is { } guide && CanSee(user, guide));

    /// <summary>
    /// For the ? button: the guide for the page (a guide's own route, longest first), else the page's area's first guide,
    /// else Help's home.
    /// </summary>
    public static string For(ClaimsPrincipal user, string path)
    {
        path = "/" + path.Split('?', '#')[0].Trim('/');
        static bool Covers(string route, string path) =>
            route == "/admin" ? path == "/admin" : path.Equals(route, StringComparison.OrdinalIgnoreCase) || path.StartsWith(route + "/", StringComparison.OrdinalIgnoreCase);
        var guide = Guides.Where(g => CanSee(user, g)).SelectMany(g => g.Routes.Where(r => Covers(r, path)).Select(r => (g, r.Length)))
            .OrderByDescending(m => m.Length).ThenBy(m => m.g.Order).Select(m => m.g).FirstOrDefault();
        if (guide is not null)
            return guide.Url;
        var area = Areas.Where(a => CanSee(user, a)).SelectMany(a => a.Routes.Where(r => Covers(r, path)).Select(r => (a, r.Length)))
            .OrderByDescending(m => m.Length).Select(m => m.a).FirstOrDefault();
        return area is not null && InArea(user, area.Key).FirstOrDefault() is { } first ? first.Url : "/admin/help";
    }

    /// <summary>Guides with every word searched for (in the title, summary or text), titles first.</summary>
    public static IReadOnlyList<HelpGuide> Search(ClaimsPrincipal user, string query, string? language = null)
    {
        var words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length == 0)
            return [];
        return [.. GuidesIn(language).Where(g => CanSee(user, g))
            .Where(g => words.All(w => $"{g.Title} {g.Summary} {g.Text}".Contains(w, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(g => words.Count(w => g.Title.Contains(w, StringComparison.OrdinalIgnoreCase)))
            .ThenBy(g => g.Title)];
    }

    private static (string Area, string Slug)? Split(string link) =>
        link.Split('/', 2) is [var area, var slug] ? (area, slug) : null;

    // ---- Loading

    private static IEnumerable<(string Name, string Text)> Resources(string prefix)
    {
        var assembly = typeof(HelpLibrary).Assembly;
        foreach (var name in assembly.GetManifestResourceNames())
        {
            var path = name.Replace('\\', '/');
            if (!path.StartsWith(prefix, StringComparison.Ordinal))
                continue;
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var reader = new StreamReader(stream);
            yield return (path, reader.ReadToEnd());
        }
    }

    // Embedded under their own paths (Fuse.Admin.csproj): help/{language}/{area}/{order}-{slug}.md, help/{language}/whats-new.md.
    private static string Prefix(string language) => $"help/{language}/";

    /// <summary>
    /// English as written; other languages take each English guide's metadata with the translated title, summary and
    /// text when there is a translation (same area and file name), else the English guide.
    /// </summary>
    private static Dictionary<string, IReadOnlyList<HelpGuide>> LoadAllGuides()
    {
        var english = LoadGuides(English);
        var all = new Dictionary<string, IReadOnlyList<HelpGuide>> { [English] = english };
        foreach (var language in Languages.Where(l => l != English))
        {
            var translated = LoadGuides(language).ToDictionary(g => (g.Area, g.Slug));
            all[language] = [.. english.Select(g => translated.TryGetValue((g.Area, g.Slug), out var t)
                ? g with { Title = t.Title, Summary = t.Summary, Html = t.Html, Text = t.Text }
                : g)];
        }
        return all;
    }

    private static IReadOnlyList<HelpGuide> LoadGuides(string language)
    {
        var guides = new List<HelpGuide>();
        var prefix = Prefix(language);
        foreach (var (name, text) in Resources(prefix))
        {
            var parts = name[prefix.Length..].Split('/');
            if (parts is not [var area, var file] || !file.EndsWith(".md", StringComparison.Ordinal) || file.StartsWith('_') || Area(area) is null)
                continue; // whats-new.md, notes
            var slug = file[..^3];
            var (meta, body) = FrontMatter(text);
            var order = int.TryParse(meta.GetValueOrDefault("order"), out var o) ? o : 100;
            var permission = meta.GetValueOrDefault("permission")?.Split(' ', StringSplitOptions.RemoveEmptyEntries) is [var action, var resource]
                ? (action, resource) : ((string, string)?)null;
            guides.Add(new HelpGuide(area, Slugged(slug), meta.GetValueOrDefault("title") ?? slug, meta.GetValueOrDefault("summary") ?? "", order, permission,
                int.TryParse(meta.GetValueOrDefault("minutes"), out var m) ? m : null, meta.GetValueOrDefault("release"),
                [.. (meta.GetValueOrDefault("routes") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)],
                Render(body), PlainText(body)));
        }
        return guides;
    }

    /// <summary>"60-uncancel-a-booking" → "uncancel-a-booking": the number only orders the files.</summary>
    private static string Slugged(string file) => LeadingNumber().Replace(file, "");

    private static IReadOnlyList<HelpRelease> LoadReleases(string language)
    {
        var text = Resources(Prefix(language)).FirstOrDefault(r => r.Name == Prefix(language) + "whats-new.md").Text ?? "";
        var releases = new List<HelpRelease>();
        string? id = null, title = null, subtitle = null;
        var changes = new List<HelpChange>();
        void Flush()
        {
            if (id is not null)
                releases.Add(new HelpRelease(id, title ?? id, subtitle, [.. changes]));
            changes.Clear();
        }
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith("## "))
            {
                Flush();
                var head = line[3..].Split('|', StringSplitOptions.TrimEntries);
                (id, title, subtitle) = (head[0], head.ElementAtOrDefault(1), head.ElementAtOrDefault(2));
            }
            else if (line.StartsWith("- ") && line[2..].Split('|', StringSplitOptions.TrimEntries) is [var kind, var name, var guide, var what])
                changes.Add(new HelpChange(kind.ToUpperInvariant(), name, guide.Length == 0 ? null : guide, what));
        }
        Flush();
        return releases;
    }

    private static (Dictionary<string, string> Meta, string Body) FrontMatter(string text)
    {
        var meta = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        text = text.Replace("\r\n", "\n");
        if (!text.StartsWith("---\n"))
            return (meta, text);
        var end = text.IndexOf("\n---", 4, StringComparison.Ordinal);
        if (end < 0)
            return (meta, text);
        foreach (var line in text[4..end].Split('\n'))
            if (line.IndexOf(':') is > 0 and var colon)
                meta[line[..colon].Trim()] = line[(colon + 1)..].Trim();
        return (meta, text[(end + 4)..].TrimStart('\n'));
    }

    // ---- Rendering: the Markdown the guides use, and nothing else

    /// <summary>
    /// Turns a guide's Markdown into HTML: "## Heading"; paragraphs; "- " lists; "1. " numbered steps (a line indented under a
    /// step belongs to it); "![Caption](file.png)" screenshots; "&gt; **Tip:** …" and "&gt; **Warning:** …" boxes;
    /// **bold**, `keys` and [links](area/slug). Everything else is plain text, HTML-encoded.
    /// </summary>
    public static string Render(string markdown)
    {
        var html = new StringBuilder();
        var lines = markdown.Replace("\r\n", "\n").Split('\n');
        var paragraph = new List<string>();
        string? list = null; // "ul" or "ol"
        var stepOpen = false;

        void EndParagraph()
        {
            if (paragraph.Count > 0)
                html.Append("<p>").Append(Inline(string.Join(' ', paragraph))).Append("</p>");
            paragraph.Clear();
        }
        void EndList()
        {
            if (stepOpen)
                html.Append("</li>");
            if (list is not null)
                html.Append(list == "ol" ? "</ol>" : "</ul>");
            (list, stepOpen) = (null, false);
        }

        foreach (var raw in lines)
        {
            var indented = raw.StartsWith("  ") || raw.StartsWith('\t');
            var line = raw.Trim();
            if (line.Length == 0)
            {
                EndParagraph();
                continue;
            }
            if (indented && list is not null && stepOpen)
            {
                html.Append(Image(line) ?? $"<p>{Inline(line)}</p>");
                continue;
            }
            if (line.StartsWith("## ") || line.StartsWith("### "))
            {
                EndParagraph();
                EndList();
                html.Append("<h4>").Append(Inline(line.TrimStart('#').Trim())).Append("</h4>");
            }
            else if (NumberedItem().Match(line) is { Success: true } step)
            {
                EndParagraph();
                if (list != "ol")
                {
                    EndList();
                    html.Append("<ol class=\"help-steps\">");
                    list = "ol";
                }
                else if (stepOpen)
                    html.Append("</li>");
                html.Append("<li>").Append(Inline(step.Groups[1].Value));
                stepOpen = true;
            }
            else if (line.StartsWith("- "))
            {
                EndParagraph();
                if (list != "ul")
                {
                    EndList();
                    html.Append("<ul>");
                    list = "ul";
                }
                html.Append("<li>").Append(Inline(line[2..])).Append("</li>");
            }
            else if (line.StartsWith("> "))
            {
                EndParagraph();
                EndList();
                var box = line[2..].Trim();
                var warning = box.StartsWith("**Warning", StringComparison.OrdinalIgnoreCase) || box.StartsWith("**Cảnh báo", StringComparison.OrdinalIgnoreCase);
                html.Append($"<div class=\"help-box{(warning ? " help-box--warning" : "")}\">").Append(Inline(box)).Append("</div>");
            }
            else if (Image(line) is { } image)
            {
                EndParagraph();
                EndList();
                html.Append(image);
            }
            else
            {
                if (list is not null)
                    EndList();
                paragraph.Add(line);
            }
        }
        EndParagraph();
        EndList();
        return html.ToString();
    }

    private static string? Image(string line) =>
        ImageLine().Match(line) is { Success: true } m
            ? $"<figure class=\"help-shot\"><img src=\"{ScreenshotPath}{WebUtility.HtmlEncode(m.Groups[2].Value)}\" alt=\"{WebUtility.HtmlEncode(m.Groups[1].Value)}\" loading=\"lazy\" /><figcaption>{Inline(m.Groups[1].Value)}</figcaption></figure>"
            : null;

    private static string Inline(string text)
    {
        var html = WebUtility.HtmlEncode(text);
        html = Bold().Replace(html, "<b>$1</b>");
        html = Code().Replace(html, "<kbd>$1</kbd>");
        html = Link().Replace(html, m =>
        {
            var target = WebUtility.HtmlDecode(m.Groups[2].Value);
            // A guide ("area/slug"), else an admin page ("/admin/…"); nothing else is linked.
            var href = target.StartsWith("/admin", StringComparison.Ordinal) ? target
                : Split(target) is var (area, slug) && Area(area) is not null ? $"/admin/help/{area}/{slug}" : null;
            return href is null ? m.Groups[1].Value : $"<a href=\"{WebUtility.HtmlEncode(href)}\">{m.Groups[1].Value}</a>";
        });
        return html;
    }

    private static string PlainText(string markdown) =>
        WhiteSpace().Replace(Symbols().Replace(ImageLine().Replace(markdown, "$1"), " "), " ").Trim();

    [GeneratedRegex(@"^\d+\.\s+(.*)$")]
    private static partial Regex NumberedItem();

    [GeneratedRegex(@"^!\[([^\]]*)\]\(([A-Za-z0-9_\-]+\.(?:png|jpg|webp))\)$")]
    private static partial Regex ImageLine();

    [GeneratedRegex(@"\*\*(.+?)\*\*")]
    private static partial Regex Bold();

    [GeneratedRegex(@"`([^`]+)`")]
    private static partial Regex Code();

    [GeneratedRegex(@"\[([^\]]+)\]\(([^)\s]+)\)")]
    private static partial Regex Link();

    [GeneratedRegex(@"^\d+-")]
    private static partial Regex LeadingNumber();

    [GeneratedRegex(@"[#*`>\[\]()!_|-]+")]
    private static partial Regex Symbols();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpace();
}
