using Mediator;
using Fuse.Application.Common.Jobs;
using Fuse.Application.Common.Mail;
using Fuse.Application.Features.Manifest;
using Fuse.Application.Features.Tours;
using Fuse.Contracts.Bookings;

namespace Fuse.Application.Features.Bookings;

/// <summary>
/// One tour changed and saved straight away (the booking details' Edit), through the booking's own save
/// (<see cref="SaveBooking"/>), so places, prices and a paid booking's difference follow exactly the wizard's rules.
/// Then the tour's suppliers hear of any change (a new date, price, guests, pick up, waiver; a new tour's suppliers get a
/// confirmation and the old one's a cancellation), the guest of a new date or tour, and a hostel manifest that already
/// went for its departure (or the one it left) goes again.
/// </summary>
internal sealed class EditBookingItemHandler(IAppDbContext db, SupplierScope scope, ISender sender, SupplierNotices suppliers,
    GuestNotices guests, TourManifestEmails manifests, IBookingEmails emails, IBackgroundJobs jobs) : ICommandHandler<EditBookingItem>
{
    public async ValueTask<Unit> Handle(EditBookingItem command, CancellationToken cancellationToken)
    {
        var (booking, item) = await BookingItems.LoadAsync(db, scope, command.ItemId, cancellationToken);
        if (item.TourId is null)
            throw new BusinessRuleException("Only a tour can be edited here.");
        if (booking.Cancelled == true || item.Cancelled == true)
            throw new BusinessRuleException("This tour is cancelled: un-cancel it first.");
        if (booking.Refunded == true || item.Refunded == true)
            throw new BusinessRuleException("This tour has been refunded, so it can't be changed.");
        if (booking.ConcurrencyVersion != command.ConcurrencyVersion)
            throw new ConflictException("Someone else changed this booking while you were editing it. Close it and open it again.");

        var editor = await sender.Send(new GetBookingEditor(booking.Id), cancellationToken);
        var line = editor.Lines.Single(l => l.Key == item.Id);
        var posted = command.Line;
        var beforeGuests = line.GuestIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        // A new date or time is a move; another price at the same time is an update (as guests, pick up or waiver).
        var (dateMoved, tourChanged) = (posted.StartDate != line.StartDate, posted.TourId != line.TourId);
        var changed = posted.TourDateId != line.TourDateId || tourChanged || (posted.PickupLocation ?? "") != (line.PickupLocation ?? "")
                      || posted.WaiverSigned != line.WaiverSigned || !beforeGuests.SetEquals(posted.GuestIds);
        if (!changed)
            throw new BusinessRuleException("Nothing has changed.");

        var (oldDateId, oldStart) = (item.TourDateId, item.StartDate);
        var suppliersTold = SupplierNotices.SuppliersTold(booking); // before charging a difference makes it unpaid
        // The tour as its old suppliers knew it, to tell them it's off when it's now another tour.
        var oldTour = tourChanged ? await BookingEmailLoader.LoadAsync(db, booking.Id, cancellationToken, [item.Id]) : null;

        (line.TourId, line.TourDateId, line.StartDate) = (posted.TourId, posted.TourDateId, posted.StartDate);
        (line.PickupLocation, line.WaiverSigned, line.GuestIds) = (posted.PickupLocation, posted.WaiverSigned, [.. posted.GuestIds]);
        await sender.Send(new SaveBooking(editor, command.PaidChange, command.RefundAmount, command.AllowOverCapacity), cancellationToken);

        var saved = await BookingLoader.LoadAsync(db, scope, booking.Id, cancellationToken);
        if (command.EmailGuest && (dateMoved || tourChanged))
            await guests.DateChangedAsync(saved, item.Id, oldStart, cancellationToken, oldTour?.Items.FirstOrDefault()?.TourName);
        if (command.EmailSuppliers && suppliersTold)
        {
            if (oldTour is not null)
            {
                await SupplierNotices.SendAsync(db, emails, jobs, oldTour, SupplierNotice.Cancelled, cancellationToken);
                await suppliers.SendAsync(saved, [item.Id], SupplierNotice.Confirmed, cancellationToken, told: true);
            }
            else
            {
                await suppliers.SendAsync(saved, [item.Id], dateMoved ? SupplierNotice.DateChanged : SupplierNotice.Updated, cancellationToken,
                    dateMoved ? oldStart : null, told: true);
            }
        }
        if (oldDateId is { } old && old != posted.TourDateId)
            await manifests.ResendIfSentAsync(old, cancellationToken);
        await manifests.ResendIfSentAsync(posted.TourDateId, cancellationToken);
        return Unit.Value;
    }
}
