---
title: Move one guest to another date
summary: Move one guest off a tour onto another date: they get a booking of their own, and the money is moved or refunded.
order: 76
permission: Update Bookings
minutes: 1
release: 2026-12
---
When one guest in a group wants another day, move just them. Every tour on a booking includes its lead guest, so the moved guest gets a booking of their own on the new date, as its lead guest. Everyone else stays where they are.

## Steps
1. Open the booking's details on **Bookings › Tour Bookings**, and show the tour's guests (the people icon on its line).
2. Open the `⋮` menu on the guest's row and choose **Move to another date**. The same option is on each guest's row in **Today's Manifest** and in a departure's guest list on the **Calendar**.
3. Pick the day and the time and price tile, as in [Edit a tour on a booking](tour-bookings/edit-a-tour). Each tile shows the difference against what they pay now.
4. On a paid booking, choose what happens to their share:
- **Move their payment**: it counts as paid on their new booking (if the new date costs more, they owe the difference). This booking keeps what was paid.
- **Refund**: their share is refunded from this booking (to the card for a Stripe payment), and their new booking is unpaid.
5. Leave the email boxes ticked to tell the guest and the tour's suppliers, then select **Move guest**.

## What happens
- Their new booking says "Moved from booking …", and this booking's notes say where they went.
- Their place moves from the old departure to the new one, and the sale stays credited to whoever made the booking.
- The suppliers get "Booking Updated" for this booking, and a confirmation for the new one once it's paid.
- On a package's tour, only that tour moves. Their new booking has it at the price it was in the package, without the package, and they stay on this booking's other tours. You're asked to confirm first, and both bookings' notes say what happened.

> **Tip:** The lead guest can't be moved on their own. To move everyone, use **Edit** on the tour instead. From the manifest or calendar, choosing **Move to another date** on the lead guest opens **Edit** for their tour.
> **Tip:** On a paid booking, only an administrator can move a guest, so other staff don't see **Move to another date** there.
> **Warning:** Choosing **Refund** gives the money back straight away. It can't be undone.

## Related
- [Edit a tour on a booking](tour-bookings/edit-a-tour)
- [Take a payment](tour-bookings/take-a-payment)
