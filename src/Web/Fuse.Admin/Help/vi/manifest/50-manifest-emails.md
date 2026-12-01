---
title: Email danh sách khách gửi hostel
summary: Cách danh sách khách của mỗi chuyến được email đến các hostel trong địa điểm của tour một giờ trước khi khởi hành.
order: 50
minutes: 3
---
Trước khi mỗi tour khởi hành, Fuse email danh sách khách của tour đến các hostel trong địa điểm của tour. Không ai phải gửi: việc này tự động diễn ra mỗi ngày.

## Cách hoạt động
- Lúc nửa đêm (giờ Việt Nam), Fuse xem mọi chuyến của hôm nay và lên lịch gửi email cho mỗi chuyến 1 giờ trước khi khởi hành.
- Đến giờ đó, Fuse gửi một email đến mỗi hostel trong từng địa điểm của tour, nếu chuyến có khách.
- Email được gửi đến **Địa chỉ email** của hostel (ở bước **Chi tiết** của hostel). Hostel không có địa chỉ email sẽ không nhận được gì.
- Tiêu đề là "Today's Tour Manifests for" kèm tên tour và giờ. Email cho biết có bao nhiêu khách, bao nhiêu khách đã thanh toán và bao nhiêu khách chưa thanh toán.
- File bảng tính danh sách khách được đính kèm, với các cột giống như [file xuất danh sách khách](manifest/export-the-manifest). File có khách đã thanh toán và chưa thanh toán, nhưng không có khách đã hoàn tiền.

## Khi nào không có email được gửi
- Chuyến không có khách vào lúc gửi.
- Không hostel nào trong các địa điểm của chuyến có địa chỉ email.
- Chuyến khởi hành trước 01:00, nên không kịp gửi trước một giờ.
- Chuyến được thêm sau nửa đêm.

## Cần biết
- Email chỉ được gửi một lần. Khách đặt sau khi email đã gửi sẽ không có trong đó. Hãy báo cho hostel, hoặc gửi họ một [file xuất](manifest/export-the-manifest).
- Các hostel nhận danh sách khách của một tour được xác định theo **Địa điểm** của tour (ở bước **Thông tin cơ bản**) và **Địa điểm** của từng hostel.
- Nhà cung cấp không nhận email danh sách khách. Họ nhận email riêng về các đặt chỗ: xem [email gửi nhà cung cấp](suppliers/supplier-emails).

> **Cảnh báo:** File đính kèm có số hộ chiếu và ngày sinh của khách, và được gửi đến bất kỳ địa chỉ nào đang ghi trong **Địa chỉ email** của hostel. Hãy giữ các địa chỉ này luôn đúng.

## Liên quan
- [Xuất file danh sách khách](manifest/export-the-manifest)
- [Hostel](/admin/management/properties)
- [Tour](/admin/management/tours)
