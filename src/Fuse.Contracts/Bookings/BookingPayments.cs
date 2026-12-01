namespace Fuse.Contracts.Bookings;

/// <summary>A Stripe checkout for what a booking owes: the link, and a QR code of it (PNG data URL).</summary>
public sealed record PaymentLink(string Url, string QrCodeDataUrl, decimal Amount);

/// <summary>
/// A card payment link for what the guest owes (legacy "Generate Payment QR"). Paying it marks the
/// booking paid (see <see cref="ConfirmCheckout"/>).
/// </summary>
[Post("bookings/{BookingId}/payment-link"), Permission(FuseAction.Update, FuseResource.Bookings)]
public sealed record CreatePaymentLink(DefaultIdType BookingId) : ICommand<PaymentLink>;

/// <summary>Emails the guest a payment reminder with a card payment link (legacy "Send Payment Email").</summary>
[Post("bookings/{BookingId}/payment-email"), Permission(FuseAction.Update, FuseResource.Bookings)]
public sealed record SendPaymentEmail(DefaultIdType BookingId) : ICommand<string>;

public sealed record CheckoutConfirmation
{
    public bool Confirmed { get; init; }
    public int? Reference { get; init; }
    public DateTime? BookingDate { get; init; }
    public string Message { get; init; } = "";
    /// <summary>What was booked, for the confirmation page (when confirmed).</summary>
    public ConfirmedOrder? Order { get; init; }
}

/// <summary>A paid booking as the site's order confirmation shows it.</summary>
public sealed record ConfirmedOrder
{
    public string GuestName { get; init; } = "";
    /// <summary>The guest's email, partly hidden ("a•••@example.com"), or null when they have none.</summary>
    public string? EmailHint { get; init; }
    public decimal Total { get; init; }
    public decimal? AmountOutstanding { get; init; }
    public DateTime? PaidOn { get; init; }
    public IReadOnlyList<ConfirmedTour> Tours { get; init; } = [];
}

public sealed record ConfirmedTour
{
    public string TourName { get; init; } = "";
    public string? TourSlug { get; init; }
    public string? ImagePath { get; init; }
    public DateTime Start { get; init; }
    public DateTime? End { get; init; }
    public int GuestCount { get; init; }
    /// <summary>Per guest.</summary>
    public decimal Amount { get; init; }
    public string? Pickup { get; init; }
    public string? PackageName { get; init; }
    /// <summary>Everyone on the tour, lead guest first.</summary>
    public IReadOnlyList<string> GuestNames { get; init; } = [];
    public string? Phone { get; init; }
    /// <summary>"4 hours", "2 days", or null.</summary>
    public string? Duration { get; init; }
    /// <summary>Where to meet (plain text): the tour's own meeting point, else the booked pick up hostel's name and address.</summary>
    public string? MeetingPoint { get; init; }
    /// <summary>Know before you go: what to wear or bring (HTML).</summary>
    public string? KnowBeforeYouGo { get; init; }
    /// <summary>The tour's cancellation policy, else the standard one (HTML).</summary>
    public string? CancellationPolicy { get; init; }
    /// <summary>What's included (HTML).</summary>
    public string? Included { get; init; }
    /// <summary>A Google Maps link to the pick up (or the tour's address), or null when there's nowhere to point to.</summary>
    public string? MapUrl { get; init; }
}

/// <summary>
/// Records a completed Stripe checkout: the payment, the booking paid, the confirmation emails. Called by
/// the site's payment confirmation page and by Stripe's webhook; running it twice changes nothing.
/// Anyone may call it: the session id comes from Stripe and is checked with Stripe.
/// </summary>
[Post("payments/checkout/{SessionId}/confirm"), Public]
public sealed record ConfirmCheckout(string SessionId) : ICommand<CheckoutConfirmation>;

public sealed class ConfirmCheckoutValidator : AbstractValidator<ConfirmCheckout>
{
    public ConfirmCheckoutValidator() => RuleFor(x => x.SessionId).NotEmpty().MaximumLength(255).Matches("^cs_[A-Za-z0-9_]+$");
}

/// <summary>Something that happened to a booking without staff doing it here (paid by card, by the booking app).</summary>
public sealed record BookingActivityItem(long Sequence, DefaultIdType BookingId, int Reference, string Text);

/// <summary>What's happened since <see cref="GetBookingActivity.After"/>, and the latest sequence to ask after next time.</summary>
public sealed record BookingActivity(long Latest, IReadOnlyList<BookingActivityItem> Items);

/// <summary>
/// Bookings paid online since <see cref="After"/> (-1: just the latest sequence, to start from). Held in the server's
/// memory, so asking costs no database work; the Tour Bookings page asks every few seconds and shows each as a toast.
/// </summary>
[Get("bookings/activity"), Permission(FuseAction.View, FuseResource.TourBookings)]
public sealed record GetBookingActivity(long After = -1) : IQuery<BookingActivity>;
