using Shouldly;
using Fuse.Admin.Pages.Tours;

namespace Fuse.Web.Tests;

/// <summary>The standard policy dialog's View: a tour's own policy as plain text, with the words that differ from the
/// standard one marked.</summary>
public sealed class PolicyDiffTests
{
    [Fact]
    public void Words_not_in_the_standard_are_marked_and_the_rest_kept_as_text()
    {
        var html = PolicyDiff.Highlight(
            "<ul><li>From 7 days to 2 days before departure: 75% refund</li></ul>",
            "<ul><li>From 7 days to 3 days before departure: 75% refund</li></ul>");

        html.ShouldBe("• From 7 days to <mark>3</mark> days before departure: 75% refund");
    }

    [Fact]
    public void Lines_stay_apart_and_text_is_escaped()
    {
        var html = PolicyDiff.Highlight("<p>A</p>", "<p>A</p><p>B &lt;b&gt;</p>");

        html.ShouldBe("A<br><mark>B</mark> <mark>&lt;b&gt;</mark>");
    }

    [Fact]
    public void The_same_policy_has_nothing_marked()
    {
        PolicyDiff.Highlight("<p>Full refund</p>", "<p>Full   refund</p>").ShouldBe("Full refund");
    }
}
