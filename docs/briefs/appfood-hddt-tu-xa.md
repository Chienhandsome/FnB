# AppFood, HĐĐT, Từ xa (03/12/2026)

Spec: `docs/specs/appfood-hddt-tu-xa.md`. Base `55f6694`. Đã commit 03/12.

## Đã làm
- `Shell/ExtraMenu.cs` (mới); `MainForm` cho bấm nút menu không có mục con; `ToolbarLayout` nhận nút đó.
- `ThemedMenuStrip`: tự thu gọn theo bề ngang; thêm biểu tượng trong `IconCatalog`.

## Đã kiểm
- Build đạt; ảnh dựng 1280/1366/1600: đủ 13 mục menu.

## Chưa kiểm / lưu ý
- Chưa bấm tay (mở tab, xổ HĐĐT); DPI 125/150%; không chạy selftest.
- Thẻ hóa đơn chia 2 cột (`QuickAccessCard.Columns`): banner hiện lại ở 1366x768; 1280x768 (3 cột thẻ) vẫn phải cuộn.
