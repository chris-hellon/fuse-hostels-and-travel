---
title: Nhận thanh toán
summary: Ghi nhận tiền mặt hoặc thanh toán thẻ, hiện mã QR thanh toán, gửi email đường dẫn thanh toán, hoặc đánh dấu đặt chỗ đã thanh toán.
order: 40
permission: Update Bookings
minutes: 2
---
Khi khách vẫn còn nợ tiền trên một đặt chỗ, hãy nhận thanh toán từ menu `⋮` của đặt chỗ đó. Các lựa chọn này chỉ hiện với đặt chỗ chưa bị hủy hay hoàn tiền và vẫn còn tiền nợ.

## Các bước
1. Vào **Đặt chỗ › Đặt tour** và tìm đặt chỗ.
2. Mở menu `⋮` ở cuối dòng và chọn một trong các mục sau:
  ![Menu ⋮ của một đặt chỗ chưa thanh toán, với các lựa chọn thanh toán.](tour-bookings-payment-menu.png)
- **Thêm thanh toán**: ghi nhận số tiền bạn đã nhận. Chọn **Loại thanh toán** (**Tiền mặt** hoặc **Stripe**) và **Số tiền** (mặc định là số còn nợ và không được vượt quá số đó). Với **Stripe**, nhập thêm **Mã thanh toán Stripe** (bắt đầu bằng `pi_`). Chọn **Thêm thanh toán**.
- **Tạo mã QR thanh toán**: hiện mã QR và đường dẫn thanh toán cho số tiền còn nợ. Khách quét mã và trả bằng thẻ. Chọn **Xong** khi khách đã trả xong, hoặc sao chép đường dẫn để tự gửi cho khách.
- **Gửi email thanh toán**: gửi khách email có đường dẫn để trả số còn nợ bằng thẻ. Xác nhận bằng **Gửi email**.

## Đánh dấu đã thanh toán
Chỉ một vài nhân viên, do quản trị viên cài đặt, mới thấy **Đánh dấu đã thanh toán** trong menu. Thao tác này đánh dấu đặt chỗ đã thanh toán đủ mà không ghi nhận khoản thanh toán nào. Chỉ dùng khi tiền đã được thu theo cách khác và không thể ghi nhận.
  ![Hộp xác nhận Đánh dấu đã thanh toán.](tour-bookings-flag-as-paid.png)

## Sau đó
- Thanh toán bằng thẻ (qua mã QR hoặc email thanh toán) sẽ đánh dấu đặt chỗ đã thanh toán ngay khi thành công, ghi nhận khoản thanh toán và gửi email xác nhận cho khách.
- Khi khoản bạn thêm, hoặc **Đánh dấu đã thanh toán**, làm đặt chỗ được thanh toán đủ, mỗi nhà cung cấp có tour trong đặt chỗ sẽ nhận email về đặt chỗ.
- Thanh toán một phần sẽ để đặt chỗ ở trạng thái **Đã trả một phần**, phần còn lại hiện là **Còn nợ** trong chi tiết.

> **Mẹo:** Tạo mã QR thanh toán và Gửi email thanh toán cần khách có địa chỉ email. Nếu thấy thông báo đó, hãy thêm email cho khách trước.
> **Cảnh báo:** Thêm thanh toán hoặc đánh dấu đã thanh toán không gửi email xác nhận cho khách. Chỉ thanh toán thẻ qua đường dẫn mới gửi.

## Liên quan
- [Hoàn tiền đặt chỗ](tour-bookings/refund-a-booking)
- [Email khách và nhà cung cấp nhận được](tour-bookings/booking-emails)
