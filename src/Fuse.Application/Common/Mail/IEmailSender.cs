namespace Fuse.Application.Common.Mail;

public sealed record EmailMessage(IReadOnlyList<string> To, string Subject, string HtmlBody)
{
    public IReadOnlyList<string> Bcc { get; init; } = [];
    /// <summary>Where replies go (an enquiry: the visitor), instead of the sending address.</summary>
    public string? ReplyTo { get; init; }
    /// <summary>
    /// Sent by a scheduled job rather than because someone did something (the tour manifests). Never sent outside
    /// production, whatever Mail:Mode says: written to the local mail folder instead.
    /// </summary>
    public bool Automated { get; init; }
    /// <summary>
    /// Written by a person (a staff reply to an enquiry or job application), so it goes without the Auto-Submitted header
    /// every other email carries: mail apps may hide or not answer an "auto-generated" email.
    /// </summary>
    public bool WrittenByStaff { get; init; }
    /// <summary>Files sent with it (e.g. a manifest spreadsheet).</summary>
    public IReadOnlyList<EmailAttachment> Attachments { get; init; } = [];
    /// <summary>Its Message-ID header (without angle brackets), when it's to be found again (an enquiry's emails); else one is made.</summary>
    public string? MessageId { get; init; }
    /// <summary>The Message-ID it answers (In-Reply-To), so mail apps show it in the same conversation.</summary>
    public string? InReplyTo { get; init; }
    /// <summary>The conversation's earlier Message-IDs, oldest first (References).</summary>
    public IReadOnlyList<string> References { get; init; } = [];
}

public sealed record EmailAttachment(string FileName, string ContentType, byte[] Content);

/// <summary>
/// Sends email. Outside production nothing reaches a real inbox unless it's on the configured allow-list;
/// by default development writes messages to a local folder instead (see Mail settings).
/// </summary>
public interface IEmailSender
{
    /// <summary>False when none of its recipients may receive email here (outside production's allow-list), so nothing went.</summary>
    Task<bool> SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

public static class EmailQueue
{
    /// <summary>Sends in the background (retried), so a slow or failing mail server never fails the request.</summary>
    public static void EnqueueEmail(this Jobs.IBackgroundJobs jobs, EmailMessage message)
    {
        // Stored with its type names until sent: plain arrays, not the compiler's lists from [..] (which can't be read back).
        var stored = message with
        {
            To = message.To.ToArray(), Bcc = message.Bcc.ToArray(), Attachments = message.Attachments.ToArray(), References = message.References.ToArray(),
        };
        jobs.Enqueue<IEmailSender>(sender => sender.SendAsync(stored, CancellationToken.None));
    }
}
