# Brief: combobox thanh chân Thêm / Tải / Danh mục

Spec: `docs/specs/combo-chan-them-tai-danh-muc/` (ĐÃ DUYỆT 07/12/2026, Q1–Q5 theo mặc định).

## Đợt A (xong 07/12, commit `0e2fc01`, agy 1 vòng 708 s, Claude không tự sửa)
- `Controls/LookupCatalogLink.cs`, `LookupCombo.Footer.cs` (LookupCombo thành partial), `LookupFooterPopup.cs`: popup tự dựng có 3 nút, quyền, tooltip, F4/Alt+Xuống/Esc.
- `Dialogs/CatalogHostDialog.cs`: dialog Danh mục dùng chung (~90%, Sizable, nút Thoát).
- Gắn thử ô Nhóm mặt hàng trong `ProductEditDialog` (`ProductEditDialog.CatalogLink.cs`).
- Selftest `SelfTest.ComboFooter*.cs` (6 ca) viết nhưng CHƯA chạy (Chiến: chỉ chạy khi bảo). Build 0 lỗi, 0 cảnh báo mới.

## Chưa kiểm / cần Chiến bấm thử
- Popup: mở/đóng, click ra ngoài, mở lên trên khi sát đáy, Tab xuống 3 nút, theme, 125% DPI.
- Thêm → lưu → tự chọn nhóm mới; Tải; Danh mục (Mặt hàng) → đóng → giữ chọn.
- Tiêu đề dialog Danh mục đang là "DANH MỤC MẶT HÀNG" (từ `ProductText.FunctionName`); app gốc dùng tên màn menu ("DANH SÁCH ..."): chốt tên đúng.
- Nút thu nhỏ của dialog modal không hiện taskbar (agy ghi nhận).
- Nút chưa có biểu tượng (+, mũi tên vòng) như app gốc.

## Còn lại
- Đợt B: gắn hàng loạt các combo cột `C` ở `anh-xa-combo.md` (3 cụm). Đợt C hoãn (Q2).
