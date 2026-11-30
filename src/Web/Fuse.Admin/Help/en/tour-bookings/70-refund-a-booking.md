---
title: Refund a booking
summary: Give back part or all of what was paid on a booking, or on one tour on it, through Stripe.
order: 70
permission: Delete TourBookings
minutes: 2
---
Refund money on a paid or partly paid booking without cancelling it, for example when a guest gets a discount after paying. You can refund the whole booking or one tour.

## Refund the whole booking
1. Go to **Bookings › Tour Bookings** and find the booking.
2. Open the `⋮` menu at the end of its row and choose **Refund**.
3. Enter the **Amount to refund**. The dialog shows the most you can refund: what's been paid (on a partly paid booking, what the guest has paid so far).
  ![The Refund Booking dialog.](tour-bookings-refund-booking.png)
4. Select **Refund**. A message says how much was refunded.

## Refund one tour
1. Select the **Show details** icon on the booking's row.
2. In **Tours**, open the `⋮` menu at the end of the tour and choose **Refund**.
3. Enter the amount (up to the tour's total price) and select **Refund**.

## Where the money goes
- If the booking was paid by Stripe checkout (the QR code, payment email or website), the money goes back to the guest's card through Stripe.
- If it wasn't (for example cash), the refund is only recorded. Give the money back by hand.
- A refund less than what was paid marks the booking **Partial Refund**; all of it marks it **Refunded**.
- The guest is emailed how much was refunded. Guests without an email address get nothing.

> **Tip:** Card payments can also be refunded one at a time from **Reports › Payments**. Cash payments have no refund there: give the money back by hand.
> **Warning:** A Stripe refund can't be undone here, and a refunded booking can no longer be un-cancelled.
> **Warning:** To refund and stop the guest going, use Cancel instead, so the places are freed.

## Related
- [Cancel a booking](tour-bookings/cancel-a-booking)
- [Take a payment](tour-bookings/take-a-payment)
