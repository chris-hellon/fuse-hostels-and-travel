---
title: Báo cáo thanh toán
summary: Xem mọi khoản thanh toán trong một khoảng thời gian, mở đặt chỗ của từng khoản và xuất danh sách.
order: 10
minutes: 3
routes: /admin/reports/payments
---
Báo cáo thanh toán liệt kê từng khoản thanh toán nhận được giữa hai ngày, mới nhất ở trên. Dùng báo cáo này để kiểm tra doanh thu, tìm khoản thanh toán của một khách hoặc hoàn tiền.

## Các bước
1. Vào **Báo cáo › Thanh toán**. Báo cáo bắt đầu với một tháng gần nhất tính đến hôm nay. Khoảng ngày hiện dưới tiêu đề.
2. Để đổi khoảng thời gian, chọn **Khoảng ngày thanh toán** rồi chọn ngày đầu và ngày cuối.
  ![Báo cáo thanh toán với khoảng ngày và ô tìm kiếm phía trên bảng.](reports-payments.png)
3. Để tìm một khoản thanh toán, gõ vào ô tìm kiếm: tên hoặc email của khách, mã đặt chỗ, hoặc đúng số tiền (ví dụ 45 hoặc 45.50).
4. Mỗi dòng hiện **Mã đặt chỗ**, **Ngày thanh toán**, **Ngày đặt**, **Ngày hoàn tiền** (nếu đã hoàn), **Số tiền**, **Phương thức** (Tiền mặt hoặc Stripe) và **Tên khách hàng**.
5. Bấm mũi tên (**Xem chi tiết**) ở cuối dòng để xem chi tiết đặt chỗ ngay bên dưới, giống như ở Đặt tour. Bạn cần có quyền xem đặt tour mới làm được việc này.

## Xuất file
1. Chọn khoảng thời gian và nội dung tìm kiếm bạn muốn.
2. Bấm **Xuất file**. Một file tên "Payments" (Excel) sẽ được tải về.

File xuất có một dòng cho mỗi tour trong đặt chỗ của từng khoản thanh toán, gồm tour, ngày tour, điểm đón, nguồn đặt chỗ, người tạo đặt chỗ, và khoản thanh toán đã được hoàn tiền hay chưa.

> **Mẹo:** Trong file xuất, **Số tiền** là số tiền của tour (giá × số khách), không phải số tiền của khoản thanh toán.

## Liên quan
- [Hoàn tiền một khoản thanh toán](reports/refund-a-payment)
- [Báo cáo đặt chỗ của nhân viên](reports/staff-bookings-report)
