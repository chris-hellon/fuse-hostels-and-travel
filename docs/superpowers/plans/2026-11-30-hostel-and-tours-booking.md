# Hostel and Tours Booking — Step 1 (Basket) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** On the hostel page (behind `Site:HostelBooking = Basket`), let a guest pick dates, add beds/rooms at any Cloudbeds rate and tours departing during the stay into one basket, and reach checkout with everything priced by the server, with Pay off for stays.

**Architecture:** Two new public site queries price a stay (`GetSiteStayOptions`) and list the tours for it (`ListSiteStayTours`) from Cloudbeds' `getAvailableRoomTypes` (read only, cached 15 min). The browser basket gains one optional stay; `QuoteBasket` re-prices it. The hostel page renders a new booking block (rooms, tours, sticky summary) under About when the setting is `Basket`; otherwise it stays as it is.

**Tech Stack:** .NET 10, Blazor (Fuse.Site, Auto/WASM), Mediator contracts over HTTP (`IApi.Send`), EF Core, xunit v3 + Shouldly integration tests (`tests/Fuse.Web.Tests`, `FakeCloudbeds`).

**Spec:** `docs/superpowers/specs/2026-11-30-hostel-and-tours-booking-design.md`

## Global Constraints

- Cloudbeds is read only: never call `postReservation` / `postPayment`. No payment and no saved booking for a stay.
- Everything new on the hostel page is gated by `Site:HostelBooking = Basket`; `Redirect` and `Embed` (production and staging are `Embed`) keep today's page and hand-offs.
- Rates come from `getAvailableRoomTypes` only (what Cloudbeds' booking page offers); `default` shows as "Standard rate".
- Prices shown a night = whole-stay `roomRate` ÷ nights; dorms "a bed a night", private "a room a night". % off = `round(100 − rate / standard × 100)` against the same room type's standard rate.
- Stock is shared across a room type's rates: one cap per room type (`roomsAvailable`), not per rate.
- Private rooms are priced per room (rates asked at 1 adult, as today); a private line carries guests 1..`maxGuests` (default the max) for the later step only.
- One stay per basket (one hostel, one set of dates).
- Only USD hostels can join the basket total; any other currency → the stay is not offered (problem "Booking this hostel online isn't available yet.").
- Rebuild conventions: reuse shared components, square corners, the site's pink offset shadows (`#eacfff`), "Location" not "Destination" outside the domain, no AuditTrails.
- **No commits.** The owner commits; leave every change in the working tree on branch `feature/hostel-and-tours-booking`.
- Build and test on the scratch copy, never the owner's running server or ports 7142/5104:
  `rsync -a --delete --exclude bin --exclude obj --exclude .git "/Users/chrishellon/Work/NET Core 10/Fuse/" "$S/fuse-build/" && cd "$S/fuse-build" && dotnet build Fuse.slnx -v q`
  then `dotnet test --project tests/Fuse.Web.Tests --no-build -- --filter-method "*<Class>*"` ($S = the session scratchpad).

## Review Focus

1. **Dates changed while a stay is in the basket** → the guest is asked before the old stay is replaced; tours stay. (Task 6 confirm; Task 4 test that a stay quote for new dates ignores the old one.)
2. **Cloudbeds down or slow** → rooms show "Prices aren't available right now" and no ADD; the basket's stay line shows a problem, never a stale or zero price. (Task 2 and Task 4 tests with `cb-down`.)
3. **The same room type at two rates** → their beds together never exceed what's left. (Task 4 test: 30 + 20 of a type with 45 left → problem.)
4. **A basket stored before this change** (no `Stay` field) → loads with its tours. (Task 5: the `Stored` record's new field is optional; checked by loading an old JSON in the browser.)
5. **Check-out before or equal to check-in, past dates, or more than `ListSiteStays.MaxNights` nights** → no rooms offered, a plain message. (Task 2 test.)

---

### Task 1: Cloudbeds rates carry their id, public name and max guests

**Files:**
- Modify: `src/Fuse.Application/Common/Cloudbeds/ICloudbedsClient.cs` (record `CloudbedsRoomType`, line ~43)
- Modify: `src/Fuse.Infrastructure/Cloudbeds/CloudbedsClient.cs:166-185` and `AvailableRoom` (~line 239)
- Test: `tests/Fuse.Web.Tests/CloudbedsClientTests.cs`

**Interfaces:**
- Produces: `public sealed record CloudbedsRoomType(string Name, bool Private, decimal Rate, int Available, string? Id = null, string? RateId = null, string? RateName = null, int MaxGuests = 1);`
  `RateName` = `ratePlanNamePublic` trimmed, `null` for `"default"` or blank. `RateId` = `roomRateID` as string. `MaxGuests` = `maxGuests` (string or number), min 1.

- [ ] **Step 1: Write the failing test** `Available_room_types_carry_each_rates_id_name_and_max_guests` — a stand-in handler answers `getAvailableRoomTypes` with two entries for room type 494844: `{roomRateID:1487298, ratePlanNamePublic:"default", roomRate:60, roomsAvailable:45, maxGuests:"1"}` and `{roomRateID:2240130, ratePlanNamePublic:"EXCLUSIVE: 15% OFF – BOOK DIRECT", roomRate:51, roomsAvailable:45, maxGuests:"1"}`, plus a private `{roomTypeID:9, roomTypeName:"Deluxe Double Room", isPrivate:true, roomRateID:7, ratePlanNamePublic:"default", roomRate:300, roomsAvailable:2, maxGuests:"2"}`. Assert:
  ```csharp
  free.RoomTypes.Select(r => (r.Id, r.RateId, r.RateName, r.Rate, r.MaxGuests)).ShouldBe([
      ("494844", "1487298", (string?)null, 60m, 1), ("494844", "2240130", "EXCLUSIVE: 15% OFF – BOOK DIRECT", 51m, 1), ("9", "7", null, 300m, 2)]);
  ```
- [ ] **Step 2: Run, expect FAIL** (no `RateId`): `dotnet test ... --filter-method "*Available_room_types_carry*"`.
- [ ] **Step 3: Implement.** Add `roomRateID` (LooseString), `ratePlanNamePublic`, `maxGuests` (AllowReadingFromString) to `AvailableRoom`; map into the new record parameters. Existing callers keep compiling (defaults).
- [ ] **Step 4: Run, expect PASS**, plus `--filter-method "*SiteStayTests*"` still green.

### Task 2: `GetSiteStayOptions` — a hostel's rooms and rates for a stay

**Files:**
- Create: `src/Fuse.Contracts/Site/SiteStayBooking.cs`
- Create: `src/Fuse.Application/Features/Site/SiteStayBooking.cs`
- Test: `tests/Fuse.Web.Tests/SiteStayBookingTests.cs` (copy `HostelAsync` / `Fresh` helpers from `SiteStayTests.cs`; property inserted with `PublishToSite = 1`, `CloudbedsKey = 'abc123'`)

**Interfaces:**
- Consumes: Task 1's `CloudbedsRoomType`; `ICloudbedsClient.ListRoomTypesAsync` (photos, description, `MaxGuests`, `Private`) for types Cloudbeds didn't list (sold out).
- Produces (contracts, `Fuse.Contracts.Site`):
  ```csharp
  public sealed record SiteStayRate(string RateId, string Name, decimal StayPrice, decimal NightPrice, decimal? StandardNightPrice, int? PercentOff);
  public sealed record SiteStayRoomType(string RoomTypeId, string Name, bool Private, int MaxGuests, int Left, string? Description, string? Photo,
      IReadOnlyList<SiteStayRate> Rates); // Rates cheapest first; empty + Left 0 = sold out
  public sealed record SiteStayOptions(DefaultIdType HostelId, string HostelName, string HostelSlug, DateOnly CheckIn, DateOnly CheckOut, int Nights,
      IReadOnlyList<SiteStayRoomType> Rooms, string? Problem); // Problem: Cloudbeds down, not USD, bad dates
  [Get("site/hostels/{HostelId}/stay"), Public]
  public sealed record GetSiteStayOptions(DefaultIdType HostelId, DateOnly CheckIn, DateOnly CheckOut) : IQuery<SiteStayOptions>;
  ```
- Produces (application): `internal static class SiteStayPricing { public static string CacheKey(DefaultIdType hostelId, DateOnly checkIn, DateOnly checkOut); public static async Task<SiteStayOptions> LoadAsync(IAppDbContext db, ICloudbedsClient cloudbeds, IMemoryCache memory, IBusinessClock clock, ILogger logger, DefaultIdType hostelId, DateOnly checkIn, DateOnly checkOut, CancellationToken ct); }` — the handler and Task 4's quote both call it.

- [ ] **Step 1: Write the failing tests** in `SiteStayBookingTests`:
  - `A_stay_lists_each_room_type_with_every_rate_cheapest_first` — FakeCloudbeds availability: `new("6 Bed En-suite Dorm", false, 60m, 45, "494844", "r1", null)`, `new(..., 51m, 45, "494844", "r2", "EXCLUSIVE: 15% OFF – BOOK DIRECT")`; 5 nights. Assert one room type, `Left 45`, rates `[("r2","EXCLUSIVE: 15% OFF – BOOK DIRECT",51m,10.20m,12.00m,15), ("r1","Standard rate",60m,12.00m,null,null)]`.
  - `A_room_type_cloudbeds_left_out_is_sold_out_last` — `RoomTypes` has "Deluxe Double Room" (private, max 2) not in availability → last, `Left 0`, `Rates` empty, `Private true`, `MaxGuests 2`.
  - `Cloudbeds_down_gives_a_problem_and_no_rooms` — property id `cb-down` → `Rooms` empty, `Problem` "Prices aren't available right now. Please try again shortly."
  - `A_hostel_not_in_usd_isnt_offered` — availability currency `"VND"` → `Problem` "Booking this hostel online isn't available yet."
  - `Bad_dates_offer_nothing` — check-out ≤ check-in, check-in before today, and > `ListSiteStays.MaxNights` nights each → `Rooms` empty, `Problem` "Choose your check-in and check-out dates."
- [ ] **Step 2: Run, expect FAIL** (types missing).
- [ ] **Step 3: Implement** `SiteStayPricing.LoadAsync`: load the published hostel with a Cloudbeds id and key (else `NotFoundException`); validate dates (business today, `ListSiteStays.MaxNights`); cache key `site:stay:{hostelId}:{checkIn:yyyyMMdd}-{checkOut:yyyyMMdd}` for `ListSiteStaysHandler.Lifetime`, but a Cloudbeds failure for 2 minutes (as `ListSiteRoomsHandler.RetryAfter`); 10 s timeout not tied to the caller's token (as `ListSiteStaysHandler`); group availability by `Id`; `Left` = max `Available` in the group; standard = the rate with `RateName == null`; photo/description from `ListRoomTypesAsync` (via `ListSiteRoomsHandler`'s cached types when cheap, else direct), description stripped to its first `|` segment; sold-out types appended. Handler `GetSiteStayOptionsHandler` just calls it.
- [ ] **Step 4: Run, expect PASS.**

### Task 3: `ListSiteStayTours` — tours departing during the stay

**Files:**
- Modify: `src/Fuse.Contracts/Site/SiteStayBooking.cs`
- Modify: `src/Fuse.Application/Features/Site/SiteStayBooking.cs`
- Test: `tests/Fuse.Web.Tests/SiteStayBookingTests.cs`

**Interfaces:**
- Consumes: the hostel's tours exactly as `GetSiteHostelHandler` picks them (`SiteQueries.cs:228-237`: tours in the hostel's locations, else every published tour) — extract that query into `internal static IQueryable<Tour> SiteHostelTours(IAppDbContext db, DefaultIdType hostelId)` and use it in both; `SiteDeparture` (`SiteTours.cs:38`) and the same price/space rules as `ListSiteTourDepartures` (web-published prices only, not full).
- Produces:
  ```csharp
  public sealed record SiteStayTour(DefaultIdType TourId, string Name, string Slug, string? ImagePath, IReadOnlyList<SiteDeparture> Departures);
  [Get("site/hostels/{HostelId}/stay/tours"), Public]
  public sealed record ListSiteStayTours(DefaultIdType HostelId, DateOnly CheckIn, DateOnly CheckOut) : IQuery<IReadOnlyList<SiteStayTour>>;
  ```
  Departures from check-in 00:00 to the day before check-out 23:59 (business time), future only; tours with none are left out; order = the site's Tours page order (`ListSiteTours`).

- [ ] **Step 1: Write the failing test** `A_stays_tours_are_the_hostels_tours_departing_during_it` — a tour with departures on check-in day, the last night, and check-out day (`TestBookings.TourWithDepartureAsync`), linked to the hostel's location → departures = the first two only; a tour with no departure in the window is absent.
- [ ] **Step 2: Run, expect FAIL.** **Step 3: Implement.** **Step 4: Run, expect PASS**, plus `*SiteTests*` (hostel page tours unchanged).

### Task 4: The basket's stay, priced in `QuoteBasket`

**Files:**
- Modify: `src/Fuse.Contracts/Site/SiteCheckout.cs` (`QuoteBasket`, `BasketQuote`)
- Modify: `src/Fuse.Application/Features/Site/SiteCheckout.cs` (`QuoteBasketHandler`; `PlaceBookingHandler` refuses a stay)
- Test: `tests/Fuse.Web.Tests/SiteStayBookingTests.cs`

**Interfaces:**
- Consumes: `SiteStayPricing.LoadAsync` (Task 2).
- Produces:
  ```csharp
  public sealed record BasketStayRoomRequest(string RoomTypeId, string RateId, int Quantity, int Guests);
  public sealed record BasketStayRequest(DefaultIdType HostelId, DateOnly CheckIn, DateOnly CheckOut, IReadOnlyList<BasketStayRoomRequest> Rooms);
  public sealed record BasketStayRoomQuote(string RoomTypeId, string RoomTypeName, bool Private, string RateId, string RateName, int Quantity, int Guests,
      decimal UnitPrice, decimal? StandardUnitPrice, string? Problem) { public decimal Total => UnitPrice * Quantity; } // UnitPrice = whole stay a bed/room
  public sealed record BasketStayQuote(DefaultIdType HostelId, string HostelName, string HostelSlug, DateOnly CheckIn, DateOnly CheckOut, int Nights,
      IReadOnlyList<BasketStayRoomQuote> Rooms, string? Problem)
  { public decimal Total => Rooms.Where(r => r.Problem is null).Sum(r => r.Total);
    public decimal Saving => Rooms.Where(r => r.Problem is null && r.StandardUnitPrice is not null).Sum(r => (r.StandardUnitPrice!.Value - r.UnitPrice) * r.Quantity); }
  public sealed record QuoteBasket(IReadOnlyList<BasketLineRequest> Lines, DefaultIdType? StaffId = null, BasketStayRequest? Stay = null) : IQuery<BasketQuote>;
  public sealed record BasketQuote(IReadOnlyList<BasketQuoteLine> Lines, BasketStayQuote? Stay = null)
  { // Total adds Stay.Total; Bookable also requires Stay is null or (Stay.Problem is null && all rooms fine) and Lines.Count + stay rooms > 0
    public bool PaymentAvailable => Stay is null; }
  ```
  `StandardUnitPrice` = the standard rate's whole-stay price when the line's rate is discounted. Guests: dorm = `Quantity`; private clamped to 1..`MaxGuests` (default `MaxGuests`).

- [ ] **Step 1: Write the failing tests:**
  - `A_basket_stay_is_priced_by_cloudbeds_not_the_browser` — 2 beds at `r2` → `UnitPrice 51m`, `Total 102m`, `StandardUnitPrice 60m`, `Saving 18m`; `quote.Total` = tours + 102; `PaymentAvailable` false.
  - `A_room_types_rates_share_its_beds` — 30 at `r2` + 20 at `r1` with 45 left → both lines `Problem` "Only 45 beds left for these dates."; 30 + 15 → none.
  - `A_rate_gone_or_a_type_sold_out_is_a_problem_on_its_line` — unknown `RateId` → "This rate isn't available for your dates any more."; type now `Left 0` → "Sold out for your dates."
  - `A_stay_when_cloudbeds_is_down_is_a_problem_not_a_price` — `cb-down` → `Stay.Problem` set, `Stay.Total 0`, `Bookable` false.
  - `A_private_rooms_guests_are_kept_within_its_size` — Guests 5 on a max-2 room → 2; Guests 0 → 2.
  - `Checkout_refuses_a_basket_with_a_stay` — `PlaceBooking` is unchanged in shape; assert the checkout page path instead: `quote.PaymentAvailable` false (the server never receives a stay in `PlaceBooking`, so no extra guard is needed beyond the page).
- [ ] **Step 2: Run, expect FAIL.** **Step 3: Implement** in `QuoteBasketHandler` (tours as today, then the stay via `SiteStayPricing.LoadAsync`; quantity 0 lines dropped). **Step 4: Run, expect PASS**, plus `*SiteCheckoutTests*` green (old `BasketQuote(lines)` calls still compile).

### Task 5: The setting, the chrome flag, the browser basket and the hand-off

**Files:**
- Modify: `src/Fuse.Application/Features/Site/SiteQueries.cs:22-29` (`SiteOptions`), chrome handler (~line 120)
- Modify: `src/Fuse.Contracts/Site/Site.cs` (`SiteChrome`)
- Modify: `src/Web/Fuse.Web/Api/HostelBookingEndpoint.cs`
- Modify: `src/Web/Fuse.Site/Components/Booking/Basket.cs`
- Test: `tests/Fuse.Web.Tests/SiteStayBookingTests.cs` (endpoint), `SiteTests.cs` (chrome)

**Interfaces:**
- Produces: `SiteOptions.BasketHostelBooking => HostelBooking.Equals("Basket", OrdinalIgnoreCase)`; `SiteChrome.StayBooking` (bool, init) = that.
- Produces (endpoint): with Basket, `/hostel-booking/{slug}?checkin=&checkout=` → `302 /hostels/{slug}?checkin=yyyy-MM-dd&checkout=yyyy-MM-dd#book` for a hostel with a Cloudbeds key; otherwise as today. (Covers Book Now forms, "Stay the night", room cards.)
- Produces (browser, `Fuse.Site`):
  ```csharp
  public sealed record BasketStay { DefaultIdType HostelId; string HostelName; string HostelSlug; DateOnly CheckIn; DateOnly CheckOut; List<BasketStayRoom> Rooms; }
  public sealed record BasketStayRoom { string RoomTypeId; string RoomTypeName; bool Private; int MaxGuests; string RateId; string RateName; int Quantity; int Guests; decimal UnitPrice; decimal? StandardUnitPrice; }
  // Basket: public BasketStay? Stay { get; }  Task SetStayRoomAsync(BasketStay stay, BasketStayRoom room) (adds/updates by RoomTypeId+RateId, quantity 0 removes, an empty stay clears)
  //         Task ClearStayAsync();  public BasketStayRequest? StayRequest();  Count includes stay rooms; Total includes Stay.
  ```
  `Stored` gains `BasketStay? Stay = null` (an older stored basket loads unchanged).

- [ ] **Step 1: Write the failing tests:** `With_basket_booking_the_booking_link_opens_the_hostel_page_at_its_dates` (factory with `Site:HostelBooking=Basket` via `app.WithWebHostBuilder(b => b.UseSetting("Site:HostelBooking", "Basket"))`, no redirects followed) and `The_chrome_says_whether_stays_are_booked_on_the_site` (false by default).
- [ ] **Step 2: FAIL. Step 3: Implement** all four files; `ClearAsync` also clears the stay. **Step 4: PASS**, plus `*SiteStayTests*`.

### Task 6: The hostel page booking block

**Files:**
- Create: `src/Web/Fuse.Site/Components/Stay/StayBooking.razor` (date bar, loads options and tours, owns the dates)
- Create: `src/Web/Fuse.Site/Components/Stay/StayRooms.razor` (room cards, best rate + View offers, steppers, sold out)
- Create: `src/Web/Fuse.Site/Components/Stay/StayTours.razor` (three tours + View more tours, day tiles, guests stepper)
- Create: `src/Web/Fuse.Site/Components/Stay/StaySummary.razor` (sticky panel; phone bottom bar + sheet)
- Create: `src/Web/Fuse.Site/Styles/components/_stay-booking.scss` (+ `@import` in `Styles/fuse.scss`)
- Modify: `src/Web/Fuse.Site/Pages/Hostels/Hostel.razor` (with `Chrome.StayBooking` and a Cloudbeds-connected hostel: hero → About → `#book` StayBooking → Facilities → What's On → Getting to …; Book Now strip, Accommodation and Experiences removed; pills ABOUT, BOOK, FACILITIES, WHAT'S ON, GETTING TO …; else today's markup unchanged)
- Reuse: `RoomCards.razor`'s dialog for "View details & photos" (extract its dialog into `RoomDetailsDialog.razor` if needed, no Book button under Basket); the site's date range picker from `BookNowForm.razor`; `Money.Usd`; `CdnImages.Sized`.

**Interfaces:**
- Consumes: `GetSiteStayOptions`, `ListSiteStayTours` (Tasks 2-3), `Basket.Stay` / `SetStayRoomAsync` / `AddAsync` / `RemoveAsync` (Task 5 + existing), `QuoteBasket(..., Stay: Basket.StayRequest())` for the summary total.
- Copy (exact): date bar "{ddd d MMM} → {ddd d MMM}", "{N} NIGHTS", "CHANGE DATES"; headings "ROOMS" ("Prices from Cloudbeds for your dates") and "TOURS DURING YOUR STAY" ("Departures between {d} and {d MMM}"); "Dorm · a bed · {N} beds left" / "Private · sleeps {N} · {N} rooms left"; "Only {N} left" in red at ≤ 5; "View details & photos"; "VIEW OFFERS ({N} MORE)" / "HIDE OFFERS"; "{N}% OFF"; "a bed a night" / "a room a night"; "Sold out for your dates"; "VIEW MORE TOURS ({N})" / "SHOW FEWER TOURS"; "Tour details"; "a person"; "YOUR BOOKING", "STAY", "TOURS", "Total", "You save {$} booking direct", "GO TO CHECKOUT" (→ `/checkout`), empty "Add a room or a tour to start your booking."; phone bar "{N} item(s) · {$} · VIEW BOOKING".
- Behaviour: dates from `?checkin=&checkout=` else tonight → tomorrow; changing dates with a stay in the basket at other dates → confirm "Replace your stay for {old dates}?" ("Replace" / "Keep it") before clearing it; a different hostel's stay → same confirm. A room type in the basket keeps its offers open. Tour guests start at the stay's guests (sum of `Guests`), else 1; a tour in the basket always shows. Cloudbeds problem → its message in place of the rooms.

- [ ] **Step 1: Build** (scratch copy) with no warnings from the new files.
- [ ] **Step 2: Verify in the browser** on the test server (preview `fuse-rebuild-test`, port 5199, `Site__HostelBooking=Basket` added to `scratchpad/run-fuse.sh`): `/hostels/hoi-an-old-town?checkin=2026-12-18&checkout=2026-12-23` shows About then the block; add 2 beds at the Book Direct rate (summary $102.00, saves $18.00), add a tour, View offers / View more tours toggle, sold-out room greyed, change dates prompts, 390 px width shows the bottom bar; `/hostels/hoi-an-beachside` is today's page. No console errors.
- [ ] **Step 3: Verify the other modes:** without the setting, Old Town's page is today's page (Book Now strip, Accommodation, Experiences).

### Task 7: Basket page and checkout show the stay; Pay off

**Files:**
- Modify: `src/Web/Fuse.Site/Pages/Basket/BasketPage.razor`, `src/Web/Fuse.Site/Pages/Checkout/Checkout.razor`
- Create: `src/Web/Fuse.Site/Components/Booking/StayLines.razor` (the stay's rooms like `BasketLines`: photo-less, hostel and dates heading, rate name, nights, quantity × price, problem, remove on the basket page)

**Interfaces:**
- Consumes: `QuoteBasket(..., Stay: Basket.StayRequest())`, `BasketQuote.Stay` / `PaymentAvailable` (Task 4).
- Copy (exact): with a stay, the checkout's pay button is disabled and above it: "Booking a stay online is coming soon. Your basket is saved — you can book the beds with us directly in the meantime." with a "Contact us" link to `/contact`. Tours-only baskets unchanged.

- [ ] **Step 1: Build.** **Step 2: Verify in the browser:** basket and checkout list STAY then TOURS with the server's prices and one total; Pay disabled with the note; removing the stay re-enables Pay for tours; a tours-only checkout still reaches Stripe's test page link creation step unchanged (stop before paying).
- [ ] **Step 3: Full test run** on the scratch copy: `dotnet test --project tests/Fuse.Web.Tests --no-build` → all pass.
