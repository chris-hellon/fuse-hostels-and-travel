---
title: Payments report
summary: See every payment taken in a period, open its booking, and export the list.
order: 10
minutes: 3
routes: /admin/reports/payments
---
The Payments report lists each payment taken between two dates, newest first. Use it to check takings, find a guest's payment, or refund one.

## Steps
1. Go to **Reports › Payments**. It starts with the last month up to today. The dates show under the title.
2. To change the period, select **Payment Date Range** and choose the first and last day.
  ![The Payments report with the date range and search above the table.](reports-payments.png)
3. To find one payment, type in the search box: the customer's name or email, the booking ID, or the exact amount (for example 45 or 45.50).
4. Each row shows the **Booking Id**, **Payment Date**, **Booking Date**, **Refund Date** (if refunded), **Amount**, **Method** (Cash or Stripe) and **Customer Name**.
5. Select the arrow (**Show details**) at the end of a row to see that booking's details under it, as on Tour Bookings. You need permission to view tour bookings for this.

## Export
1. Set the period and search you want.
2. Select **Export**. A file called "Payments" downloads (Excel).

The export has one row for each tour on each payment's booking, with the tour, its dates, pick up, booking source, who made the booking, and whether the payment was refunded.

> **Tip:** In the export, **Amount** is the tour's amount (its price × guests), not the payment's amount.

## Related
- [Refund a payment](reports/refund-a-payment)
- [Staff Bookings report](reports/staff-bookings-report)
