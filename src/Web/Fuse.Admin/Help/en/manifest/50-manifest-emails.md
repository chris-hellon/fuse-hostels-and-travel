---
title: Manifest emails to hostels
summary: How each departure's manifest is emailed to the hostels in its location one hour before it leaves.
order: 50
minutes: 3
---
Before each tour leaves, Fuse emails its guest list to the hostels in the tour's location. Nobody has to send it: it happens by itself every day.

## How it works
- At midnight (Vietnam time), Fuse looks at every departure today and plans its email for 1 hour before it leaves.
- At that time, it sends one email to each hostel in each of the tour's locations, if the departure has any guests.
- The email goes to the hostel's **Email address** (on the hostel's **Details** step). A hostel with no email address gets nothing.
- The subject is "Today's Tour Manifests for" the tour's name and its time. The email says how many guests there are, how many have paid and how many have yet to pay.
- The manifest spreadsheet is attached, with the same columns as [the manifest export](manifest/export-the-manifest). It has paid and unpaid guests, but not refunded ones.

## When no email is sent
- The departure has no guests when it's time to send.
- None of the hostels in its locations have an email address.
- The departure leaves before 01:00, so there's no time to send it an hour before.
- The departure was added after midnight.

## Good to know
- The email is sent once. A guest booked after it's sent isn't in it. Tell the hostel, or send them an [export](manifest/export-the-manifest).
- The hostels a tour's manifest goes to come from the tour's **Location** (its **Basic Information** step) and each hostel's **Location**.
- Suppliers don't get the manifest email. They get their own emails about bookings: see [supplier emails](suppliers/supplier-emails).

> **Warning:** The attachment has guests' passport numbers and dates of birth, and goes to whatever address is in the hostel's **Email address**. Keep those addresses right.

## Related
- [Export the manifest](manifest/export-the-manifest)
- [Hostels](/admin/management/properties)
- [Tours](/admin/management/tours)
