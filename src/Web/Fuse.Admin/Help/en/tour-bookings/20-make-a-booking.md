---
title: Make a booking
summary: Book one or more tours for a guest with the booking wizard, and take payment by cash or card.
order: 20
permission: Create Bookings
minutes: 5
---
Use the booking wizard to book tours for a guest at the desk or on the phone. Nothing is saved until you select **Save** on the last step.

## Before you start
- The guest must be in the system with an email address. You can create them in the wizard if they're new.

## Steps
1. Go to **Bookings › Tour Bookings** and select **Create**, or use **New booking** (the `+` button) in the top bar on any page.
2. On **Booking Details**, find the **Primary Guest**: search by name or email and choose them, or select **Create Guest** to add a new one.
  ![The first step of the booking wizard, with the guest search and the booking fields.](tour-bookings-wizard-details.png)
3. Fill in the **Description**, the **Payment Method**, the **Booking Source** and any **Additional Notes** (for example dietary needs). Select **Next**.
4. On **Tours**, select **Add Tour(s)**. Tick the tours (you can filter by **Category** or search by name), then select **Next**.
5. For each tour, pick a day in the strip (the calendar at the end jumps to any date), then a time and price tile. Each time shows its spaces left; one without enough for the group shows as full, and only administrators can choose it. With several tours, the next one opens when you choose. Select **Next**.
6. Choose the **Pick Up Location** (or **Other** and type it), and add any additional guests. The primary guest goes on every tour; the guests you add here go on every tour you selected. Select **Add 1 tour** (or **Add 2 tours**…).
7. Repeat **Add Tour(s)** for tours with different guests. To change or remove a tour, use the icon or `⋮` menu at the end of its line.
8. Select **Next** to see the **Summary**, check the guest, total and tours, then select **Save**.

## What happens next
- **Cash**: the booking is marked paid straight away. If its tours have a supplier, each supplier is emailed the booking.
- **Stripe**: a QR code and payment link open straight away. The guest scans it (or you copy the link) and pays by card. When the payment goes through, the booking is marked paid and the guest gets a confirmation email.
- Each departure's places are taken as soon as you save.

> **Tip:** If the tours you pick make up a package, or qualify for a pack incentive, the wizard offers to apply it. See [Packages and pack incentives](tour-bookings/packages-and-packs).
> **Tip:** Starting a booking from a hostel guest (for example on Hostel Bookings) fills in the guest and offers departures during their stay first.

## Related
- [Packages and pack incentives](tour-bookings/packages-and-packs)
- [Take a payment](tour-bookings/take-a-payment)
- [Change a booking](tour-bookings/change-a-booking)
- [Emails guests and suppliers get](tour-bookings/booking-emails)
