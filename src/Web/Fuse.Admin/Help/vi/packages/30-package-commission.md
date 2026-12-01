---
title: Hoa hồng gói tour và số khách tối thiểu
summary: Chọn gói tour có trả hoa hồng nhân viên riêng hay không, và mỗi tour cần bao nhiêu khách thì mới trả.
order: 30
permission: Update Packages
minutes: 3
---
Mặc định gói tour không có hoa hồng riêng: mỗi tour trong gói trả hoa hồng đặt trên giá của nó, theo quy tắc riêng của giá đó. Bạn có thể cho cả gói một mức hoa hồng cố định thay thế.

## Đặt hoa hồng riêng cho gói tour
1. Mở gói tour (**Quản lý › Tour › Gói tour**, menu `⋮`, **Sửa**).
2. Ở bước **Chi tiết**, nhập **Hoa hồng gói (mỗi khách)**, ví dụ $2. Khoản này được trả thay cho hoa hồng riêng của các tour.
  ![Bước Chi tiết với hoa hồng gói là $2.](packages-commission.png)
3. Để tắt **Vẫn trả hoa hồng gói dù tour không đạt số khách tối thiểu** nếu mỗi tour phải đạt số khách tối thiểu trước. Bật lên để luôn trả.
4. Ở bước **Tour**, có thêm hai cột. Với mỗi tour, nhập **Số khách tối thiểu** và chọn cách **Tính theo**: **Theo từng chuyến** hoặc **Mỗi ngày**. Để trống **Số khách tối thiểu** nếu không có mức tối thiểu.
5. Bấm **Lưu** ở bước cuối.

## Cách trả hoa hồng
- Hoa hồng gói chỉ được trả khi mọi tour trong gói đạt số khách tối thiểu của nó, trừ khi công tắc ở bước 3 đang bật.
- Nếu một tour không có **Số khách tối thiểu** ở đây, hệ thống dùng mức tối thiểu trên giá riêng của tour.
- Số khách được tính là tất cả khách đã đặt trên chuyến đó (hoặc ngày đó), dù ai bán.
- Để trống **Hoa hồng gói (mỗi khách)** để quay lại cách mỗi tour tự trả hoa hồng. Khi đó các cột **Số khách tối thiểu** sẽ ẩn đi, vì chúng chỉ ảnh hưởng đến hoa hồng gói.
- Hoa hồng hiện ở **Báo cáo › Đặt chỗ của nhân viên**.

> **Cảnh báo:** Các đặt chỗ đã có vẫn giữ mức hoa hồng của gói tại thời điểm đặt.

## Liên quan
- [Giá tour và hoa hồng](tours/tour-prices-and-commission)
- [Ưu đãi combo là gì?](packages/pack-incentives)
