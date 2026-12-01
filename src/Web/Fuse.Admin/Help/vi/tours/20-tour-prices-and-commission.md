---
title: Giá tour và hoa hồng
summary: Thêm các mức giá bán của tour, và hoa hồng nhân viên được nhận cho mỗi mức giá.
order: 20
permission: Update Tours
minutes: 5
---
Một tour có thể có nhiều mức giá, ví dụ "Per Person" và "Private Tour". Mỗi chuyến ở bước **Ngày** dùng một trong các mức giá đó. Mỗi mức giá cũng chứa hoa hồng nhân viên khi bán mức giá đó.

## Các bước
1. Mở tour (**Quản lý › Tour › Tour**, menu `⋮`, **Sửa**) và vào bước **Giá**.
2. Bấm **Thêm giá**. Để sửa một mức giá, bấm biểu tượng bút chì của nó.
  ![Bước Giá, liệt kê hai mức giá kèm hoa hồng.](tours-pricing-step.png)
3. Điền **Giá** (ít nhất $1) và **Tiêu đề**, ví dụ "Per Person". **Mô tả** không bắt buộc, ví dụ "(3D/2N)".
  ![Cửa sổ Tạo giá tour.](tours-price-dialog.png)
4. Chọn nơi có thể đặt mức giá này:
  Bật **Hiển thị trên website?**: khách có thể đặt trên website. Bật **Chỉ dùng nội bộ?**: chỉ nhân viên đặt trong trang quản trị.
5. Để trống **Số ngày**, **Số đêm** và **Số giờ** để dùng thời lượng của tour. Các trường này quyết định khi nào mỗi chuyến của mức giá này kết thúc.
6. Điền các trường hoa hồng nếu nhân viên được hưởng hoa hồng với mức giá này (xem bên dưới).
7. Dùng **Từ tháng** và **Đến tháng** nếu mức giá này chỉ áp dụng cho một số tháng trong năm.
8. Bấm **Xác nhận**, rồi **Lưu** tour ở bước cuối.

## Các trường hoa hồng
- **Tiền hoa hồng**: số tiền nhân viên nhận được cho mỗi khách họ bán theo mức giá này. Để trống nếu không có hoa hồng.
- **Số khách tối thiểu để có hoa hồng**: hoa hồng chỉ được trả khi có ít nhất bằng này khách trả tiền, tính tổng doanh số của mọi người, không chỉ của một nhân viên. Để trống nếu không có mức tối thiểu.
- **Mức tối thiểu áp dụng cho**: đếm khách trên từng chuyến (**Theo từng chuyến**) hoặc trên mọi chuyến của tour trong ngày đó (**Theo ngày, tất cả các chuyến**).
- Hoa hồng hiện ở **Báo cáo › Đặt chỗ của nhân viên**.

> **Mẹo:** Với sản phẩm dùng chung không bao giờ tính là doanh số nhân viên, hãy bật **Không tính vào doanh số & hoa hồng nhân viên** ở bước **Đặt chỗ** của tour.
> **Cảnh báo:** Không thể xóa mức giá đã có ngày được đặt. Xóa các mức giá khác sẽ xóa luôn các ngày sắp tới của nó khi bạn lưu.

## Liên quan
- [Thêm và xóa ngày tour](tours/tour-dates)
- [Cài đặt đặt chỗ của tour](tours/tour-booking-settings)
- [Hoa hồng gói tour và số khách tối thiểu](packages/package-commission)
