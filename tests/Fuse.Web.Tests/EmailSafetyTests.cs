using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shouldly;
using Fuse.Application.Common.Mail;
using Fuse.Infrastructure.Mail;

namespace Fuse.Web.Tests;

/// <summary>What the email sender lets out outside production.</summary>
public sealed class EmailSafetyTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("travaloud-mail-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    /// <summary>SMTP on, in development, with the recipient allowed: as far as settings can go towards sending.</summary>
    private EmailSender Sender(string environment) => Sender(environment,
        new MailOptions { Mode = "Smtp", Host = "smtp.invalid", Port = 465, PickupDirectory = "mail", AllowedRecipients = ["hostel@tests.invalid"] });

    private EmailSender Sender(string environment, MailOptions settings)
    {
        var options = Options.Create(settings);
        return new(options, new GmailAccessTokens(options), new Environment(environment, _root), NullLogger<EmailSender>.Instance);
    }

    [Fact]
    public async Task With_gmail_oauth_emails_are_from_its_mailbox_and_marked_automatic()
    {
        var settings = new MailOptions
        {
            PickupDirectory = "mail", From = "admin@travaloud.com", DisplayName = "Travaloud",
            GmailOAuth = new() { ClientId = "id", ClientSecret = "secret", RefreshToken = "token", AccountEmail = "contact@tests.invalid", FromName = "Fuse Hostels & Travel" },
        };
        await Sender("Development", settings).SendAsync(new EmailMessage(["sam@tests.invalid"], "Hello", "<p>Hi</p>"), TestContext.Current.CancellationToken);

        var email = await MimeKit.MimeMessage.LoadAsync(Directory.GetFiles(Path.Combine(_root, "mail"), "*.eml").Single(), TestContext.Current.CancellationToken);
        email.From.Mailboxes.Single().ToString().ShouldBe("\"Fuse Hostels & Travel\" <contact@tests.invalid>");
        email.Headers["Auto-Submitted"].ShouldBe("auto-generated");
    }

    [Fact]
    public async Task A_reply_a_person_wrote_is_not_marked_automatic()
    {
        var settings = new MailOptions { PickupDirectory = "mail", From = "admin@travaloud.com", DisplayName = "Travaloud" };
        await Sender("Development", settings).SendAsync(new EmailMessage(["sam@tests.invalid"], "Re: Your enquiry", "<p>Yes!</p>") { WrittenByStaff = true },
            TestContext.Current.CancellationToken);

        var email = await MimeKit.MimeMessage.LoadAsync(Directory.GetFiles(Path.Combine(_root, "mail"), "*.eml").Single(), TestContext.Current.CancellationToken);
        email.Headers.Contains("Auto-Submitted").ShouldBeFalse();
    }

    private static EmailMessage Manifest() => new(["hostel@tests.invalid"], "Today's Tour Manifests for Bar Hop - 18:00", "<p>Manifest</p>") { Automated = true };

    [Fact]
    public async Task Automated_emails_are_never_sent_outside_production_even_with_smtp_on()
    {
        await Sender("Development").SendAsync(Manifest(), TestContext.Current.CancellationToken);

        // Written locally instead (an SMTP attempt would have failed on smtp.invalid).
        Directory.GetFiles(Path.Combine(_root, "mail"), "*.eml").ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Emails_someone_triggers_still_go_by_smtp_to_allowed_recipients()
    {
        var reminder = new EmailMessage(["hostel@tests.invalid"], "Payment reminder for booking 1", "<p>Pay</p>");

        // It tries the SMTP server (which doesn't exist here), rather than keeping it back; a copy is saved first.
        await Should.ThrowAsync<Exception>(() => Sender("Development").SendAsync(reminder, TestContext.Current.CancellationToken));
        Directory.GetFiles(Path.Combine(_root, "mail"), "*.eml").ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Outside_production_an_email_for_anyone_else_is_saved_with_its_real_recipients_not_sent()
    {
        var notice = new EmailMessage(["supplier@tests.invalid"], "Booking Updated - 1", "<p>Changed</p>");

        // No SMTP attempt (that would throw on smtp.invalid): the supplier isn't allowed here.
        (await Sender("Development").SendAsync(notice, TestContext.Current.CancellationToken)).ShouldBeTrue();

        var saved = await MimeKit.MimeMessage.LoadAsync(Directory.GetFiles(Path.Combine(_root, "mail"), "*.eml").Single(), TestContext.Current.CancellationToken);
        saved.To.Mailboxes.Single().Address.ShouldBe("supplier@tests.invalid");
        saved.Subject.ShouldBe("Booking Updated - 1");
    }

    [Fact]
    public async Task In_production_nothing_is_saved()
    {
        var notice = new EmailMessage(["supplier@tests.invalid"], "Booking Updated - 1", "<p>Changed</p>");

        await Should.ThrowAsync<Exception>(() => Sender("Production").SendAsync(notice, TestContext.Current.CancellationToken));
        Directory.Exists(Path.Combine(_root, "mail")).ShouldBeFalse();
    }

    private sealed class Environment(string name, string root) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Fuse.Web";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
