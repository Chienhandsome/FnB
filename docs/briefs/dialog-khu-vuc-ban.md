# Làm đẹp hộp Thêm/Sửa khu vực, bàn (03/12/2026)

Base `0fd525f`. Đã commit 03/12.

## Đã làm
- `Controls/FieldLayout.cs` (mới): cột nhãn đo theo chữ dài nhất, hàng cách đều.
- Hai hộp dùng FieldLayout, cao vừa nội dung (`ThemedDialog.FitTabs`).
- Sửa lỗi cũ: thanh Phím tắt/Trước/Sau/Xóa đè lên dải tab.
- Tách `AreaEditDialog`, `RoomEditDialog` thành partial (Layout, Data, Actions).

## Đã kiểm
- Selftest 1734 đạt, 0 lỗi (bản chép DB), chạy TRƯỚC khi tách file.
- Sau khi tách: build đạt; selftest chưa chạy lại (Chiến dặn gộp chạy lúc khác).
- Ảnh dựng ở 100% DPI, chế độ thêm mới, `CoTienGio = 0`.

## Chưa kiểm
- Nhóm "Giá theo giờ" (CoTienGio = 1), tab phụ, DPI 125/150%.
- Viền combo và ô nhập kiểu mới thuộc đợt ST2 của `specs/style-chung.md`, chưa làm.
