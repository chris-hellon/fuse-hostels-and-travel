---
title: Roles and permissions
summary: Create roles and choose their permissions, and what each kind of permission allows.
order: 50
minutes: 5
routes: /admin/permissions
---
A role is a set of permissions, such as "Tour Manager". You give people roles, and each role's permissions decide what they can do. Someone with several roles has the permissions of all of them.

## Create or rename a role
1. Go to **Permissions** and click **Create**. To rename a role, open the `⋮` menu on its row and choose **Edit**.
  ![The Permissions page, listing each role.](staff-roles-list.png)
2. Enter the **Name** and a **Description**, then click **Save**.
3. Built-in roles (marked **built in**) can't be renamed or deleted.

## Choose a role's permissions
1. Open the `⋮` menu on the role's row and choose **Manage Permissions**.
  ![A role's permissions page, with one box per area and a tick per permission.](staff-role-permissions.png)
2. Each box is one area, such as **Tours** or **Events**. Tick the permissions the role should have. The tick at the top of a box turns the whole area on or off.
3. Use **Filter permissions** to find one quickly, for example "Delete".
4. Click **Save permissions**. Everyone with the role gets the change.

## What each kind of permission means
- **View**: see the area in the menu and open its pages.
- **Search**: load and search the area's lists. Give it together with View.
- **Create**: the **Create** button, to add new records (and their pictures). Update isn't needed to add.
- **Update**: edit and save existing records.
- **Delete**: delete records.
- **Export**: download the area's lists and reports.

## Areas that need a word of explanation
- **Users**: the **Staff** page. **UserRoles**: seeing and changing a person's roles.
- **Roles**: the **Permissions** page. **RoleClaims**: seeing and changing a role's permissions.
- **Seo**: **Global SEO** and **Page Redirects** under Page Management. **Pages**: the **Pages** and **Page Modals** pages. View Pages is enough to load the Pages list.
- **TourBookings** and **Bookings** (both for tour bookings, as on the old admin): View TourBookings shows the **Tour Bookings**, **Hostel Bookings** and **Manifest** pages, and Delete TourBookings lets you cancel, un-cancel and refund. Making, changing, deleting and exporting tour bookings and taking payments use **Bookings**: Create, Update, Delete and Export.
- **Properties**: the hostels. **Gallery**: the galleries.
- **Hangfire**: the **Jobs** link, which opens the background jobs dashboard.

> **Warning:** Giving a role **Update RoleClaims** or **Update UserRoles** lets its people give themselves or others more permissions. Keep these for managers.

## Delete a role
Open the `⋮` menu on its row and choose **Delete**, then confirm. You can only delete a role nobody has: take it away from everyone first.

## Related
- [Give someone a role](staff/give-someone-a-role)
