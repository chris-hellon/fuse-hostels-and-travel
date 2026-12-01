---
title: Email khách và nhà cung cấp nhận được
summary: Khách và nhà cung cấp của từng tour nhận email nào khi đặt chỗ được thanh toán, hủy, hoàn tiền hoặc khôi phục.
order: 90
minutes: 2
release: 2026-12
---
Một số thao tác với đặt chỗ sẽ tự động gửi email. Dưới đây là những email được gửi đi, và khi nào.

## Khách
- **Xác nhận**: khi khách trả bằng thẻ qua Stripe (trên website, qua mã QR thanh toán hoặc email thanh toán). Mỗi đặt chỗ chỉ gửi một lần, tới email của khách chính.
- **Email thanh toán**: khi bạn chọn **Gửi email thanh toán**. Email có đường dẫn để trả số còn nợ bằng thẻ.
- **Đặt chỗ đã hủy**: khi bạn hủy đặt chỗ hoặc một tour trong đó. Email liệt kê những gì đã hủy và số tiền được hoàn nếu có.
- **Hoàn tiền**: khi bạn hoàn tiền đặt chỗ, một tour trong đó hoặc một khoản thanh toán, hoặc khi có hoàn tiền lúc bạn thay đổi đặt chỗ đã thanh toán. Email cho biết số tiền được hoàn.
- Không có email nào khi bạn thêm thanh toán, đánh dấu đặt chỗ đã thanh toán, thay đổi (không hoàn tiền), khôi phục hoặc xóa đặt chỗ.
- Khách không có địa chỉ email sẽ không nhận được email nào ở trên.

## Nhà cung cấp
Mỗi nhà cung cấp có tour trong đặt chỗ nhận email về các tour của chính họ:
- **Đã xác nhận**: khi đặt chỗ được thanh toán bằng thẻ qua Stripe, và giờ còn cả khi nhân viên làm đặt chỗ thành đã thanh toán theo cách khác: đặt chỗ tiền mặt, **Thêm thanh toán** trả đủ tiền, hoặc **Đánh dấu đã thanh toán**.
- **Đã hủy**: khi đặt chỗ, hoặc một tour của họ trong đó, bị hủy.
- **Đã khôi phục**: khi một đặt chỗ đã hủy được khôi phục.
- Nhà cung cấp chỉ nhận email hủy và khôi phục với những đặt chỗ họ đã được báo trước đó (đặt chỗ đã thanh toán).
- Đổi ngày, giá, điểm đón hoặc khách của tour cũng gửi email cho nhà cung cấp: xem [Sửa tour trong đặt chỗ](tour-bookings/edit-a-tour).

> **Mẹo:** Nhà cung cấp cần có địa chỉ email trên tài khoản, và tài khoản đang hoạt động, mới nhận được các email này.
> **Cảnh báo:** Hủy hoặc khôi phục một đặt chỗ đã thanh toán sẽ gửi email cho nhà cung cấp ngay lập tức.

## Liên quan
- [Email gửi nhà cung cấp](suppliers/supplier-emails)
- [Nhận thanh toán](tour-bookings/take-a-payment)
- [Hủy đặt chỗ](tour-bookings/cancel-a-booking)
