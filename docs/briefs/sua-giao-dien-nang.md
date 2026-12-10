# Sửa lỗi giao diện nặng (10/12/2026)

Patch `sua-giao-dien-nang.patch`, apply trên `ebd7bfa` (12 file). Đã áp vào thư mục chính và commit trên `main`. Nguồn lỗi: `soat-giao-dien.md`, mức Nặng.

- Nhóm khách hàng: ô tỉ lệ giảm giá chồng nhau do xét `Box.Visible` khi form chưa hiện; thay bằng cờ `RateRow.Shown`.
- Mặt hàng: thanh tab bị che do thứ tự dock (`_tabs.BringToFront`); nới nhãn tab Khác; tiêu đề lưới định lượng cao 44.
- Nhập Excel (báo giá, kiểm kê): đặt bề rộng `filePanel` trước khi neo.
- 7 hộp bị cắt đáy: chiều cao trong constructor tính cả đầu và chân hộp; dùng `FitBody` theo chiều cao nội dung.

Đã kiểm: build đạt, `Test-Rules.ps1` đạt (cảnh báo `ProductEditDialog.cs` 1650 → 1651 dòng), `git apply --check` đạt,
chụp lại 11 hộp ở Cam Nắng, 125% DPI. Không chạy selftest.
Chưa kiểm: DPI 100%/150%, Xanh Biển, thao tác thật (bấm "Chọn tệp...", lưu tỉ lệ giảm giá, chuyển tab).
Còn lại: lỗi vừa và nhẹ trong `soat-giao-dien.md`.
