---
title: Hoàn tiền một khoản thanh toán
summary: Hoàn lại toàn bộ hoặc một phần khoản thanh toán bằng thẻ qua Stripe, ngay từ báo cáo thanh toán.
order: 20
permission: Delete TourBookings
minutes: 2
---
Bạn có thể hoàn tiền từng khoản thanh toán ngay trong báo cáo thanh toán. Tiền được trả lại qua Stripe, về đúng thẻ khách đã dùng để thanh toán.

## Trước khi bắt đầu
- Bạn chỉ hoàn tiền được khoản thanh toán qua trang thanh toán Stripe. Tiền mặt và các khoản thanh toán nhập tay không hoàn tiền ở đây được.
- Đặt chỗ không được ở trạng thái đã hủy, và khoản thanh toán chưa được hoàn tiền trước đó.

## Các bước
1. Vào **Báo cáo › Thanh toán** và tìm khoản thanh toán. Xem [Báo cáo thanh toán](reports/payments-report).
2. Bấm biểu tượng hoàn tiền màu đỏ (**Hoàn tiền**) ở cuối dòng.
3. Trong **Hoàn tiền thanh toán đặt chỗ**, nhập **Số tiền hoàn**. Số tiền tối đa có thể hoàn sẽ được hiện ra, bằng số tiền của khoản thanh toán.
  ![Cửa sổ Hoàn tiền thanh toán đặt chỗ đã nhập số tiền.](reports-refund.png)
4. Bấm **Hoàn tiền**. Bạn sẽ thấy số tiền đã hoàn qua Stripe.

## Điều gì xảy ra
- Hoàn toàn bộ: Stripe trả lại toàn bộ số tiền đã thu ở lần thanh toán đó. Khoản thanh toán được đánh dấu đã hoàn tiền và có **Ngày hoàn tiền**.
- Hoàn ít hơn toàn bộ: Stripe trả lại số tiền đó và khoản thanh toán được đánh dấu đã hoàn một phần.
- Đặt chỗ được đánh dấu đã hoàn một phần, hoặc đã hoàn tiền khi tất cả các khoản thanh toán của nó đã được hoàn.

> **Cảnh báo:** Hoàn tiền qua Stripe không thể hoàn tác. Tiền được chuyển đi ngay lập tức.
> **Cảnh báo:** Sau khi hoàn một phần, biểu tượng **Hoàn tiền** vẫn còn trên dòng. Hãy kiểm tra số tiền đã hoàn trước khi hoàn thêm.
> **Mẹo:** Nếu Stripe từ chối, cửa sổ vẫn mở kèm lý do và không có gì được ghi nhận.

## Liên quan
- [Báo cáo thanh toán](reports/payments-report)
