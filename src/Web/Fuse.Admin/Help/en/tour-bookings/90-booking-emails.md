---
title: Emails guests and suppliers get
summary: Which emails the guest and each tour's supplier receive when a booking is paid, cancelled, refunded or un-cancelled.
order: 90
minutes: 2
release: 2026-12
---
Some booking actions send emails automatically. This is what goes out, and when.

## The guest
- **Confirmation**: when they pay by card through Stripe (the website, a payment QR code or a payment email). It's sent once per booking, to the primary guest's email.
- **Payment email**: when you choose **Send Payment Email**. It has a link to pay what's owed by card.
- **Booking cancelled**: when you cancel the booking or one of its tours. It lists what was cancelled and any amount refunded.
- **Refund**: when you refund the booking, one of its tours or one payment, or a refund when you change a paid booking. It says how much was refunded.
- Nothing is sent when you add a payment, flag a booking as paid, change (without a refund), un-cancel or delete a booking.
- A guest without an email address gets none of these.

## Suppliers
Each supplier with tours on the booking gets an email about their own tours:
- **Confirmed**: when the booking is paid by card through Stripe, and now also when staff make it paid another way: a cash booking, **Add Payment** that pays it in full, or **Flag as Paid**.
- **Cancelled**: when the booking, or one of their tours on it, is cancelled.
- **Reinstated**: when a cancelled booking is un-cancelled.
- Suppliers only hear about cancellations and reinstatements on bookings they were told about (paid ones).
- Changing a tour's date, price, pick up or guests emails its suppliers too: see [Edit a tour on a booking](tour-bookings/edit-a-tour).

> **Tip:** Suppliers need an email address on their account, and an active account, to get these emails.
> **Warning:** Cancelling or un-cancelling a paid booking emails its suppliers straight away.

## Related
- [Supplier emails](suppliers/supplier-emails)
- [Take a payment](tour-bookings/take-a-payment)
- [Cancel a booking](tour-bookings/cancel-a-booking)
