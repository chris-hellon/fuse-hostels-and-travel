---
title: Refund a payment
summary: Give back all or part of a card payment through Stripe, from the Payments report.
order: 20
permission: Delete TourBookings
minutes: 2
---
You can refund a single payment from the Payments report. The money goes back through Stripe, to the card the guest paid with.

## Before you start
- You can only refund a payment taken through Stripe checkout. Cash, and payments recorded by hand, can't be refunded here.
- The booking must not be cancelled, and the payment not already refunded.

## Steps
1. Go to **Reports › Payments** and find the payment. See [Payments report](reports/payments-report).
2. Select the red refund icon (**Refund**) at the end of its row.
3. In **Refund Booking Payment**, enter the **Amount to refund**. The most you can refund is shown, which is the payment's amount.
  ![The Refund Booking Payment dialog with an amount entered.](reports-refund.png)
4. Select **Refund**. You'll see how much was refunded through Stripe.

## What happens
- The full amount: Stripe gives back everything that checkout charged. The payment is marked refunded and gets a **Refund Date**.
- Less than the full amount: Stripe gives back that amount and the payment is marked partly refunded.
- The booking is marked partly refunded, or refunded once all its payments are refunded.

> **Warning:** A Stripe refund can't be undone. The money leaves straight away.
> **Warning:** After a part refund, the **Refund** icon stays on the row. Check what has already been given back before refunding again.
> **Tip:** If Stripe refuses, the dialog stays open with the reason and nothing is recorded.

## Related
- [Payments report](reports/payments-report)
