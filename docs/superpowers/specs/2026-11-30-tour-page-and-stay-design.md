# Tour page: more of what we know, and adding a stay (design)

Branch: `feature/hostel-and-tours-booking`. Website only. Follows `2026-11-30-hostel-and-tours-booking-design.md` (the
basket's stay, `GetSiteStayOptions`, `StayRooms`).

## Why

The tour page shows only the photo, heading, description and the booking card, though we hold much more about each
tour. And a guest booking a tour should be able to add a bed at the hostel there in the same booking, without leaving
the page. Mock-up approved by the owner on 2026-11-30 (Bamboo Boats & Cooking Class).

## What the page gains (each shown only when the tour has it)

- **Category tag** above the title ("HOI AN TOURS").
- **What's included**: a ✓ list in two columns, from `WhatsIncluded` (its list items; plain text lines if it has none).
  Shown even when the description already lists them (owner).
- **Know before you go**: duration, group size ("Up to N"; hidden when 0 or ≥ 999, which means no limit), pick-up
  (one, or "N pick-up points"), then the meeting point & what to know (`BookingConfirmationEmailDetails`, HTML) and the
  tour's phone.
- **Photo gallery** when the tour has more than one photo (`TourImages`), in the site's lightbox.
- **More information**, collapsed, when filled: what's not included, additional information, important information,
  cancellation policy, terms.
- **More {location} tours**: three other published tours in the same location (else the same category), as cards with
  photo, name, short description and "From $X · View tour".

## Staying in {location}? (with `Site:HostelBooking = Basket` only)

- Under the booking card, inside its sticky column, for a tour whose location has a hostel connected to Cloudbeds (Old
  Town today). Several hostels: a choice between them in the card.
- **Dates**: the night before the departure picked to the day after it (owner). Before a departure is picked: the next
  departure's dates, with "Pick a tour date to match your stay" under them. "Change" opens the site's date picker.
- **Choose a room** opens a pop-up with the stay's rooms exactly as the hostel page lists them (`StayRooms`: best rate
  first, more rates behind a link, unavailable rooms behind a button, Add then − / +, shared bed limit) and Done.
- **Once the basket has a stay** (added here or anywhere): the card becomes one line, "Your stay: 2 × 6 Bed Dorm,
  17–19 Dec · Change", and Change opens the same pop-up at the stay's dates. Adding at other dates asks before
  replacing it, as on the hostel page.
- From price on the card ("dorms from $7.23 a night") is the cheapest open rate a night for those dates; hidden when
  Cloudbeds doesn't answer.

## Non-goals

No payment for stays (step 2), no admin changes, no change to how a tour itself is booked.

## Approaches

1. **Extend the tour page and reuse the stay pieces (picked)**: more fields on `GetSiteTour`, a related-tours list,
   and a `StayAddCard` that hosts `StayRooms` in a `FuseModal`. Reuses the hostel page's room list and basket logic.
2. A link "Add a stay" to the hostel page with the dates filled in. Rejected: the guest leaves the tour page, which the
   owner wants to avoid (same reason tour details open in place on the hostel page).

## Left to the builder

Component split; how `StayBooking`'s replace-and-add logic is shared with the card (extract it rather than copy);
gallery reuse (`GalleryLightbox`).
