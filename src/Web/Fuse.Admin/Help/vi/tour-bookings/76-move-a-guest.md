---
title: Chuyển một khách sang ngày khác
summary: Chuyển một khách khỏi tour sang ngày khác: họ có đặt chỗ riêng, và tiền được chuyển theo hoặc được hoàn.
order: 76
permission: Update Bookings
minutes: 1
release: 2026-12
---
Khi một khách trong nhóm muốn đi ngày khác, chỉ cần chuyển riêng khách đó. Mỗi tour trong đặt chỗ luôn có khách chính, nên khách được chuyển sẽ có đặt chỗ riêng vào ngày mới, với họ là khách chính. Những người khác vẫn giữ nguyên.

## Các bước
1. Mở chi tiết đặt chỗ ở **Đặt chỗ › Đặt tour**, và hiện danh sách khách của tour (biểu tượng người trên dòng của tour).
2. Mở menu `⋮` trên dòng của khách và chọn **Chuyển sang ngày khác**. Lựa chọn này cũng có trên dòng của mỗi khách ở **Danh sách khách hôm nay** và trong danh sách khách của một chuyến trên **Lịch**.
3. Chọn ngày và ô giờ và giá, giống như trong [Sửa một tour trong đặt chỗ](tour-bookings/edit-a-tour). Mỗi ô hiện phần chênh lệch so với số họ đang trả.
4. Với đặt chỗ đã thanh toán, chọn cách xử lý phần tiền của họ:
- **Chuyển khoản đã trả**: phần đó được tính là đã trả trên đặt chỗ mới (nếu ngày mới đắt hơn, họ còn nợ phần chênh lệch). Đặt chỗ này vẫn giữ số đã trả.
- **Hoàn tiền**: phần tiền của họ được hoàn từ đặt chỗ này (về thẻ nếu thanh toán qua Stripe), và đặt chỗ mới của họ chưa thanh toán.
5. Để nguyên các ô email được đánh dấu để báo cho khách và nhà cung cấp của tour, rồi chọn **Chuyển khách**.

## Điều gì xảy ra
- Đặt chỗ mới của họ ghi "Moved from booking …", và ghi chú của đặt chỗ này cho biết họ đã chuyển đi đâu.
- Chỗ của họ được chuyển từ chuyến cũ sang chuyến mới, và doanh số vẫn được tính cho người đã tạo đặt chỗ.
- Nhà cung cấp nhận email "Booking Updated" cho đặt chỗ này, và email xác nhận cho đặt chỗ mới khi đã thanh toán.
- Với tour trong gói, chỉ tour đó được chuyển. Đặt chỗ mới của họ có tour đó với giá như trong gói, không kèm gói, và họ vẫn ở lại các tour khác của đặt chỗ này. Bạn sẽ được hỏi xác nhận trước, và ghi chú của cả hai đặt chỗ đều ghi lại việc đã làm.

> **Mẹo:** Không thể chuyển riêng khách chính. Muốn chuyển cả nhóm, hãy dùng **Sửa** trên tour. Từ danh sách khách hoặc lịch, chọn **Chuyển sang ngày khác** trên khách chính sẽ mở **Sửa** cho tour của họ.
> **Mẹo:** Với đặt chỗ đã thanh toán, chỉ quản trị viên mới chuyển được khách, nên nhân viên khác sẽ không thấy **Chuyển sang ngày khác** ở đó.
> **Cảnh báo:** Chọn **Hoàn tiền** sẽ trả tiền lại ngay. Không thể hoàn tác.

## Liên quan
- [Sửa một tour trong đặt chỗ](tour-bookings/edit-a-tour)
- [Nhận thanh toán](tour-bookings/take-a-payment)
