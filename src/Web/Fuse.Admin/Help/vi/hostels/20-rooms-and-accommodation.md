---
title: Phòng và mục Accommodation
summary: Mục Accommodation trên trang hostel lấy loại phòng, ảnh và giá từ Cloudbeds như thế nào, và khi nào dùng phòng trong trang quản trị thay thế.
order: 20
minutes: 4
release: 2026-12
---
Mục **ACCOMMODATION** trên trang website của hostel giờ lấy từ tài khoản Cloudbeds của hostel: các loại phòng, ảnh và giá trực tiếp. Các phòng bạn thêm trong trang quản trị chỉ là dự phòng, hiện ra khi Cloudbeds không phản hồi.

## Website tạo các thẻ phòng thế nào
- Website hỏi Cloudbeds các loại phòng của hostel và hiện một thẻ cho mỗi **short name** trong Cloudbeds. Ví dụ, mọi loại phòng có short name `D` được gom vào một thẻ "Dorms".
- Loại phòng có short name riêng sẽ có thẻ riêng. Dorm đứng trước, sau đó đến phòng riêng.
- Ảnh của mỗi thẻ là ảnh của loại phòng lớn nhất trong thẻ đó (loại có nhiều khách ở nhất).
- Nội dung và các gạch đầu dòng của phòng lấy từ mô tả của loại phòng trong Cloudbeds. Đoạn chữ ngăn cách bằng `|` sẽ thành các gạch đầu dòng.
- Giá là giá cho những ngày chọn trong banner **Book Now** của trang (là tối nay, cho đến khi khách chọn ngày). Thẻ hiện **Từ** và giá thấp nhất, hoặc **Hết chỗ** nếu không còn chỗ trống.
- Khách mở một thẻ để xem từng loại phòng, ảnh và nút **Book this room**.

> **Mẹo:** Muốn đổi cách gom phòng trên website, hãy đổi short name của các loại phòng trong Cloudbeds, không phải ở đây.
> **Mẹo:** Website giữ loại phòng của Cloudbeds tối đa một tiếng, nên thay đổi trong Cloudbeds có thể mất chừng đó thời gian mới hiện ra.

## Khi nào phòng trong trang quản trị được dùng
Phòng trong trang quản trị sẽ hiện nếu hostel chưa có Cloudbeds property id hoặc API key, hoặc nếu Cloudbeds không phản hồi. Khi đó website sẽ hỏi lại Cloudbeds vài phút sau.

## Thêm hoặc sửa phòng dự phòng
Bước **Phòng** chỉ hiện với hostel chưa có Cloudbeds property id. Hostel dùng Cloudbeds lấy phòng từ Cloudbeds, nên phòng của hostel đó không sửa ở đây (các phòng đã lưu trước vẫn được giữ làm dự phòng).

1. Vào **Quản lý › Cơ sở lưu trú** và sửa hostel.
2. Chuyển sang bước **Phòng** và bấm **Thêm phòng**, hoặc bấm biểu tượng bút chì trên một phòng để sửa.
  ![Cửa sổ Thêm phòng, với tên, ảnh và các phần mô tả.](hostels-room-dialog.png)
3. Nhập **Tên** (ví dụ 8-bed dorm). Tên mỗi phòng phải khác nhau.
4. Thêm **Ảnh** nếu có (không bắt buộc), **Mô tả ngắn** và **Mô tả đầy đủ** (bắt buộc).
5. Bấm **Thêm phòng** (hoặc **Xong**). Phòng hiện trong danh sách với nhãn **Mới**.
6. Hoàn tất cửa sổ chỉnh sửa và bấm **Lưu**. Phòng chỉ được lưu khi bạn lưu hostel.

> **Cảnh báo:** Xóa một phòng khỏi danh sách thì phòng đó sẽ bị xóa khi bạn lưu hostel.

## Liên quan
- [Thông tin Cloudbeds](hostels/cloudbeds-details)
- [Thêm hoặc sửa hostel](hostels/add-or-edit-a-hostel)
