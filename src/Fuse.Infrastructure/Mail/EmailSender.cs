using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using Fuse.Application.Common.Mail;

namespace Fuse.Infrastructure.Mail;

/// <summary>
/// Sends through SMTP (MailKit), or writes .eml files locally. Outside production every email is also saved as an .eml file
/// in <see cref="MailOptions.PickupDirectory"/> (with its real recipients, so developers can read what would have gone),
/// SMTP only reaches <see cref="MailOptions.AllowedRecipients"/>, and automated emails (<see cref="EmailMessage.Automated"/>,
/// e.g. the tour manifests) are never sent at all: only emails someone triggers. As legacy, never emails booking.com relays.
/// With Mail:GmailOAuth configured it signs in with a Gmail access token and sends as that mailbox (legacy's new provider),
/// falling back to the user name and password if that sign-in fails. Should both fail, the job fails and Hangfire retries it.
/// </summary>
internal sealed class EmailSender(IOptions<MailOptions> options, GmailAccessTokens tokens, IHostEnvironment environment, ILogger<EmailSender> logger)
    : IEmailSender
{
    public async Task<bool> SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var production = environment.IsProduction();
        // Everyone it's for (the saved copy shows them all); outside production SMTP reaches only the allowed ones.
        var to = Addresses(message.To);
        var bcc = Addresses(message.Bcc.Concat(settings.Bcc));
        if (to.Count == 0)
        {
            logger.LogWarning("Email \"{Subject}\" not sent: it has no recipients", message.Subject);
            return false;
        }

        // Gmail OAuth sends only as its own mailbox (or a verified alias), as legacy.
        var oauth = settings.GmailOAuth;
        var from = oauth.IsConfigured
            ? new MailboxAddress(oauth.FromName ?? settings.DisplayName, oauth.FromAddress ?? oauth.AccountEmail)
            : new MailboxAddress(settings.DisplayName, settings.From);
        var email = new MimeMessage { Subject = message.Subject };
        email.From.Add(from);
        email.Sender = from;
        // As legacy: machine-generated, so recipients' auto-replies and out-of-office responders stay quiet. Not on a reply
        // a person wrote: that isn't automatic, and mail apps may hide or not answer an "auto-generated" email.
        if (!message.WrittenByStaff)
            email.Headers.Add("Auto-Submitted", "auto-generated");
        // An enquiry's emails: found again in the inbox by their Message-ID, and threaded under the conversation.
        if (!string.IsNullOrWhiteSpace(message.MessageId))
            email.MessageId = message.MessageId;
        if (!string.IsNullOrWhiteSpace(message.InReplyTo))
            email.InReplyTo = message.InReplyTo;
        foreach (var reference in message.References.Where(r => !string.IsNullOrWhiteSpace(r)))
            email.References.Add(reference);
        foreach (var address in to)
            email.To.Add(MailboxAddress.Parse(address));
        foreach (var address in bcc)
            email.Bcc.Add(MailboxAddress.Parse(address));
        if (message.ReplyTo is { } replyTo && MailboxAddress.TryParse(replyTo, out var replyAddress))
            email.ReplyTo.Add(replyAddress);
        var body = new BodyBuilder { HtmlBody = message.HtmlBody };
        foreach (var file in message.Attachments)
            body.Attachments.Add(file.FileName, file.Content, ContentType.Parse(file.ContentType));
        email.Body = body.ToMessageBody();

        var automatedOutsideProduction = message.Automated && !production;
        if (!settings.UsesSmtp || !production)
        {
            var path = await SaveAsync(email, message.Subject, settings, cancellationToken);
            logger.LogInformation("Email \"{Subject}\" to {To} written to {Path}", message.Subject, string.Join(", ", to), path);
        }
        if (!settings.UsesSmtp)
            return true;
        if (automatedOutsideProduction)
        {
            logger.LogInformation("Email \"{Subject}\" not sent: automated emails are only sent in production", message.Subject);
            return true;
        }
        if (!production)
        {
            // Outside production: only to the allowed addresses (the copy above has everyone).
            var allowed = settings.AllowedRecipients.ToHashSet(StringComparer.OrdinalIgnoreCase);
            to = [.. to.Where(allowed.Contains)];
            bcc = [.. bcc.Where(allowed.Contains)];
            if (to.Count == 0)
            {
                logger.LogWarning("Email \"{Subject}\" not sent: none of its recipients may receive email here ({Recipients}); saved instead",
                    message.Subject, string.Join(", ", message.To));
                return true;
            }
            email.To.Clear();
            email.Bcc.Clear();
            foreach (var address in to)
                email.To.Add(MailboxAddress.Parse(address));
            foreach (var address in bcc)
                email.Bcc.Add(MailboxAddress.Parse(address));
        }

        using var smtp = new SmtpClient { CheckCertificateRevocation = settings.CheckCertificateRevocation };
        var signedIn = false;
        if (oauth.IsConfigured)
        {
            try
            {
                // As legacy: 465 is TLS from the start, 587 upgrades with STARTTLS.
                var security = settings.Port switch { 465 => SecureSocketOptions.SslOnConnect, 587 => SecureSocketOptions.StartTls, _ => SecureSocketOptions.Auto };
                await smtp.ConnectAsync(settings.Host, settings.Port, security, cancellationToken);
                await smtp.AuthenticateAsync(new SaslMechanismOAuth2(oauth.AccountEmail, await tokens.GetAsync(cancellationToken)), cancellationToken);
                signedIn = true;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                // As legacy: the Google sign-in failed (a revoked or expired refresh token, Google down), so the email goes
                // with the user name and password instead, from that account (Gmail refuses a From it doesn't own).
                logger.LogWarning(e, "Gmail OAuth sign-in failed for \"{Subject}\"; sending with the SMTP user name and password instead", message.Subject);
                if (smtp.IsConnected)
                    await smtp.DisconnectAsync(true, cancellationToken);
                var fallback = new MailboxAddress(settings.DisplayName, settings.From);
                email.From.Clear();
                email.From.Add(fallback);
                email.Sender = fallback;
            }
        }
        if (!signedIn)
        {
            await smtp.ConnectAsync(settings.Host, settings.Port, cancellationToken: cancellationToken);
            if (settings.Port != 25)
                await smtp.AuthenticateAsync(settings.UserName, settings.Password, cancellationToken);
        }
        var response = await smtp.SendAsync(email, cancellationToken);
        await smtp.DisconnectAsync(true, cancellationToken);
        logger.LogInformation("Email \"{Subject}\" to {To} accepted: {Response}", message.Subject, string.Join(", ", to), response);
        return true;
    }

    /// <summary>The addresses to use: as legacy, never booking.com relays.</summary>
    private static List<string> Addresses(IEnumerable<string> addresses) => [.. addresses
        .Where(a => !string.IsNullOrWhiteSpace(a))
        .Select(a => a.Trim())
        .Where(a => !a.EndsWith("@booking.com", StringComparison.OrdinalIgnoreCase))
        .Distinct(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Writes the email as an .eml file in the pickup folder (relative to the content root); returns its path.</summary>
    private async Task<string> SaveAsync(MimeMessage email, string subject, MailOptions settings, CancellationToken cancellationToken)
    {
        var folder = Path.Combine(environment.ContentRootPath, settings.PickupDirectory);
        Directory.CreateDirectory(folder);
        var name = string.Concat($"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{subject}".Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        var path = Path.Combine(folder, $"{name[..Math.Min(name.Length, 120)]}-{Guid.NewGuid():N}.eml");
        await email.WriteToAsync(path, cancellationToken);
        return path;
    }
}
