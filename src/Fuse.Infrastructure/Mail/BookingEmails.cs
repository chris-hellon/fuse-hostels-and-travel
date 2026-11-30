using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Fuse.Application.Common.Mail;
using Fuse.Infrastructure.Mail.Templates;

namespace Fuse.Infrastructure.Mail;

/// <summary>Renders the booking email components to HTML (Blazor's HtmlRenderer, no browser needed).</summary>
internal sealed class BookingEmails(IServiceProvider services, ILoggerFactory logs, IOptions<MailBrand> brand) : IBookingEmails
{
    public async Task<EmailMessage> PaymentReminderAsync(BookingEmail booking, string to, string checkoutUrl) =>
        new([to], $"Payment reminder for booking {booking.Reference}", await RenderAsync<PaymentReminder>(new()
        {
            [nameof(PaymentReminder.Brand)] = brand.Value,
            [nameof(PaymentReminder.Booking)] = booking,
            [nameof(PaymentReminder.CheckoutUrl)] = checkoutUrl,
        }));

    public async Task<EmailMessage> ConfirmationAsync(BookingEmail booking, string to) =>
        new([to], $"{brand.Value.TenantName} Order Confirmation", await RenderAsync<BookingConfirmation>(new()
        {
            [nameof(BookingConfirmation.Brand)] = brand.Value,
            [nameof(BookingConfirmation.Booking)] = booking,
        }));

    public async Task<EmailMessage> SupplierConfirmationAsync(BookingEmail booking, string supplierId, string to, SupplierNotice notice = SupplierNotice.Confirmed,
        DateTime? movedFrom = null) =>
        new([to], notice switch
        {
            SupplierNotice.Cancelled => $"{brand.Value.TenantName} Booking Cancelled - {booking.Reference}",
            SupplierNotice.Reinstated => $"{brand.Value.TenantName} Booking Reinstated - {booking.Reference}",
            SupplierNotice.DateChanged => $"{brand.Value.TenantName} Booking Date Changed - {booking.Reference}",
            SupplierNotice.Updated => $"{brand.Value.TenantName} Booking Updated - {booking.Reference}",
            _ => $"{brand.Value.TenantName} Booking Confirmation",
        }, await RenderAsync<SupplierBookingConfirmation>(new()
        {
            [nameof(SupplierBookingConfirmation.Brand)] = brand.Value,
            [nameof(SupplierBookingConfirmation.Booking)] = booking,
            [nameof(SupplierBookingConfirmation.SupplierId)] = supplierId,
            [nameof(SupplierBookingConfirmation.Notice)] = notice,
            [nameof(SupplierBookingConfirmation.MovedFrom)] = movedFrom,
        }));

    public async Task<EmailMessage> DateChangedAsync(BookingEmail booking, string to, DateTime movedFrom, string? previousTour = null) =>
        new([to], $"{brand.Value.TenantName} Booking {(previousTour is null ? "Date Changed" : "Changed")} - {booking.Reference}", await RenderAsync<GuestBookingDateChanged>(new()
        {
            [nameof(GuestBookingDateChanged.Brand)] = brand.Value,
            [nameof(GuestBookingDateChanged.Booking)] = booking,
            [nameof(GuestBookingDateChanged.MovedFrom)] = movedFrom,
            [nameof(GuestBookingDateChanged.PreviousTour)] = previousTour,
        }));

    public async Task<EmailMessage> CancellationAsync(BookingEmail booking, string to, bool wholeBooking, decimal refunded) =>
        new([to], $"{brand.Value.TenantName} Booking Cancelled - {booking.Reference}", await RenderAsync<GuestBookingCancelled>(new()
        {
            [nameof(GuestBookingCancelled.Brand)] = brand.Value,
            [nameof(GuestBookingCancelled.Booking)] = booking,
            [nameof(GuestBookingCancelled.WholeBooking)] = wholeBooking,
            [nameof(GuestBookingCancelled.Refunded)] = refunded,
        }));

    public async Task<EmailMessage> RefundAsync(BookingEmail booking, string to, decimal refunded) =>
        new([to], $"{brand.Value.TenantName} Refund for Booking {booking.Reference}", await RenderAsync<GuestBookingRefunded>(new()
        {
            [nameof(GuestBookingRefunded.Brand)] = brand.Value,
            [nameof(GuestBookingRefunded.Booking)] = booking,
            [nameof(GuestBookingRefunded.Refunded)] = refunded,
        }));

    public async Task<EmailMessage> TourManifestAsync(TourManifest manifest, string to) =>
        new([to], $"Today's Tour Manifests for {manifest.TourName} - {manifest.StartDate:HH:mm}", await RenderAsync<ManifestEmail>(new()
        {
            [nameof(ManifestEmail.Brand)] = brand.Value,
            [nameof(ManifestEmail.Manifest)] = manifest,
        }))
        {
            Attachments = [new EmailAttachment(manifest.Spreadsheet.FileName, manifest.Spreadsheet.ContentType, manifest.Spreadsheet.Content)],
        };

    private Task<string> RenderAsync<TComponent>(Dictionary<string, object?> parameters) where TComponent : IComponent =>
        EmailRenderer.RenderAsync<TComponent>(services, logs, parameters);
}
