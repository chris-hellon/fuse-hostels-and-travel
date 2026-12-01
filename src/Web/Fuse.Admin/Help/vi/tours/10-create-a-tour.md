---
title: Tạo hoặc sửa tour
summary: Thêm tour mới, hoặc thay đổi tour có sẵn, từng bước trong cửa sổ chỉnh sửa tour.
order: 10
permission: Create Tours
minutes: 10
routes: /admin/management/tours
---
Mọi tour đều được tạo và sửa trong cùng một cửa sổ chỉnh sửa gồm tám bước. Chưa có gì được lưu cho đến khi bạn bấm **Lưu** ở bước cuối, nên bạn có thể chuyển qua lại giữa các bước thoải mái.

## Trước khi bắt đầu
- Các địa điểm của tour phải có sẵn (xem [Địa điểm](tours/locations)).
- Điểm đón của tour là các hostel của mình, lấy từ **Quản lý › Cơ sở lưu trú**.
- Nếu tour thuộc một danh mục, hãy tạo danh mục đó trước (xem [Danh mục tour](tours/tour-categories)).

## Các bước
1. Vào **Quản lý › Tour › Tour** và bấm **Tạo mới**. Để sửa một tour, mở menu `⋮` trên dòng của nó và chọn **Sửa**.
  ![Danh sách Tour, với nút Tạo mới và menu của từng tour.](tours-list.png)
2. Ở bước **Thông tin cơ bản**, điền **Tên**, chọn một hoặc nhiều **Địa điểm** và **Điểm đón**, rồi nhập ít nhất một trong **Số ngày**, **Số đêm** hoặc **Số giờ**. **Sức chứa tối thiểu** là bắt buộc.
  ![Bước Thông tin cơ bản của một tour mới.](tours-wizard-basic.png)
3. Ở bước **Nội dung**, bấm từng phần bên trái (**Mô tả ngắn**, **Mô tả đầy đủ**, **Bao gồm**, **Không bao gồm**, **Lưu ý trước khi đi**) và gõ nội dung. Không phần nào bắt buộc. Gợi ý của mỗi phần cho biết nội dung đó hiện ở đâu.
  - **Lưu ý trước khi đi** là nên mặc gì, mang gì và những điều khác khách cần biết. Phần này hiện trên trang tour.
  - **Điểm hẹn** là nơi khách tập trung. Mặc định là địa chỉ của hostel đón khách, trừ khi bạn tắt **Tập trung tại hostel đón khách** và gõ địa chỉ riêng của tour.
4. Ở bước **Lịch trình**, thêm kế hoạch từng ngày của tour nếu có. Xem [Lịch trình tour](tours/tour-itineraries).
5. Ở bước **Giá**, thêm ít nhất một mức giá. Xem [Giá tour và hoa hồng](tours/tour-prices-and-commission).
6. Ở bước **Ngày**, thêm các chuyến. Xem [Thêm và xóa ngày tour](tours/tour-dates).
7. Ở bước **Đặt chỗ**, chọn nhà cung cấp, cài đặt cam kết và mã QR, nội dung email xác nhận và chính sách hủy. Xem [Cài đặt đặt chỗ của tour](tours/tour-booking-settings).
8. Ở bước **SEO**, điền tiêu đề trang, các tiêu đề, đường dẫn (URL slug), từ khóa meta và mô tả meta cho trang tour trên website.
9. Ở bước **Ảnh**, chọn **Ảnh banner** và thêm **Ảnh trình chiếu**. Dùng các mũi tên dưới mỗi ảnh trình chiếu để đổi thứ tự.
  ![Bước Ảnh, với một ảnh banner và ba ảnh trình chiếu.](tours-wizard-images.png)
10. Bấm **Lưu**. Bạn sẽ thấy "Đã tạo tour." hoặc "Đã lưu tour.".

## Trang tour hiển thị thế nào
- **Mô tả đầy đủ** là phần giới thiệu ở đầu trang. Chỉ viết phần giới thiệu ở đây: kế hoạch đưa vào **Lịch trình**, danh sách đưa vào **Bao gồm**, còn thời lượng và giờ giấc đã có sẵn trong thông tin tour và **Lưu ý trước khi đi**.
- **Lịch trình** hiện dưới phần mô tả theo các bước đánh số. Tour có nhiều lịch trình sẽ có một nút cho mỗi lịch trình.
- **Lưu ý trước khi đi** gồm các thông tin chính (thời lượng, số người trong nhóm, điểm đón, **Điểm hẹn** kèm đường dẫn bản đồ cho địa chỉ hostel, số điện thoại), nội dung **Lưu ý trước khi đi** của bạn, rồi các mục thu gọn cho phần không bao gồm, thông tin thêm, chính sách hủy và, chỉ với tour cần ký cam kết, điều khoản cam kết.
- Nội dung **Email xác nhận đặt chỗ** không bao giờ hiện trên website. Nó chỉ có trong email gửi khách.
- Trang xác nhận đơn hàng của khách hiện cùng điểm hẹn, lưu ý trước khi đi, phần bao gồm và chính sách hủy cho từng tour họ đã đặt.

## Nên biết
- **Sức chứa tối đa** là số chỗ trên mỗi chuyến mới. Để trống nếu không giới hạn số chỗ.
- Nếu bạn đổi **Sức chứa tối đa** của một tour có sẵn, số chỗ còn lại trên mọi ngày sắp tới sẽ tăng hoặc giảm đúng bằng mức đó khi bạn lưu.
- Tên tour không được trùng. Bạn sẽ được báo nếu đã có tour khác dùng tên đó.
- Ảnh được tải lên ngay khi bạn chọn (JPG, PNG, WebP hoặc AVIF, tối đa 2 MB mỗi ảnh), nhưng chỉ được thêm vào tour khi bạn lưu.
- Bạn có thể bấm tên một bước ở đầu cửa sổ chỉnh sửa để quay lại bước đó.
- Mỗi nội dung đặt đúng phần của nó: chính sách hủy ở **Chính sách hủy**, điểm hẹn ở **Điểm hẹn**, kế hoạch ở **Lịch trình**, đừng gộp vào mô tả đầy đủ.

> **Mẹo:** Công tắc **Hiển thị trên website** ở bước Thông tin cơ bản quyết định khách có tìm thấy tour trên website hay không. Bạn có thể soạn tour khi công tắc đang tắt và bật lên sau.
> **Cảnh báo:** Nếu bạn đóng cửa sổ chỉnh sửa bằng **Hủy** hoặc `✕`, bạn sẽ được hỏi trước khi bỏ các thay đổi. Mọi thứ bạn đã làm trong cửa sổ sẽ không được giữ lại.

## Liên quan
- [Lịch trình tour](tours/tour-itineraries)
- [Giá tour và hoa hồng](tours/tour-prices-and-commission)
- [Thêm và xóa ngày tour](tours/tour-dates)
- [Hiển thị, ẩn hoặc xóa tour](tours/publish-hide-or-delete-a-tour)
