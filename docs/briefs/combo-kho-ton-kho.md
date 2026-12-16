# Brief: thanh chân cho ô Kho ở Tồn kho và Tồn nhiều kho

16/12/2026, base `385a712`, chưa commit. Claude sửa trực tiếp (việc nhỏ, không qua agy).

## Đã làm
- `InventoryView`: ô Kho đổi từ `ComboBox` sang `LookupCombo` (vẫn chỉ chọn, không gõ), gắn `CatalogLinks.Warehouses`: Thêm / Sửa / Tải / Danh mục.
- Sau Thêm, Sửa, Tải, Danh mục: nạp lại lưới; kho đang chọn bị xóa thì về mục mặc định.
- `LookupCatalogLink.CanEditItem` (mới): "Tất cả các kho" làm nút Sửa mờ.
- Ghi thêm một dòng vào `docs/specs/combo-chan-them-tai-danh-muc/index.md`.

## Đã kiểm
- MSBuild ra thư mục tạm (app đang chạy): đạt. `Test-Rules.ps1`: ĐẠT. Selftest: chưa chạy.

## Chưa kiểm
- Chưa mở app bấm thử: popup, 4 nút, độ rộng trong khung lọc hẹp, theme, 125% DPI.
