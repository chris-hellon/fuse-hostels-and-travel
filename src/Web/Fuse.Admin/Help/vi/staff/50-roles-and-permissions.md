---
title: Vai trò và quyền
summary: Tạo vai trò và chọn quyền cho chúng, và mỗi loại quyền cho phép làm gì.
order: 50
minutes: 5
routes: /admin/permissions
---
Vai trò là một nhóm quyền, ví dụ "Tour Manager". Bạn gán vai trò cho mọi người, và quyền của mỗi vai trò quyết định họ được làm gì. Người có nhiều vai trò sẽ có quyền của tất cả các vai trò đó.

## Tạo hoặc đổi tên vai trò
1. Vào **Phân quyền** và bấm **Tạo mới**. Để đổi tên một vai trò, mở menu `⋮` ở dòng của nó và chọn **Sửa**.
  ![Trang Phân quyền, liệt kê từng vai trò.](staff-roles-list.png)
2. Nhập **Tên** và **Mô tả**, rồi bấm **Lưu**.
3. Vai trò có sẵn (đánh dấu **mặc định**) không thể đổi tên hoặc xóa.

## Chọn quyền cho vai trò
1. Mở menu `⋮` ở dòng của vai trò và chọn **Quản lý quyền**.
  ![Trang quyền của một vai trò, mỗi khu vực một ô và mỗi quyền một dấu tích.](staff-role-permissions.png)
2. Mỗi ô là một khu vực, ví dụ **Tours** hoặc **Events**. Tích các quyền mà vai trò nên có. Dấu tích ở đầu ô bật hoặc tắt cả khu vực.
3. Dùng **Lọc quyền** để tìm nhanh một quyền, ví dụ "Delete".
4. Bấm **Lưu quyền**. Mọi người có vai trò này đều được áp dụng thay đổi.

## Ý nghĩa của từng loại quyền
- **View**: thấy khu vực trong menu và mở được các trang của nó.
- **Search**: tải và tìm trong các danh sách của khu vực. Hãy gán cùng với View.
- **Create**: nút **Tạo mới**, để thêm bản ghi mới (và ảnh của chúng). Không cần Update để thêm mới.
- **Update**: sửa và lưu bản ghi có sẵn.
- **Delete**: xóa bản ghi.
- **Export**: tải xuống danh sách và báo cáo của khu vực.

## Những khu vực cần giải thích thêm
- **Users**: trang **Nhân viên**. **UserRoles**: xem và đổi vai trò của một người.
- **Roles**: trang **Phân quyền**. **RoleClaims**: xem và đổi quyền của một vai trò.
- **Seo**: **SEO chung** và **Chuyển hướng trang** trong phần quản lý trang. **Pages**: trang **Trang** và **Cửa sổ bật lên**. Quyền View Pages là đủ để tải danh sách Trang.
- **TourBookings** và **Bookings** (cả hai đều cho đặt tour, như trang quản trị cũ): View TourBookings cho thấy các trang **Đặt tour**, **Đặt phòng hostel** và **Danh sách khách**, còn Delete TourBookings cho phép hủy, khôi phục và hoàn tiền. Tạo, đổi, xóa, xuất file đặt tour và nhận thanh toán dùng **Bookings**: Create, Update, Delete và Export.
- **Properties**: các hostel. **Gallery**: các thư viện ảnh.
- **Hangfire**: đường dẫn **Tác vụ nền**, mở trang quản lý tác vụ chạy nền.

> **Cảnh báo:** Gán quyền **Update RoleClaims** hoặc **Update UserRoles** cho một vai trò sẽ cho phép người có vai trò đó tự cấp thêm quyền cho mình hoặc người khác. Chỉ dành các quyền này cho quản lý.

## Xóa vai trò
Mở menu `⋮` ở dòng của nó và chọn **Xóa**, rồi xác nhận. Bạn chỉ xóa được vai trò không ai có: hãy bỏ vai trò đó khỏi mọi người trước.

## Liên quan
- [Gán vai trò cho nhân viên](staff/give-someone-a-role)
