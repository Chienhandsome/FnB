# Sửa lỗi giao diện mức nhẹ (10/12/2026)

Patch `sua-giao-dien-nhe.patch`, apply trên `86d3b5b`. Đã áp và commit trên `main`. Nguồn lỗi: `soat-giao-dien.md`, mức Nhẹ.

- Đăng nhập, Chọn mẫu in: ô tích và ô chọn tròn theo bảng màu (`ThemedCheckBox`, `ThemedRadioButton`).
- Chọn mẫu in: "OK"/"Cancel" đổi thành "Chấp nhận"/"Thoát".
- Mới `Controls/ThemedNativeParts.cs` (gắn qua `ThemeApplier`): ô tích trong lưới, dòng đang chọn của cây chưa tự vẽ.

Đã kiểm: build đạt, `Test-Rules.ps1` đạt, `git apply --check` đạt; chụp ở 125% DPI, hai bảng màu (riêng đăng nhập một bảng).

Chưa làm:
- Thanh cuộn, thanh trượt TV, vùng bôi đen chữ, ô thả đang được chọn: Windows tự vẽ.
- Tab chi tiết lặp tên: cơ chế dựng tab chép từ app gốc (`DetailRepository`), chưa đối chiếu trên app gốc.
- Combo ở Phiếu thu/chi: chỉ khác nhẹ dấu mũi tên.
- Cấu hình phải cuộn dọc: cần xếp lại bố cục, nên làm việc riêng.

Chưa kiểm: bấm thử ô tích lưới, cây có ô tích, DPI 100%/150%.
