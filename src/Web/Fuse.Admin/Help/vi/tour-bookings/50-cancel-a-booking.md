---
title: Hủy đặt chỗ
summary: Hủy cả một đặt chỗ đã thanh toán hoặc đã trả một phần, hoặc chỉ một tour trong đó, có hoặc không hoàn tiền, và trả lại chỗ.
order: 50
permission: Delete TourBookings
minutes: 2
---
Hủy đặt chỗ khi khách không đi nữa. Bạn có thể hủy cả đặt chỗ hoặc chỉ một tour trong đó, đồng thời hoàn lại một phần tiền.

## Hủy cả đặt chỗ
1. Vào **Đặt chỗ › Đặt tour** và tìm đặt chỗ.
2. Mở menu `⋮` ở cuối dòng và chọn **Hủy**.
3. Muốn trả lại tiền, nhập **Số tiền hoàn** (không được vượt quá số đã trả: tổng tiền của đặt chỗ, hoặc với đặt chỗ đã trả một phần là số khách đã trả tới giờ). Muốn hủy mà không hoàn tiền, để nguyên số 0.
  ![Cửa sổ Hủy đặt chỗ, với số tiền hoàn.](tour-bookings-cancel-booking.png)
4. Chọn **Hủy đặt chỗ**. Muốn quay lại mà không hủy, chọn **Giữ**.

## Hủy một tour
1. Tìm đặt chỗ và chọn biểu tượng **Xem chi tiết** trên dòng của nó.
2. Trong phần **Tour**, mở menu `⋮` ở cuối dòng tour và chọn **Hủy**.
  ![Menu ⋮ trên một tour trong chi tiết đặt chỗ, với Hoàn tiền và Hủy.](tour-bookings-cancel-tour.png)
3. Nhập **Số tiền hoàn** hoặc để nguyên số 0, rồi chọn **Hủy tour**.

Bạn cũng có thể hủy một tour ở bước **Tour** của cửa sổ đặt chỗ (menu `⋮` trên dòng của tour). Tour bị hủy ngay lập tức, không đợi tới lúc lưu.

## Sau đó
- Chỗ trên mỗi chuyến được trả lại cho khách khác.
- Hủy tour cuối cùng trong đặt chỗ sẽ hủy cả đặt chỗ.
- Nhà cung cấp có tour bị hủy sẽ nhận email, nếu trước đó họ đã được báo về đặt chỗ (đặt chỗ đã thanh toán).
- Khách nhận email báo đặt chỗ (hoặc tour) của họ đã bị hủy, kèm số tiền được hoàn nếu có. Khách không có địa chỉ email sẽ không nhận được gì.
- Tiền hoàn được trả lại qua Stripe nếu đặt chỗ được thanh toán qua Stripe. Nếu không, tiền hoàn chỉ được ghi nhận, và bạn phải tự trả tiền cho khách.

## Đặt chỗ chưa thanh toán
**Hủy** chỉ hiện với đặt chỗ đã thanh toán và đã trả một phần. Đặt chỗ chưa thanh toán thì có thể xóa: mở menu `⋮`, chọn **Xóa** và xác nhận bằng **Xóa đặt chỗ**. Chỗ của nó được trả lại. Nhà cung cấp không nhận email.

> **Mẹo:** Đặt chỗ đã hủy mà chưa hoàn tiền có thể được khôi phục bằng **Khôi phục**.
> **Cảnh báo:** Khi đã có bất kỳ khoản hoàn tiền nào trên đặt chỗ, sẽ không thể khôi phục nữa.

## Liên quan
- [Khôi phục đặt chỗ](tour-bookings/uncancel-a-booking)
- [Hoàn tiền đặt chỗ](tour-bookings/refund-a-booking)
- [Email gửi nhà cung cấp](suppliers/supplier-emails)
