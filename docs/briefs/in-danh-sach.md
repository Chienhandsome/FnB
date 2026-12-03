# Brief: In danh sách, đợt 1 (03/12/2026)

- Spec: `specs/in-danh-sach.md`. Code: `fb55ffd` (agy 1 vòng, base `cbdb66c`).
- Đã làm: hộp "Cấu hình trang in", bộ dựng dùng chung `UI/Printing/ListPrint*.cs`, nối Danh mục mặt hàng (nút In, chuột phải).
- Mẫu mặc định: `Mẫu A4 thẳng đứng` (spec không nói, agy chọn).
- Selftest: 1763 đạt, 2 đỏ có từ trước.
- Đợt 2 (`2199222`, Claude viết trực tiếp, chỉ build): bàn, khách hàng, các danh mục khác, đặt hàng, báo giá, lưới chi tiết và báo cáo dùng `DetailGridMenu`. Tiêu đề lưới chi tiết là "Danh sách"; dấu tích in "x".
- Còn: bấm tay, selftest cuối.
- Mở: A4 đứng làm số tiền gãy dòng khi tích đủ cột; muốn đổi phải sửa quy tắc chia cột trong spec.
- Chưa kiểm: bấm tay, in ra giấy, bề rộng cột lưới thật (mới thử lưới giả, xuất PDF).
