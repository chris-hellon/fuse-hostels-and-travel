---
title: Take a payment
summary: Record cash or a card payment, show a payment QR code, email a payment link, or flag a booking as paid.
order: 40
permission: Update Bookings
minutes: 2
---
When a guest still owes money on a booking, take the payment from the booking's `⋮` menu. These options only show on bookings that aren't cancelled or refunded and still have something owed.

## Steps
1. Go to **Bookings › Tour Bookings** and find the booking.
2. Open the `⋮` menu at the end of its row and choose one of these:
  ![The ⋮ menu of an unpaid booking, with the payment options.](tour-bookings-payment-menu.png)
- **Add Payment**: record money you've received. Choose the **Payment Type** (**Cash** or **Stripe**) and the **Amount** (it starts at the outstanding balance and can't be more). For **Stripe**, also enter the **Stripe Payment ID** (it starts `pi_`). Select **Add Payment**.
- **Generate Payment QR**: shows a QR code and payment link for what's owed. The guest scans it and pays by card. Select **Done** when they've finished, or copy the link to send it yourself.
- **Send Payment Email**: emails the guest a link to pay what's owed by card. Confirm with **Send email**.

## Flag as Paid
Only a few staff, set up by the administrator, see **Flag as Paid** in the menu. It marks the booking paid in full without recording any payment. Use it only when the money has been taken another way and can't be recorded.
  ![The Flag as paid confirmation.](tour-bookings-flag-as-paid.png)

## What happens next
- A card payment (QR code or payment email) marks the booking paid as soon as it goes through, records the payment, and emails the guest their confirmation.
- When a payment you add, or **Flag as Paid**, makes the booking fully paid, each supplier with tours on it is emailed the booking.
- A part payment leaves the booking **Partially Paid**, with the rest shown as **Outstanding** in its details.

> **Tip:** Generate Payment QR and Send Payment Email need the guest to have an email address. Add one to the guest first if you see that message.
> **Warning:** Adding a payment or flagging as paid does not email the guest a confirmation. Only a card payment through the link does.

## Related
- [Refund a booking](tour-bookings/refund-a-booking)
- [Emails guests and suppliers get](tour-bookings/booking-emails)
