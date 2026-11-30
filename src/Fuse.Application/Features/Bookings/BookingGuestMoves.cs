using Mediator;
using Microsoft.EntityFrameworkCore;
using Fuse.Application.Common.Mail;
using Fuse.Application.Features.Manifest;
using Fuse.Application.Features.Tours;
using Fuse.Contracts.Bookings;

namespace Fuse.Application.Features.Bookings;

/// <summary>
/// One guest off a tour into a booking of their own on another departure (a tour always includes the booking's lead
/// guest, so a guest can't have a tour line of their own on this booking). Both saves go through the booking's own save
/// (<see cref="SaveBooking"/>), in one transaction: the new booking first (so a full departure refuses it before
/// anything changes), then this one (which may refund through Stripe, so it goes last).
/// </summary>
internal sealed class MoveGuestToNewBookingHandler(IAppDbContext db, SupplierScope scope, ISender sender, SupplierNotices suppliers,
    GuestNotices guests, TourManifestEmails manifests) : ICommandHandler<MoveGuestToNewBooking, int>
{
    public async ValueTask<int> Handle(MoveGuestToNewBooking command, CancellationToken cancellationToken)
    {
        var (booking, item) = await BookingItems.LoadAsync(db, scope, command.ItemId, cancellationToken);
        if (item.TourId is null)
            throw new BusinessRuleException("Only a tour's guests can be moved.");
        if (booking.Cancelled == true || item.Cancelled == true)
            throw new BusinessRuleException("This tour is cancelled.");
        if (booking.Refunded == true || item.Refunded == true)
            throw new BusinessRuleException("This tour has been refunded, so its guests can't be moved.");
        if (booking.ConcurrencyVersion != command.ConcurrencyVersion)
            throw new ConflictException("Someone else changed this booking while you were choosing. Close it and open it again.");
        if (string.Equals(command.GuestId, booking.GuestId, StringComparison.OrdinalIgnoreCase))
            throw new BusinessRuleException("The lead guest is on every tour of the booking: move the whole tour with Edit instead.");
        var onTour = (item.Guests ?? []).FirstOrDefault(g => g.DeletedOn == null && g.GuestId.ToString().Equals(command.GuestId, StringComparison.OrdinalIgnoreCase))
            ?? throw new BusinessRuleException("That guest isn't on this tour.");
        if (onTour.Cancelled == true)
            throw new BusinessRuleException("That guest is cancelled on this tour.");
        // A package's tour: they take it at the package's price of it (what they were charged), without the package.
        var packageName = item.BookingPackageId is { } packageId
            ? await db.BookingPackages.AsNoTracking().Where(p => p.Id == packageId).Select(p => p.PackageName).FirstOrDefaultAsync(cancellationToken) ?? "package"
            : null;
        if (booking.PackIncentiveId is { } packId && await db.PackIncentiveTours.AnyAsync(t => t.PackIncentiveId == packId && t.TourId == item.TourId, cancellationToken))
            throw new BusinessRuleException("A guest on a pack-priced tour can't be moved on their own.");
        var departure = await db.TourDates.AsNoTracking().Where(d => d.Id == command.TourDateId)
            .Select(d => new { d.TourId, d.StartDate }).FirstOrDefaultAsync(cancellationToken)
            ?? throw new BusinessRuleException("That departure no longer exists. Choose another.");
        if (departure.TourId != item.TourId)
            throw new BusinessRuleException("Choose a departure of the same tour.");

        var share = item.Amount; // per guest
        var paid = booking.IsPaid;
        var movePayment = paid && command.Money == GuestMoveMoney.MovePayment;
        var suppliersTold = SupplierNotices.SuppliersTold(booking);
        var (reference, oldDateId, oldStart, itemId) = (booking.InvoiceId, item.TourDateId, item.StartDate, item.Id);
        var guestName = await db.Users.AsNoTracking().Where(u => u.Id == command.GuestId).Select(u => u.FullName ?? u.FirstName).FirstOrDefaultAsync(cancellationToken) ?? "Guest";

        var source = await sender.Send(new GetBookingEditor(booking.Id), cancellationToken);
        var tourName = source.Lines.Single(l => l.Key == itemId).TourName;
        source.Lines.Single(l => l.Key == itemId).GuestIds.RemoveAll(id => id.Equals(command.GuestId, StringComparison.OrdinalIgnoreCase));
        var moved = new BookingEditor
        {
            Description = $"Moved from booking {reference}",
            GuestId = command.GuestId,
            BookingSource = booking.BookingSource ?? "Online",
            PaymentMethod = BookingPaymentMethod.Stripe,
            AdditionalNotes = string.Join("\n", new[]
            {
                packageName is null ? null : $"{share:$#,##0.00} is the price of this tour in the package \"{packageName}\" on booking {reference}.",
                movePayment ? $"Paid {share:$#,##0.00} on booking {reference}." : null,
            }.Where(n => n is not null)) is { Length: > 0 } notes ? notes : null,
            Lines =
            [
                new BookingLine
                {
                    Key = Guid.NewGuid(), IsNew = true, TourId = item.TourId.Value, TourDateId = command.TourDateId, StartDate = departure.StartDate,
                    PickupLocation = item.PickupLocation, WaiverSigned = item.WaiverSigned == true,
                },
            ],
        };

        var newId = DefaultIdType.Empty;
        var newReference = 0;
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            newId = await sender.Send(new SaveBooking(moved, AllowOverCapacity: command.AllowOverCapacity), cancellationToken);
            var created = await db.Bookings.Include(b => b.Items).FirstAsync(b => b.Id == newId, cancellationToken);
            newReference = created.InvoiceId;
            // Credited to whoever made the original booking (staff sales), not whoever moved the guest.
            if (packageName is not null)
            {
                // Their package price of the tour, not its own price.
                foreach (var newItem in created.Items)
                    newItem.Update(null, null, share, null, null, null, null, null, null, null, newItem.PickupLocation, newItem.WaiverSigned,
                        newItem.TourCategoryId, booking.CreatedBy, null, null, null, null, null);
                created.Update(totalAmount: share, additionalNotes: created.AdditionalNotes, bookingSource: created.BookingSource);
            }
            created.Update(additionalNotes: created.AdditionalNotes, bookingSource: created.BookingSource, createdBy: booking.CreatedBy,
                amountOutstanding: movePayment && created.TotalAmount > share ? created.TotalAmount - share : null);
            foreach (var newItem in created.Items)
                newItem.CreatedBy = booking.CreatedBy;
            if (movePayment && created.TotalAmount <= share)
                created.FlagBookingAsPaid(); // their share covers it (anything over stays with the original booking)
            created.Touch();
            await db.SaveChangesAsync(cancellationToken);

            source.AdditionalNotes = string.Join("\n", new[] { source.AdditionalNotes, $"{guestName} moved to booking {newReference} ({departure.StartDate:d MMM yyyy HH:mm}){(packageName is null ? "" : $", taking {tourName} out of the package \"{packageName}\" at its package price of {share:$#,##0.00}")}." }
                .Where(n => !string.IsNullOrWhiteSpace(n)));
            await sender.Send(new SaveBooking(source,
                paid ? movePayment ? PaidTotalChange.KeepAmountPaid : PaidTotalChange.Refund : PaidTotalChange.None,
                paid && !movePayment ? share : 0, command.AllowOverCapacity), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });

        var original = await BookingLoader.LoadAsync(db, scope, booking.Id, cancellationToken);
        var theirs = await BookingLoader.LoadAsync(db, scope, newId, cancellationToken);
        var theirItem = theirs.Items.Single();
        if (command.EmailGuest)
            await guests.DateChangedAsync(theirs, theirItem.Id, oldStart, cancellationToken);
        if (command.EmailSuppliers && suppliersTold)
        {
            await suppliers.SendAsync(original, [itemId], SupplierNotice.Updated, cancellationToken, told: true);
            // Their own booking: confirmed to the suppliers once it's paid (now, with their payment moved; else when it is).
            if (theirs.IsPaid)
                await suppliers.SendAsync(theirs, [theirItem.Id], SupplierNotice.Confirmed, cancellationToken, told: true);
        }
        if (oldDateId is { } old)
            await manifests.ResendIfSentAsync(old, cancellationToken);
        if (oldDateId != command.TourDateId)
            await manifests.ResendIfSentAsync(command.TourDateId, cancellationToken);
        return newReference;
    }
}
