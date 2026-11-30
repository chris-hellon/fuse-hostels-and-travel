---
title: Tour prices and commission
summary: Add the prices a tour is sold at, and the staff commission each one pays.
order: 20
permission: Update Tours
minutes: 5
---
A tour can have several prices, for example "Per Person" and "Private Tour". Each departure on the **Dates** step uses one of them. Each price also holds the staff commission for selling it.

## Steps
1. Open the tour (**Management › Tours › Tours**, `⋮` menu, **Edit**) and go to the **Pricing** step.
2. Click **Add price**. To change a price, click its pencil icon.
  ![The Pricing step, listing two prices with their commission.](tours-pricing-step.png)
3. Fill in the **Price** (at least $1) and a **Title**, for example "Per Person". The **Description** is optional, for example "(3D/2N)".
  ![The Create Tour Price dialog.](tours-price-dialog.png)
4. Choose where the price can be booked:
  **Publish to Website?** on: guests can book it on the website. **In House Only?** on: it's only for staff booking in the admin.
5. Leave **Day Duration**, **Night Duration** and **Hour Duration** empty to use the tour's duration. They decide when each departure on this price ends.
6. Fill in the commission fields if staff earn commission on this price (see below).
7. Use **Month From** and **Month To** if this price is only for some months of the year.
8. Click **Confirm**, then **Save** the tour on its last step.

## Commission fields
- **Commission Amount**: what a staff member earns for each guest they sell on this price. Leave it empty for no commission.
- **Commission Minimum Pax**: commission is only paid once at least this many paying guests are booked, counting everyone's sales, not only one staff member's. Leave it empty for no minimum.
- **Minimum Applies To**: count the guests on each departure (**Per departure**) or on every departure of the tour that day (**Per day, all departures**).
- Commission shows on **Reports › Staff Bookings**.

> **Tip:** For a shared product that should never count as a staff sale, turn on **Exclude from staff sales & commission** on the tour's **Booking** step instead.
> **Warning:** A price with booked dates can't be deleted. Deleting any other price also removes its upcoming dates when you save.

## Related
- [Add and remove tour dates](tours/tour-dates)
- [Tour booking settings](tours/tour-booking-settings)
- [Package commission and minimum pax](packages/package-commission)
