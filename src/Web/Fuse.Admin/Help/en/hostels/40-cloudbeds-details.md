---
title: Cloudbeds details
summary: What the Cloudbeds property id, widget key and API key on a hostel are used for, and why prices may not show.
order: 40
minutes: 2
---
Each hostel is linked to its Cloudbeds account. The link is shown in the **Cloudbeds** box on the **Details** step of the property wizard.

## What you see
- **Property id**: the hostel's id in Cloudbeds.
- **Widget key**: used to send guests to the hostel's Cloudbeds booking page.
- **API key**: shown with only its last 4 characters. The website uses it to read room types, photos, prices and free beds.
  ![The read-only Cloudbeds box on the Details step.](hostels-cloudbeds-box.png)

These details are set up by the Cloudbeds connection and can't be changed in the property wizard. Ask your manager if they need changing.

## What they are used for
- **Accommodation** on the hostel's page: room types, photos and prices. See [Rooms and the Accommodation section](hostels/rooms-and-accommodation).
- **Stay the night** on the events pages: each hostel's cheapest dorm bed and private room for the night picked. Only hostels that are on the website and have a widget key are listed.
- Guest and hostel booking details in the admin, such as **Bookings › Hostel Bookings**.

## If prices don't show
- The hostel's Cloudbeds API key must be allowed to read rates and availability. Without that, room cards show no prices and Stay the night lists the hostel without a price.
- If Cloudbeds doesn't answer at all, the Accommodation section shows the rooms entered in the admin instead.

> **Tip:** Room names, short names, photos and descriptions are all changed in Cloudbeds, not in the admin.

## Related
- [Rooms and the Accommodation section](hostels/rooms-and-accommodation)
- [How events show on the website](events/how-events-show-on-the-website)
