# Brief: Nhập Excel vào đơn đặt hàng (nhap-excel.md đợt 1, 03/12/2026)

- Commit `99f43c7` (agy neon-high r1 548 giây; r2 neon-medium sửa lỗi biên dịch trong selftest). Base `f5d3851`.
- Dùng lại hộp và luật nhập của Báo giá; tính tiền qua `BookingRules`. Selftest 1712/0 -> 1720/0.
- **Chiến cần biết:** khi bật "Sử dụng mã hàng", file do nút Xuất excel tạo ra không có cột Mã hàng nên không nhập lại được ngay (tiêu chí §2.3.1 chỉ đạt khi tắt mã hàng).
- Chưa kiểm: bấm tay trên app thật (hộp chọn file thật). Không chụp ảnh vì không đổi giao diện; hộp nhập giữ tiêu đề của Báo giá.
