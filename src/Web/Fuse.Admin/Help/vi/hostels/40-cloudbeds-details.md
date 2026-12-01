---
title: Thông tin Cloudbeds
summary: Cloudbeds property id, widget key và API key của hostel dùng để làm gì, và vì sao giá có thể không hiện.
order: 40
minutes: 2
---
Mỗi hostel được liên kết với tài khoản Cloudbeds của nó. Liên kết này hiện trong khung **Cloudbeds** ở bước **Chi tiết** của cửa sổ chỉnh sửa cơ sở lưu trú.

## Bạn sẽ thấy gì
- **Property id**: mã của hostel trong Cloudbeds.
- **Widget key**: dùng để đưa khách đến trang đặt phòng Cloudbeds của hostel.
- **API key**: chỉ hiện 4 ký tự cuối. Website dùng key này để đọc loại phòng, ảnh, giá và giường còn trống.
  ![Khung Cloudbeds chỉ để xem ở bước Chi tiết.](hostels-cloudbeds-box.png)

Các thông tin này do kết nối Cloudbeds thiết lập và không thể đổi trong cửa sổ chỉnh sửa cơ sở lưu trú. Hãy hỏi quản lý nếu cần thay đổi.

## Dùng để làm gì
- Mục **Accommodation** trên trang của hostel: loại phòng, ảnh và giá. Xem [Phòng và mục Accommodation](hostels/rooms-and-accommodation).
- **Stay the night** trên trang sự kiện: giường dorm và phòng riêng rẻ nhất của từng hostel cho đêm được chọn. Chỉ những hostel đang hiện trên website và có widget key mới được liệt kê.
- Thông tin khách và đặt phòng hostel trong trang quản trị, như **Đặt chỗ › Đặt phòng hostel**.

## Nếu giá không hiện
- API key Cloudbeds của hostel phải được phép đọc giá và tình trạng phòng trống. Nếu không, thẻ phòng sẽ không có giá và Stay the night liệt kê hostel mà không có giá.
- Nếu Cloudbeds hoàn toàn không phản hồi, mục Accommodation sẽ hiện các phòng đã nhập trong trang quản trị.

> **Mẹo:** Tên phòng, short name, ảnh và mô tả đều được sửa trong Cloudbeds, không phải trong trang quản trị.

## Liên quan
- [Phòng và mục Accommodation](hostels/rooms-and-accommodation)
- [Sự kiện hiển thị trên website như thế nào](events/how-events-show-on-the-website)
