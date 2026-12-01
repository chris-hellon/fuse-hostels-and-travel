# Hostel and tours in one booking — step 1: the basket (design)

Branch: `feature/hostel-and-tours-booking`. Website only (Fuse.Site); the admin is not touched.

## Why

The owner wants one booking flow: a guest lands on the website and books a stay and tours in one go, instead of
being sent off to Cloudbeds for the bed and coming back for tours. A previous attempt (legacy .NET 8,
`CreateReservationRequest`) died at `postReservation`, most likely because it sent a Stripe id as Cloudbeds'
`cardToken`. The eventual fix is: take one payment in Fuse's Stripe, create the Cloudbeds reservation without a card,
then record the payment against it in Cloudbeds. **That is a later step.**

This step is only the flow that **builds the basket up to the checkout page**: pick dates, see rooms and rates, add
beds or rooms, add tours, see it all together, get to checkout.

## Goals

- The hostel page becomes the place to book a stay: dates, every room type with every rate Cloudbeds' own booking
  page offers, add beds or rooms, and the tours departing during the stay, all in one place, with a sticky booking
  summary on the right (a bottom bar on phones).
- The basket holds a stay alongside tour departures. The basket page and the checkout page show both, priced by the
  server.
- Behaves like Cloudbeds' booking engine (hotels.cloudbeds.com/reservation/nAuZCf): each rate as its own row with its
  public name, a "% OFF" tag and the normal price crossed out; beds (dorms) or rooms (private) chosen with a stepper up
  to what's left.

## Non-goals (this step)

- No payment for a stay and no Cloudbeds reservation. With a stay in the basket, checkout shows everything but **Pay is
  switched off** with a note ("Booking a stay online is coming soon"). Tours-only baskets check out exactly as today.
- No admin screens. No rate policy text or offer images (Cloudbeds doesn't expose them; see below).
- No guest-price unlocking (e.g. paddleboarding's "FUSE GUEST SUP" price for hostel guests) — noted for later.

## Anti-goals

- Never take money for a bed Cloudbeds doesn't know about.
- Never show a rate or price the guest couldn't get on Cloudbeds' own booking page.
- Don't break the tours-only flow or the current hostel page for hostels without a Cloudbeds connection.

## What exists (built on)

- `ICloudbedsClient.ListAvailableRoomTypesAsync` (`getAvailableRoomTypes`, v1.1, read only) already powers "Stay the
  night" and the hostel page's room cards (`SiteStays`, `SiteRooms`, `RoomCards.razor`). It returns **each room type
  once per rate**, with `ratePlanNamePublic` ("default" = the standard rate), `roomRate` (**whole-stay** total per
  bed/room), `roomRateID`, `roomsAvailable`, photos and description. Today we keep only the cheapest rate.
- It returns only the rates the booking engine offers (Old Town also has "Book Direct & Save 15%" and "Stay More, Save
  15%" in `getRatePlans`, which the booking page doesn't show). **Use `getAvailableRoomTypes` as the source of rates**,
  so we match the booking page automatically.
- `getRatePlans` (`detailedRates=true`) gives a derived rate's `derivedType`/`derivedValue` (percentage, −15), its
  `baseRate` and per-night prices. Not needed if the % is computed from the standard rate of the same room type
  (`100 − rate/standard × 100`), which is what the booking page shows. Builder's call whether to call it at all.
- Rate policy text and the offer image (the "Boozy at Fusey" picture) are **not** in the API. Show name, % tag and the
  crossed-out price only.
- The basket (`Fuse.Site/Components/Booking/Basket.cs`) lives in localStorage, holds `BasketItem` tour departures, and
  is re-priced on the server by `QuoteBasket` (`site/basket/quote`) — never trusting browser prices.
- `BookingItem` already has hostel fields (PropertyId, CloudbedsReservationId, Rooms) for the later step; nothing in the
  database changes now.
- Hostel page today (`Pages/Hostels/Hostel.razor`): hero slider → jump links → About + video → Book Now strip (hostel,
  dates) → ACCOMMODATION room cards (dialog per room) → "{Location} EXPERIENCES" tour cards → Getting to … → footer.
- Site:HostelBooking setting: `Redirect` (default, Cloudbeds' page) or `Embed`.

## Approaches considered

1. **Book from the hostel page (picked).** The hostel page gets a booking block: dates, rooms with rates, tours during
   the stay, sticky summary. Reuses the live Cloudbeds prices, the room dialog (as "View details & photos") and the
   basket. Chosen by the owner, with the explicit ask that it behave like Cloudbeds (rates, offers).
2. A separate "book a stay" page per hostel, Cloudbeds-engine style. Rejected: duplicates the room dialog and adds a
   page to maintain.
3. Keep Cloudbeds' embedded engine and add tours around it. Rejected: the stay and tours can't share one basket or
   checkout.

## The design (as decided)

### Hostel page layout

Under the hero, a booking block (mock-up: approved by the owner on 2026-11-30):

```
[ FRI 18 DEC → WED 23 DEC · 5 NIGHTS ]                    [ CHANGE DATES ]
┌──────────────────────────────────────┬────────────────────┐
│ ROOMS  (prices from Cloudbeds)       │ YOUR BOOKING       │
│ [photo] 6 BED EN-SUITE DORM          │ Old Town · 18→23   │
│   Dorm · a bed · 45 beds left        │ STAY               │
│   one-line description · View details│  2 × 6 Bed Dorm    │
│   EXCLUSIVE: 15% OFF [15% OFF]       │  Exclusive… $102   │
│        $12.00 → $10.20 a bed a night │ TOURS              │
│                         [ − 2 + ]    │  Food tour Sat 19  │
│   Standard rate  $12.00       [ADD]  │  16:00 · 2  $42    │
│ … (sold out types greyed, at end)    │ Total     $144.00  │
│ TOURS DURING YOUR STAY               │ You save $18.00    │
│ [photo] HOI AN BICYCLE TOUR          │ [GO TO CHECKOUT]   │
│   [Fri 18][Sat 19][Sun 20]…  $35 [ADD]└────────────────────┘
└──────────────────────────────────────┘
```

- **Dates:** the block's date bar, defaulting to the dates the guest arrived with (`?checkin=&checkout=` or the Book
  Now strip), else tonight → tomorrow. "Change dates" opens the site's existing date range picker. Changing dates
  re-prices rooms and re-lists tours; if the basket already holds a stay at other dates, the guest is asked whether to
  replace it.
- **Rooms:** one card per Cloudbeds room type: photo, name, "Dorm · a bed" or "Private · sleeps N", beds/rooms left
  (red "Only N left" at ≤ 5), one-line description, "View details & photos" (opens today's room dialog for photos and
  the full description). Under it, one row per rate the booking engine offers, cheapest first: public name ("Standard
  rate" for `default`), "N% OFF" tag on a discounted rate, the standard price crossed out, the price a bed (dorm) or a
  room (private) **a night** (whole-stay rate ÷ nights), and ADD → a − / + stepper up to what's left. **Stock is shared across a room type's rates** (Cloudbeds lists the
  same `roomsAvailable` on every rate of a type, and its own page shows the same "Max" on each): the steppers of one
  type's rates share one cap, and the server checks the type's total quantity, not each rate's (my call after review).
- **Best rate first, others behind "View offers"** (owner, 2026-11-30, as Cloudbeds' page does): each room shows its
  cheapest rate; a "View offers" bar opens the other rates and "Hide offers" closes them. A room with one rate has no
  bar.
- **Private rooms are priced per room**, not per person. Checked on Old Town through the API on 2026-11-30: Suite
  Double/Twin $120 (12–14 Jan) and Deluxe Double $140 (9–11 Mar) cost the same for 1 or 2 adults; `maxGuests` = 2.
  So rates are asked at one adult, as today. A private room line still carries a guests count (1..`maxGuests`,
  default the max) because the later reservation step needs adults per room, and it sets the tours' starting guest
  count; it never changes the price. Dorm lines: guests = beds.
- **Sold out** room types (none left for the dates) stay in the list at the end, greyed out, "Sold out for your dates",
  no rates or buttons.
- **Tours during your stay:** tours that pick up at this hostel (via TourPickupLocations), published to the site, with
  web-published prices and departures from check-in day up to the day before check-out. Each tour: photo, name, a tile
  per departure (day, date, time; several departures on one day may be grouped — builder's call), the "from" price a
  person, ADD → − / + guests. The guest count starts at the number of beds/rooms' guests in the stay (or 1).
  "Tour details" links to the tour page. **Three tours show; "View more tours" shows the rest** (owner, 2026-11-30),
  in the order the site's Tours page uses (my call). A tour already in the basket always shows.
- **Summary (desktop, sticky right):** "YOUR BOOKING", hostel and dates, STAY lines (qty × room type, rate name,
  nights, guests for a private room, total), TOURS lines (tour, day, time, guests, total) each with ✕, Total, "You save $X booking direct" when a
  discounted rate is in it, GO TO CHECKOUT (to `/basket` or straight to `/checkout` — builder's call, keep one).
  Empty: "Add a room or a tour to start your booking." The summary shows the **whole basket**, including tours added
  earlier from other tour pages.
- **Phone:** the summary becomes a fixed bottom bar ("2 items · $144.00 · VIEW BOOKING") that opens the summary as a
  sheet.
- **Whole page, top to bottom** (full-page mock-up approved 2026-11-30): hero with jump links (BOOK, ABOUT, FACILITIES,
  WHAT'S ON, GETTING TO …) → booking block → About (text and video) → Facilities & Amenities → What's On → Getting to …
  → footer. **Booking first** (owner, after seeing it built, 2026-11-30; first picked About first). The Book Now strip goes (the date bar replaces it).
- The block replaces the ACCOMMODATION cards and the EXPERIENCES tour cards; Getting to … moves below it. The jump links
  update to match.
- **Hostels without a Cloudbeds connection** (no API key) keep today's page.
- **The whole block is gated by Site:HostelBooking = Basket** (a new value; my call after review). With Redirect or
  Embed (production and staging are Embed today) the hostel page stays exactly as it is, so merging the branch changes
  nothing live and no guest can build a stay they can't pay for.

### Basket

- A new basket item kind, a **stay**: hostel id/slug/name, check-in, check-out, and one or more room lines (room type
  id, room type name, private or dorm, rate id, rate name, quantity, unit price for the stay as shown, standard price
  for show). One stay per basket (one hostel, one set of dates); adding rooms at other dates or another hostel asks to
  replace it.
- Tour items unchanged. Stored in the same localStorage basket; an older stored basket without stays must still load.
- Basket page and checkout list the stay first, then tours, with one total.

### Server pricing

- `QuoteBasket` (or a sibling query the basket and checkout both call) prices the stay from Cloudbeds
  `getAvailableRoomTypes` for its dates: each room line must still exist at that rate with enough left, else a problem
  on that line ("Only 2 beds left at this rate", "No longer available"). Browser prices are never trusted.
- Cache Cloudbeds answers briefly (as `ListSiteStays` does, 15 minutes keyed by hostel and dates), and fail soft: if
  Cloudbeds doesn't answer, the stay shows a problem rather than a wrong price.

### Checkout

- Shows the stay and the tours, priced by the server. With a stay in the basket, **Pay is disabled** with a short note;
  nothing is saved and no Stripe session is made. Tours-only baskets are unchanged.

### Other entry points

- Under Basket, the room dialog ("View details & photos") has no book-on-Cloudbeds button, and the Google Ads
  `HostelBookingConversion` tag doesn't fire for stays in this step; it moves to the paid stay in the payment step
  (my call after review). Redirect/Embed keep the tag where it is today.
- The Book Now forms elsewhere and "Stay the night" on the events pages go to the hostel page's booking block with the
  dates filled in (instead of Cloudbeds), **only when Site:HostelBooking = Basket** (a new value). Redirect and Embed
  keep working as today, so the branch can merge without changing the live site.

- **Only Hoi An Old Town is a real hostel.** Beachside's Cloudbeds key is refused (HTTP 401) and the "Test" rows have
  none; both keep today's page whatever the setting (Cloudbeds not answering = today's page).

## Constraints

- Cloudbeds: read only in this step. Real hostel data, no sandbox; never call `postReservation`/`postPayment`.
- Prices are in the hostel's Cloudbeds currency (USD for Old Town); tours are USD. If a hostel's currency isn't USD,
  don't mix it into one total (show a problem) — builder to check every published hostel's currency.
- Rebuild conventions: reuse shared components, minimal code; square corners and the site's pink offset shadows;
  "Location" not "Destination" outside the domain; no AuditTrails; no commits unless the owner asks.
- Tests: the existing integration test project (Fuse.Web.Tests) with the fake Cloudbeds client.

## Left to the builder

- Exact component split (e.g. `StayBooking.razor`, `RoomRates.razor`, `StaySummary.razor`) and contract names.
- Whether GO TO CHECKOUT goes to `/basket` or `/checkout`.
- Grouping several departures on one day into one tile.
- Whether to call `getRatePlans` at all (the % can be derived from the standard rate).
- Mobile sheet details.
