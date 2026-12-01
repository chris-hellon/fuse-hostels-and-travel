---
title: Hoàn tiền đặt chỗ
summary: Trả lại một phần hoặc toàn bộ số đã thanh toán của một đặt chỗ, hoặc của một tour trong đó, qua Stripe.
order: 70
permission: Delete TourBookings
minutes: 2
---
Hoàn tiền cho đặt chỗ đã thanh toán hoặc đã trả một phần mà không hủy, ví dụ khi khách được giảm giá sau khi đã trả tiền. Bạn có thể hoàn tiền cả đặt chỗ hoặc một tour.

## Hoàn tiền cả đặt chỗ
1. Vào **Đặt chỗ › Đặt tour** và tìm đặt chỗ.
2. Mở menu `⋮` ở cuối dòng và chọn **Hoàn tiền**.
3. Nhập **Số tiền hoàn**. Cửa sổ hiện số tối đa bạn có thể hoàn: số đã trả (với đặt chỗ đã trả một phần, là số khách đã trả tới giờ).
  ![Cửa sổ Hoàn tiền đặt chỗ.](tour-bookings-refund-booking.png)
4. Chọn **Hoàn tiền**. Một thông báo cho biết đã hoàn bao nhiêu.

## Hoàn tiền một tour
1. Chọn biểu tượng **Xem chi tiết** trên dòng của đặt chỗ.
2. Trong phần **Tour**, mở menu `⋮` ở cuối dòng tour và chọn **Hoàn tiền**.
3. Nhập số tiền (tối đa bằng tổng giá của tour) và chọn **Hoàn tiền**.

## Tiền được trả về đâu
- Nếu đặt chỗ được thanh toán qua Stripe (mã QR, email thanh toán hoặc website), tiền sẽ về lại thẻ của khách qua Stripe.
- Nếu không (ví dụ tiền mặt), tiền hoàn chỉ được ghi nhận. Bạn phải tự trả tiền cho khách.
- Hoàn ít hơn số đã trả sẽ chuyển đặt chỗ sang **Hoàn tiền một phần**; hoàn hết sẽ chuyển sang **Đã hoàn tiền**.
- Khách nhận email báo số tiền được hoàn. Khách không có địa chỉ email sẽ không nhận được gì.

> **Mẹo:** Thanh toán thẻ cũng có thể được hoàn từng khoản một ở **Báo cáo › Thanh toán**. Thanh toán tiền mặt không hoàn ở đó được: bạn phải tự trả tiền cho khách.
> **Cảnh báo:** Hoàn tiền qua Stripe không thể hoàn tác ở đây, và đặt chỗ đã hoàn tiền sẽ không thể khôi phục nữa.
> **Cảnh báo:** Muốn hoàn tiền và cho khách thôi đi tour, hãy dùng Hủy thay vì hoàn tiền, để chỗ được trả lại.

## Liên quan
- [Hủy đặt chỗ](tour-bookings/cancel-a-booking)
- [Nhận thanh toán](tour-bookings/take-a-payment)
