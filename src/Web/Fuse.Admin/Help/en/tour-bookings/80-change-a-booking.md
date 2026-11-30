---
title: Change a booking
summary: Edit a booking's details, move a tour to another departure, change guests, and handle a new total on a paid booking.
order: 80
permission: Update Bookings
minutes: 4
---
Open a booking in the booking wizard to change it. Your changes are only saved when you select **Save** on the last step.

## Steps
1. Go to **Bookings › Tour Bookings** and find the booking.
2. Open the `⋮` menu at the end of its row and choose **Edit**.
3. On **Booking Details**, change the description, source or notes. Select **Change** beside the primary guest to pick someone else.
4. On **Tours**, use the icon or `⋮` menu at the end of a tour's line:
- **Edit**: change the tour, its departure and price (the same day strip and price tiles as [Edit a tour on a booking](tour-bookings/edit-a-tour), with the difference on each), the **Pick Up Location**, **Has a Waiver been signed?**, and its **Additional Guests**. Select **Done**.
  For a tour in a package, **Edit** moves it to another departure of the same tour.
- **Delete**: take the tour off the booking. Its places are freed when you save.
5. Select **Next** to check the **Summary** (it shows the old total if it changed), then **Save**.

## What you can change
- **Unpaid booking**: everything.
- **Paid booking**: you can move a tour to another departure or pick up. You can't add or remove tours, packages or the pack, or change the description, source or notes. Only administrators can change a tour or its guests.
- **Refunded booking**: departures and pick ups can't change either.
- **Cancelled booking**: opens to look at only. Select **Close**.
- **Booked By** (the staff member credited with the sale) can only be changed by staff who may update staff.
- **Payment Method** can only be changed by the staff who can flag bookings as paid, or by an administrator within an hour of booking. Changing it to **Cash** records a cash payment for what's owed.

## Full departures
Departures without enough spaces for the tour's guests are listed as "full: needs 3, 1 left". Only administrators can choose one; the tour then goes over capacity.

## If a paid booking's total changes
When you save, a dialog asks what to do with the difference:
- The total went up: **Charge** the difference (the booking becomes unpaid for it, so you can take a payment), or **Keep amount paid**.
- The total went down: enter an amount and select **Refund … and save**, or **Save without a refund**.

## If someone else changes it
While a booking is open, it's checked every 30 seconds. If someone takes a payment, refunds or checks in guests meanwhile, a yellow banner says what changed. Select **Reload** to see the latest before saving. Your unsaved changes are lost when you reload.

> **Tip:** Refunding or cancelling one tour from the wizard happens straight away, not when you save.
> **Warning:** Changing a booking here doesn't email the guest or the suppliers. To change one tour and tell them, use [Edit a tour on a booking](tour-bookings/edit-a-tour) instead.

## Related
- [Edit a tour on a booking](tour-bookings/edit-a-tour)
- [Packages and pack incentives](tour-bookings/packages-and-packs)
- [Take a payment](tour-bookings/take-a-payment)
- [Cancel a booking](tour-bookings/cancel-a-booking)
