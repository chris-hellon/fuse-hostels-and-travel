using Fuse.Contracts.Api;
using Fuse.Contracts.Bookings;
using Fuse.Contracts.Manifest;
using MudBlazor;
using Fuse.Admin.Components;

namespace Fuse.Admin.Pages.Bookings.Dialogs;

/// <summary>
/// Moving someone from the manifest or the calendar: a guest moves to a booking of their own on another date
/// (<see cref="MoveGuestDialog"/>); the lead guest is on every tour of the booking, so for them it's the whole tour
/// (<see cref="BookingLineDialog"/>'s Edit).
/// </summary>
public static class GuestMoves
{
    /// <summary>True when something moved (the list should reload).</summary>
    public static async Task<bool> MoveAsync(IApi api, IDialogService dialogs, ISnackbar snackbar, int reference, DefaultIdType tourId, DateTime start,
        DefaultIdType? tourDateId, string guestId, string guestName)
    {
        ManifestBookingRef? found = null;
        BookingAbilities abilities = new();
        if (!await snackbar.TryAsync(async () =>
            {
                found = await api.Send(new FindManifestBooking(reference, tourId, start, tourDateId, guestId));
                abilities = await api.Send(new GetBookingAbilities());
            }) || found is null)
            return false;
        if (found.IsLead)
            return await BookingLineDialog.EditNowAsync(api, dialogs, found.BookingId, found.ItemId);
        var dialog = await dialogs.ShowAsync<MoveGuestDialog>(null, new DialogParameters<MoveGuestDialog>
        {
            { d => d.BookingId, found.BookingId },
            { d => d.ItemId, found.ItemId },
            { d => d.GuestId, guestId },
            { d => d.GuestName, guestName },
            { d => d.IsAdmin, abilities.IsAdmin },
        }, MoveGuestDialog.Options);
        return await dialog.Result is { Canceled: false };
    }
}
