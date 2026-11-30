---
title: Package commission and minimum pax
summary: Choose whether a package pays its own staff commission, and how many guests each tour needs before it pays.
order: 30
permission: Update Packages
minutes: 3
---
By default a package pays no commission of its own: each of its tours pays the commission set on its price, under that price's own rules. You can give the package one flat commission instead.

## Give a package its own commission
1. Open the package (**Management › Tours › Packages**, `⋮` menu, **Edit**).
2. On **Details**, type the **Package commission (per guest)**, for example $2. This is paid instead of the tours' own commissions.
  ![The Details step with a package commission of $2.](packages-commission.png)
3. Leave **Pay the package commission even if tours miss their minimum pax** off if each tour must reach its minimum first. Turn it on to always pay.
4. On **Tours**, two new columns show. For each tour, type its **Min pax** and choose what's **Counted**: **Per departure** or **Per day**. Leave **Min pax** empty for no minimum.
5. Click **Save** on the last step.

## How it's paid
- The package commission pays only when every tour in it reaches its own minimum, unless the switch in step 3 is on.
- If a tour has no **Min pax** here, the minimum on the tour's own price is used.
- The guests counted are everyone booked on that departure (or that day), whoever sold them.
- Leave **Package commission (per guest)** empty to go back to each tour paying its own commission. The **Min pax** columns then disappear, as they only affect the package commission.
- Commission shows on **Reports › Staff Bookings**.

> **Warning:** Bookings already made keep the commission the package had when they were booked.

## Related
- [Tour prices and commission](tours/tour-prices-and-commission)
- [What is a pack incentive?](packages/pack-incentives)
