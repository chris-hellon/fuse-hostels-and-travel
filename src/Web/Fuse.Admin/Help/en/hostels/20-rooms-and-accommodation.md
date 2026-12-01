---
title: Rooms and the Accommodation section
summary: How the hostel page's Accommodation section takes room types, photos and prices from Cloudbeds, and when the admin's rooms are used instead.
order: 20
minutes: 4
release: 2026-12
---
The **ACCOMMODATION** section on a hostel's website page now comes from the hostel's Cloudbeds account: its room types, their photos and their live prices. The rooms you add in the admin are only a backup, shown when Cloudbeds doesn't answer.

## How the website builds the room cards
- The website asks Cloudbeds for the hostel's room types and shows one card for each Cloudbeds **short name**. For example, every room type with the short name `D` goes on one "Dorms" card.
- A room type with a short name of its own gets its own card. Dorms come first, then private rooms.
- Each card's photo is the photo of the biggest room type on it (the one most guests stay in).
- The room's text and bullet points come from the room type's description in Cloudbeds. Text split with `|` becomes bullet points.
- Prices are for the dates chosen in the page's **Book Now** banner (tonight, until a guest picks dates). A card shows **FROM** and the lowest price, or **FULL** if nothing is free.
- Guests open a card to see each room type, its photos and **Book this room**.

> **Tip:** To change how rooms are grouped on the website, change the room types' short names in Cloudbeds, not here.
> **Tip:** The website keeps Cloudbeds' room types for up to an hour, so changes made in Cloudbeds can take that long to show.

## When the admin's rooms show instead
The admin's rooms show if the hostel has no Cloudbeds property id or API key, or if Cloudbeds doesn't answer. The website then asks Cloudbeds again a couple of minutes later.

## Add or edit a backup room
The **Rooms** step only shows for a hostel without a Cloudbeds property id. A hostel on Cloudbeds takes its rooms from Cloudbeds, so its rooms aren't edited here (any rooms already saved stay as the backup).

1. Go to **Management › Properties** and edit the hostel.
2. Go to the **Rooms** step and click **Add room**, or click the pencil on a room to edit it.
  ![The Add room dialog, with a name, an image and the description sections.](hostels-room-dialog.png)
3. Enter a **Name** (e.g. 8-bed dorm). Each room's name must be different.
4. Add an **Image** if you have one (optional), a **Short description** and a **Full description** (required).
5. Click **Add room** (or **Done**). The room shows in the list with a **New** label.
6. Finish the wizard and click **Save**. Rooms are only saved when you save the hostel.

> **Warning:** Deleting a room from the list removes it when you save the hostel.

## Related
- [Cloudbeds details](hostels/cloudbeds-details)
- [Add or edit a hostel](hostels/add-or-edit-a-hostel)
