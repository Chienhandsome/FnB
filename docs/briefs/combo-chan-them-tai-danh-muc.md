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

## Đợt B cụm 2 (commit 080d8e8)
- 18 combo / 8 danh mục: Kho (Purchase, StockDocument x2 cùng key, StockTake, Area, Store), Cửa hàng (Warehouse, DebtCollect), Khu vực (Room), Phòng/Bàn (RepairNotice), Ca (Employee), Ngân hàng (Payment, DebtCollect, Refund, Purchase), Lý do thu chi (DebtCollect, Refund), Phương thức đặt (Booking).
- `CatalogHostDialog` thêm ctor/`ShowForControl` để chứa `BookingListView`; `TableService.LoadBankAccounts`; quyền Ngân hàng qua `VoucherRules.CanBankAccountCatalog`; Khu vực dùng quyền Phòng/Bàn.
- Không gắn: Icon/Template (Area, Store), Nhóm/Loại/Bảng giá (Room), RoomType (Repair), Purpose (Booking).
- Selftest `SelfTest.ComboFooterB2*.cs` viết, chưa chạy. Build 0 lỗi.
- Cần thử tay: Danh mục Phương thức đặt (mở BookingListView), 2 combo Kho trong Phiếu chuyển kho nạp lại cùng nhau, Ngân hàng ở Thanh toán/Hoàn cọc.

## Đợt B cụm 3
- Gắn nốt `ProductQuickAddDialog._cboCommonGroup` (Nhóm mặt hàng) qua `CatalogLinks.ProductGroups`; Tải nạp lại snapshot. Làm tay, không qua agy; chưa có selftest, chưa test tay.

## Còn lại
- Đợt C hoãn (Q2). Hết combo C.

## Bổ sung PhieuThuDialog (07/12, patch)
- Bảng ánh xạ bỏ sót `PhieuThuDialog` (phiếu thu/chi, 6 ô khai báo không có `= new`). Gắn thanh chân cho `_employee`, `_customer`, `_supplier`, `_bank`, `_store`, `_reason` qua `CatalogLinks`; Tải dùng chung hàm nạp với lúc mở hộp (lý do thu/chi lọc theo loại phiếu, cửa hàng theo quyền người dùng). Đã thêm vào `anh-xa-combo.md`.
- Patch `patches/phieuthu-combo-chan.patch`, apply trên `5679ff57e46c0a06484ad5c355b99792194aeb79` (`git apply --check` đạt trên bản sạch và cả thư mục chính). MSBuild 0 lỗi, Test-Rules ĐẠT. Làm tay, không qua agy.
- Chưa kiểm: chưa có selftest, chưa bấm tay (Thêm lý do ở phiếu chi rồi Tải; ô Ngân hàng khi tắt Chuyển khoản; các chế độ tạm ứng/lương/thẻ trả trước).

## Selftest (07/12, Chiến bảo chạy)
- Nhóm ComboFooter, B1, B2, B3 chạy trên `55c8e99`, bản chép DB: 16/16 đạt (gồm 2 ca live bấm Tải thật). Ca selftest PhieuThuDialog: `SelfTest.ComboFooterB4.cs` (4 ca: thu/chi admin, thu chỉ xem, ô Lý do Tải theo loại phiếu), patch `patches/phieuthu-combo-selftest.patch` trên `55c8e99`; chạy riêng 4/4 đạt, thử làm hỏng hàm nạp thì ca bắt được.

## Sửa lỗi bấm ra ngoài làm app lặn xuống (11/12, base `ee7e2d3`)
- `LookupFooterPopup`: không còn `Hide()` ngay trong `Deactivate` (đợi bằng `BeginInvoke`); khi đóng bằng chọn mục/Esc/nút chân thì kích hoạt lại form chủ trước khi ẩn.
- Build 0 lỗi (ra thư mục tạm, app đang mở), Test-Rules ĐẠT. Làm tay, không qua agy, không chạy selftest.
- Chưa kiểm: chưa tái hiện lỗi và chưa bấm thử bản sửa (bấm ra ngoài, bấm lại mũi tên, chọn mục, Esc, 3 nút).

## Gắn nốt combo còn lại (20/12, base `5855918`)
- Gắn thanh chân cho: `GiftVoucherEditDialog._partner` (nạp từ DKHACHHANG, dùng `CatalogLinks.Customers`); `ProductQuickAddDialog._cboCommonUnit`, `_cboCommonBigUnit` (`CatalogLinks.Units`, Tải nạp lại snapshot); `ServiceOpenItemDialog._cboUnit` (thêm tham số tùy chọn `reloadUnits`, hai nơi gọi truyền `LoadUnits`).
- Chưa gắn vì bản mới chưa có danh mục/dialog Thêm-Sửa: Lý do thưởng phạt (DLYDOTHUONGPHAT), Nhóm hiển thị bàn (DNHOMHIENTHI), Bảng giá, Mẫu in, Hàng ký gửi. Cố ý không gắn: bộ lọc, `_icon`, `_drinkType`, `_cboCommonType`, `_returnSource`.
- Build 0 lỗi (ra thư mục tạm), Test-Rules ĐẠT. Làm tay, không qua agy, không chạy selftest. Chưa bấm thử, chưa commit.

## Ô lọc (20/12)
Chiến chốt: ô lọc danh mục cũng có thanh chân. Đã gắn 3 ô `LookupCombo`: `BookingListView._customer`, `QuoteListView._customer` (Khách hàng), `PurchaseListView._supplier` (Nhà cung cấp). Mục rỗng "Tất cả" không cho Sửa (`CatalogLinks.ForFilter`). Chưa bấm thử. Còn lại: các ô lọc là `ComboBox` thường (cửa hàng, thu ngân, nhân viên, kho...) cần đổi sang `LookupCombo` trước khi gắn.
