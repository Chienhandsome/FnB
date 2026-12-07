# Brief: combobox thanh chân Thêm / Tải / Danh mục

Spec: `docs/specs/combo-chan-them-tai-danh-muc/` (ĐÃ DUYỆT 07/12/2026, Q1–Q5 theo mặc định).

## Đợt A (xong 07/12, commit `0e2fc01`, agy 1 vòng 708 s, Claude không tự sửa)
- `Controls/LookupCatalogLink.cs`, `LookupCombo.Footer.cs` (LookupCombo thành partial), `LookupFooterPopup.cs`: popup tự dựng có 3 nút, quyền, tooltip, F4/Alt+Xuống/Esc.
- `Dialogs/CatalogHostDialog.cs`: dialog Danh mục dùng chung (~90%, Sizable, nút Thoát).
- Gắn thử ô Nhóm mặt hàng trong `ProductEditDialog` (`ProductEditDialog.CatalogLink.cs`).
- Selftest `SelfTest.ComboFooter*.cs` (6 ca) viết nhưng CHƯA chạy (Chiến: chỉ chạy khi bảo). Build 0 lỗi, 0 cảnh báo mới.

## Đợt B cụm 1 (xong 07/12, commit `2fbfdb3`, agy 2 lượt cùng hội thoại, Claude tự sửa 1 lần: tách file test >500 dòng, đổi CRLF)
- 21 combo gắn liên kết: Khách hàng (Booking, LoyaltyPoint, Quote, Payment, SalesManageView, ServiceOrderView), Nhóm KH, Nhân viên (7), NCC (2), Thẻ trả trước, Nhóm NCC/voucher/thẻ/wifi.
- Lớp dùng chung `Dialogs/CatalogLinks.cs` (+ `CatalogKeys`), mỗi lớp có `*.CatalogLink.cs`; thêm `TableService.LoadEmployees()` (chỉ đọc).
- Không gắn: ô `?` (GiftVoucher `_partner`, Customer `_province`, RepairNotice `_roomType`, RewardPenalty `_reason`) và bộ lọc.
- Selftest `SelfTest.ComboFooterB1*.cs` viết, chưa chạy. Build 0 lỗi, 0 cảnh báo mới.
- Kiểm phạm vi báo DATA.fdb/DATA_APPFOOD.FDB đổi: Chiến xác nhận do chạy app (báo động giả). agy 1.5.25: lệnh có ký tự `|` trong mẫu tìm bị từ chối.

## Chưa kiểm / cần Chiến bấm thử
- Popup: mở/đóng, click ra ngoài, mở lên trên khi sát đáy, Tab xuống 3 nút, theme, 125% DPI.
- Thêm → lưu → tự chọn nhóm mới; Tải; Danh mục (Mặt hàng) → đóng → giữ chọn.
- Tiêu đề dialog Danh mục đang là "DANH MỤC MẶT HÀNG" (từ `ProductText.FunctionName`); app gốc dùng tên màn menu ("DANH SÁCH ..."): chốt tên đúng.
- Nút thu nhỏ của dialog modal không hiện taskbar (agy ghi nhận).
- Nút chưa có biểu tượng (+, mũi tên vòng) như app gốc.

## Còn lại
- Đợt B cụm 2 (Kho, Cửa hàng, Khu vực, Phòng/Bàn, Ca, Ngân hàng, Lý do thu chi, Phương thức đặt phòng) và cụm 3 nếu còn. Đợt C hoãn (Q2).
