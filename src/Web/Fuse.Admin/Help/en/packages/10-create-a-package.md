---
title: Create or edit a package
summary: Bundle two or more tours together at a set package price.
order: 10
permission: Create Packages
minutes: 5
routes: /admin/management/tours/packages, /admin/management/packages
---
A package is a set of tours sold together, for example a food tour and a cooking class, at its own price. Staff add packages to bookings in the booking wizard.

## Before you start
- The tours must already exist, with at least one price each (their normal price is shown to help you price the package).

## Steps
1. Go to **Management › Tours › Packages** and click **Create**. To change a package, open the `⋮` menu on its row and choose **Edit**.
  ![The Packages list, with each package's price and number of tours.](packages-list.png)
2. On **Details**, type the **Name**. Choose a **Category** and a **Price label** (for example "from" or "per person") if you want.
3. Fill in **Package commission (per guest)** only if the package pays its own staff commission. See [Package commission and minimum pax](packages/package-commission).
4. Use **Notes** for anything staff should know. Guests never see them.
5. On **Content**, add a **Short description** and **Description**, if you want.
6. On **Tours**, click **Add tours**, tick at least two tours and click **Add tours** again.
  ![The Tours step of a package with three tours, their prices and the total.](packages-tours-step.png)
7. Type each tour's price in the package and its **Qty**. The **Line total** and the total at the bottom (per person) update as you type. Use the arrows to change the order of the tours.
8. On **Image**, choose an image if you want one. It's optional.
9. Click **Save**.

## What happens next
- In the booking wizard, staff can choose **Add a Package**, or tick a package's exact tours and choose **Apply package**. See [Packages and pack incentives](tour-bookings/packages-and-packs).
- The guest is charged each tour's package price, not its normal price.

> **Tip:** New tours start at their lowest website price. Change it to the price you want in the package.
> **Warning:** Deleting a package (`⋮` menu, **Delete**) happens straight away. Bookings already made keep their own copy of it.

## Related
- [Package price tiers](packages/package-price-tiers)
- [Package commission and minimum pax](packages/package-commission)
