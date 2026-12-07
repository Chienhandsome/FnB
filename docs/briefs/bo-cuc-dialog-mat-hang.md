# Bố cục dialog Mặt hàng (tab thông tin)

## Đã làm (07/12/2026)
- Lỗi: tọa độ chép từ app gốc, font/control bản mới to hơn nên nhãn cột phải đè ô nhập, nút ảnh đè ô tên, nhãn và radio bị cắt chữ.
- Dàn lại cột trong `Dialogs/ProductEditDialog.InfoLayout.cs` (mới, tách khỏi `ProductEditDialog.cs`); thêm vào `.csproj`.
- Dialog rộng hơn: `ContentWidth96` 636 → 760, chiều rộng khởi tạo 652 → 776. Chiều cao giữ nguyên.
- Lệch có chủ đích so với bảng 1.2 của spec (kích thước theo app gốc).

## Chưa kiểm
- Build khi commit: 0 lỗi (MSBuild); `Test-Rules.ps1` ĐẠT.
- Chưa xem giao diện thật ở 100% / 125% / 150% DPI; tab Định lượng và tab Khác theo chiều rộng mới.
- Chưa chạy selftest.
