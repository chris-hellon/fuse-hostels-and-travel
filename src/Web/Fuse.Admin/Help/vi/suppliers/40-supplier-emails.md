---
title: Email gửi nhà cung cấp
summary: Khi nào nhà cung cấp được gửi email về đặt chỗ trên tour của họ: xác nhận, hủy và khôi phục.
order: 40
minutes: 3
release: 2026-12
---
Nhà cung cấp tự động nhận email về các đặt chỗ trên tour họ tổ chức. Mỗi email chỉ liệt kê các tour của chính nhà cung cấp đó trong đặt chỗ, kèm tên và điểm đón của từng khách.

## Xác nhận đặt chỗ
Tiêu đề: "Booking Confirmation". Email báo cho nhà cung cấp có đặt chỗ mới. Mỗi đặt chỗ chỉ gửi một lần:
- khi khách thanh toán bằng thẻ qua Stripe (trên website, hoặc qua đường dẫn thanh toán hay mã QR), cùng lúc với email xác nhận của khách, hoặc
- khi nhân viên ghi nhận đặt chỗ đã thanh toán theo cách khác: thêm thanh toán, bấm **Đánh dấu đã thanh toán**, hoặc lưu một đặt chỗ đã thanh toán đủ.

## Hủy đặt chỗ
Tiêu đề: "Booking Cancelled", kèm mã đặt chỗ. Email được gửi khi bạn hủy cả đặt chỗ, hoặc hủy một tour trong đó. Email liệt kê các tour bị hủy và báo rằng khách sẽ không tham gia.

## Khôi phục đặt chỗ
Tiêu đề: "Booking Reinstated", kèm mã đặt chỗ. Email được gửi khi bạn khôi phục một đặt chỗ đã hủy, và báo rằng đặt chỗ vẫn diễn ra.


## Khi không có email nào được gửi
- Tour chưa có **Nhà cung cấp**, hoặc tài khoản nhà cung cấp không có địa chỉ email hay không hoạt động.
- Đặt chỗ chưa từng được xác nhận hay thanh toán. Nhà cung cấp chưa được báo về nó, nên cũng không được báo khi nó bị hủy.
- Bạn thay đổi đặt chỗ: ví dụ chuyển sang chuyến khác, hoặc thêm hay bớt khách. Khi đó bạn tự báo cho nhà cung cấp.
- Chỉ hoàn tiền mà không làm gì khác.

## Danh sách khách hằng ngày
Nhà cung cấp không nhận email danh sách khách hằng ngày. Email này gửi cho các hostel ở các địa điểm của tour, một tiếng trước mỗi chuyến. Xem [Email danh sách khách](manifest/manifest-emails).

> **Mẹo:** Mỗi nhà cung cấp nhận email riêng cho mỗi đặt chỗ, nên một đặt chỗ có tour của hai nhà cung cấp sẽ gửi hai email.
> **Cảnh báo:** Hủy một tour sẽ gửi email cho nhà cung cấp của tour đó ngay lập tức. Hãy chắc chắn đúng đặt chỗ trước khi xác nhận.

## Liên quan
- [Khôi phục đặt chỗ](tour-bookings/uncancel-a-booking)
- [Hủy đặt chỗ](tour-bookings/cancel-a-booking)
- [Email khách và nhà cung cấp nhận được](tour-bookings/booking-emails)
- [Cài đặt đặt chỗ của tour](tours/tour-booking-settings)
