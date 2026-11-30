---
title: Cancel a booking
summary: Cancel a whole paid or partly paid booking or just one of its tours, with or without a refund, and free the places.
order: 50
permission: Delete TourBookings
minutes: 2
---
Cancel a booking when the guest isn't going any more. You can cancel the whole booking or just one tour on it, and refund some of the money at the same time.

## Cancel the whole booking
1. Go to **Bookings › Tour Bookings** and find the booking.
2. Open the `⋮` menu at the end of its row and choose **Cancel**.
3. To give money back, enter the **Amount to refund** (it can't be more than what's been paid: the booking's total, or on a partly paid booking what the guest has paid so far). To cancel without a refund, leave it at zero.
  ![The Cancel Booking dialog, with the amount to refund.](tour-bookings-cancel-booking.png)
4. Select **Cancel booking**. To go back without cancelling, select **Keep**.

## Cancel one tour
1. Find the booking and select the **Show details** icon on its row.
2. In **Tours**, open the `⋮` menu at the end of the tour and choose **Cancel**.
  ![The ⋮ menu on one tour in a booking's details, with Refund and Cancel.](tour-bookings-cancel-tour.png)
3. Enter an **Amount to refund** or leave it at zero, then select **Cancel tour**.

You can also cancel one tour from the **Tours** step of the booking wizard (the `⋮` menu on the tour's line). It's cancelled straight away, not when you save.

## What happens next
- The places on each departure are freed for other guests.
- Cancelling the last tour on a booking cancels the whole booking.
- Suppliers whose tours were cancelled are emailed, if they were told about the booking (it was paid).
- The guest is emailed that their booking (or the tour) was cancelled, with any amount refunded. Guests without an email address get nothing.
- A refund goes back through Stripe if the booking was paid by Stripe checkout. If it wasn't, the refund is only recorded, and you must give the money back by hand.

## Unpaid bookings
**Cancel** only shows on paid and partly paid bookings. An unpaid booking can be removed instead: open its `⋮` menu, choose **Delete** and confirm with **Delete booking**. Its places are freed. Suppliers aren't emailed.

> **Tip:** A cancelled booking that hasn't been refunded can be put back with **Un-cancel**.
> **Warning:** Once anything on a booking has been refunded, it can't be un-cancelled.

## Related
- [Un-cancel a booking](tour-bookings/uncancel-a-booking)
- [Refund a booking](tour-bookings/refund-a-booking)
- [Supplier emails](suppliers/supplier-emails)
