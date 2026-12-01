---
title: Create or edit a tour
summary: Add a new tour, or change an existing one, step by step in the tour wizard.
order: 10
permission: Create Tours
minutes: 10
routes: /admin/management/tours
---
Every tour is made and changed in one wizard with eight steps. Nothing is saved until you click **Save** on the last step, so you can move between the steps freely.

## Before you start
- The tour's locations must already exist (see [Locations](tours/locations)).
- Its pick up locations are your hostels, from **Management › Properties**.
- If the tour has a category, create it first (see [Tour categories](tours/tour-categories)).

## Steps
1. Go to **Management › Tours › Tours** and click **Create**. To change a tour, open the `⋮` menu on its row and choose **Edit**.
  ![The Tours list, with the Create button and each tour's menu.](tours-list.png)
2. On **Basic Information**, fill in the **Name**, choose one or more **Location** and **Pick Up Location(s)**, and enter at least one of **Day Duration**, **Night Duration** or **Hour Duration**. **Minimum Capacity** is required.
  ![The Basic Information step of a new tour.](tours-wizard-basic.png)
3. On **Content**, click each section on the left (**Short description**, **Full description**, **What's included**, **What's not included**, **Know before you go**) and type its text. None of them is required. Each section's hint says where its text shows.
  - **Know before you go** is what to wear or bring and anything else guests should know. It's on the tour page.
  - **Meeting point** is where guests meet. It's the pick up hostel's address unless you turn off **Meet at the pick up hostel** and type the tour's own.
4. On **Itinerary**, add the tour's day-by-day plan if it has one. See [Tour itineraries](tours/tour-itineraries).
5. On **Pricing**, add at least one price. See [Tour prices and commission](tours/tour-prices-and-commission).
6. On **Dates**, add the departures. See [Add and remove tour dates](tours/tour-dates).
7. On **Booking**, choose the supplier, the waiver and QR code settings, the confirmation email's text and the cancellation policy. See [Tour booking settings](tours/tour-booking-settings).
8. On **SEO**, fill in the page title, headings, URL slug, meta keywords and meta description for the tour's page on the website.
9. On **Images**, choose a **Banner image** and add **Slideshow** images. Use the arrows under each slideshow image to change the order.
  ![The Images step, with a banner and three slideshow images.](tours-wizard-images.png)
10. Click **Save**. You'll see "Tour created." or "Tour saved.".

## How the tour page shows it
- The **Full description** is the story at the top. Keep it to the story: the plan goes in **Itinerary**, the list in **What's included**, and the duration and times are already shown in the tour's facts and **Know before you go**.
- The **Itinerary** shows under the description as numbered steps. A tour with more than one itinerary gets a button for each.
- **Know before you go** has the essentials (duration, group size, pick up, **Meeting point** with a map link for hostel addresses, the phone number), your **Know before you go** text, then folds for what's not included, additional information, the cancellation policy and, only for a tour needing a waiver, its waiver terms.
- The **Booking confirmation email** text is never on the website. It's only in the guest's email.
- The guest's order confirmation page shows the same meeting point, know before you go, what's included and cancellation policy for each tour they booked.

## Good to know
- **Maximum Capacity** is the number of spaces on each new departure. Leave it empty for unlimited spaces.
- If you change **Maximum Capacity** on an existing tour, the spaces left on every upcoming date go up or down by the same amount when you save.
- Tour names must be unique. You'll be told if another tour already has the name.
- Images upload as soon as you choose them (JPG, PNG, WebP or AVIF, up to 2 MB each), but they're only added to the tour when you save.
- You can click a step's name at the top of the wizard to go back to it.
- Put each piece of text in its own section: the cancellation policy in **Cancellation policy**, the meeting point in **Meeting point**, the plan in **Itinerary**, rather than in the full description.

> **Tip:** The **Publish to website** switch on Basic Information decides whether guests can find the tour on the website. You can build the tour with it off and turn it on later.
> **Warning:** If you close the wizard with **Cancel** or the `✕`, you're asked before your changes are thrown away. Nothing you did in the wizard is kept.

## Related
- [Tour itineraries](tours/tour-itineraries)
- [Tour prices and commission](tours/tour-prices-and-commission)
- [Add and remove tour dates](tours/tour-dates)
- [Publish, hide or delete a tour](tours/publish-hide-or-delete-a-tour)
