---
title: Create or edit a tour
summary: Add a new tour, or change an existing one, step by step in the tour wizard.
order: 10
permission: Create Tours
minutes: 10
routes: /admin/management/tours
---
Every tour is made and changed in one wizard with seven steps. Nothing is saved until you click **Save** on the last step, so you can move between the steps freely.

## Before you start
- The tour's locations must already exist (see [Locations](tours/locations)).
- Its pick up locations are your hostels, from **Management › Properties**.
- If the tour has a category, create it first (see [Tour categories](tours/tour-categories)).

## Steps
1. Go to **Management › Tours › Tours** and click **Create**. To change a tour, open the `⋮` menu on its row and choose **Edit**.
  ![The Tours list, with the Create button and each tour's menu.](tours-list.png)
2. On **Basic Information**, fill in the **Name**, choose one or more **Location** and **Pick Up Location(s)**, and enter at least one of **Day Duration**, **Night Duration** or **Hour Duration**. **Minimum Capacity** is required.
  ![The Basic Information step of a new tour.](tours-wizard-basic.png)
3. On **Content**, click each section on the left (**Short description**, **Full description**, **What's included**, **What's not included**) and type its text. None of them is required.
4. On **Pricing**, add at least one price. See [Tour prices and commission](tours/tour-prices-and-commission).
5. On **Dates**, add the departures. See [Add and remove tour dates](tours/tour-dates).
6. On **Booking**, choose the supplier and the waiver and QR code settings. See [Tour booking settings](tours/tour-booking-settings).
7. On **SEO**, fill in the page title, headings, URL slug, meta keywords and meta description for the tour's page on the website.
8. On **Images**, choose a **Banner image** and add **Slideshow** images. Use the arrows under each slideshow image to change the order.
  ![The Images step, with a banner and three slideshow images.](tours-wizard-images.png)
9. Click **Save**. You'll see "Tour created." or "Tour saved.".

## Good to know
- **Maximum Capacity** is the number of spaces on each new departure. Leave it empty for unlimited spaces.
- If you change **Maximum Capacity** on an existing tour, the spaces left on every upcoming date go up or down by the same amount when you save.
- Tour names must be unique. You'll be told if another tour already has the name.
- Images upload as soon as you choose them (JPG, PNG, WebP or AVIF, up to 2 MB each), but they're only added to the tour when you save.
- You can click a step's name at the top of the wizard to go back to it.

> **Tip:** The **Publish to website** switch on Basic Information decides whether guests can find the tour on the website. You can build the tour with it off and turn it on later.
> **Warning:** If you close the wizard with **Cancel** or the `✕`, you're asked before your changes are thrown away. Nothing you did in the wizard is kept.

## Related
- [Tour prices and commission](tours/tour-prices-and-commission)
- [Add and remove tour dates](tours/tour-dates)
- [Publish, hide or delete a tour](tours/publish-hide-or-delete-a-tour)
