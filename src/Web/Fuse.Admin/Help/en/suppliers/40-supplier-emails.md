---
title: Supplier emails
summary: When suppliers are emailed about a booking on their tours: confirmed, cancelled and reinstated.
order: 40
minutes: 3
release: 2026-12
---
Suppliers are emailed automatically about bookings on the tours they run. Each email only lists that supplier's own tours on the booking, with each guest's name and pick up location.

## Booking confirmation
Subject: "Booking Confirmation". It tells the supplier a new booking has been made. It's sent once per booking:
- when the guest pays by card through Stripe (on the website, or with a payment link or QR code), with the guest's own confirmation, or
- when staff make the booking paid another way: by adding a payment, with **Flag as Paid**, or by saving a booking that's fully paid.

## Booking cancelled
Subject: "Booking Cancelled", with the booking's reference. It's sent when you cancel the whole booking, or one tour on it. It lists the tours that were cancelled and says the guests won't be joining.

## Booking reinstated
Subject: "Booking Reinstated", with the booking's reference. It's sent when you un-cancel a booking, and says the booking is going ahead after all.


## When nothing is sent
- The tour has no **Supplier**, or the supplier's account has no email address or isn't active.
- The booking was never confirmed or paid. Suppliers weren't told about it, so they aren't told it's cancelled either.
- You change a booking: for example move it to another departure, or add or remove guests. Tell the supplier yourself.
- A refund on its own.

## The daily manifest
Suppliers don't get the daily manifest email. It goes to the hostels in the tour's locations, one hour before each departure. See [Manifest emails](manifest/manifest-emails).

> **Tip:** Each supplier gets their own email per booking, so a booking with tours from two suppliers sends two emails.
> **Warning:** Cancelling a tour emails its supplier straight away. Make sure it's the right booking before you confirm.

## Related
- [Un-cancel a booking](tour-bookings/uncancel-a-booking)
- [Cancel a booking](tour-bookings/cancel-a-booking)
- [Emails guests and suppliers get](tour-bookings/booking-emails)
- [Tour booking settings](tours/tour-booking-settings)
