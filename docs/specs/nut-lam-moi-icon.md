# Spec: Icon cho nút Làm mới / Tải lại / Tải dữ liệu

- Trạng thái: **ĐÃ DUYỆT** (Claude tự duyệt 15/12/2026 theo workflow-agy §10.1, loại nhẹ). Chiến báo 15/12 (ảnh màn Danh mục hóa đơn hủy): "nút làm mới vẫn chưa sửa (còn nhiều màn nữa)". Bổ sung cho `docs/specs/nut-chuan-man-con-lai.md` §1.1 (Làm mới, Tải lại: icon `refresh`).
- Loại: nhẹ (chỉ hiển thị).

## 1. Yêu cầu
- Nút có chữ bắt đầu bằng "Làm mới", "Tải lại" hoặc "Tải dữ liệu" (kể cả có phím tắt như "(F5)") gán `Icon = IconCatalog.Named("refresh")`, đặt ngay sau khi tạo nút, trước lần tô theme đầu.
- Không đổi `Tag`, chữ, phím tắt, thứ tự, sự kiện. Bề rộng nút đủ chữ + icon ở 100% và 125% DPI (nút bề rộng cố định thì cộng chỗ icon như `*.ButtonRoles.cs` của việc 55).
- Ngoài phạm vi: "Tải lại TV" (TvAdminView, thao tác thiết bị), nút glyph "Làm mới" trên cây (`FilterTree`), màn cảm ứng `Touch/*`, mục menu chuột phải.

## 2. Màn còn thiếu (đo trên main `82e853b`)
`CancelledBillView` (Làm mới), `ItemSalesView`, `RevenueReportView`, `FundBalanceView` (Làm mới (F5)), `ActivityLogView`, `SalesManageView` (Tải dữ liệu), `AutoReportView`, `ReportSqlView`, `BusinessResultView`, `DailyActivityView` (Tải dữ liệu (F5)), `EInvoice/EInvoiceListView` (Tải lại (F5)), `AppFood/AppFoodOrdersPanel` (Làm mới (F5)), `AppFood/AppFoodReportPanel`, `Dialogs/PayrollPayoutDialog`, `CustomerDisplay/CustomerDisplayDialog`, `Remote/KdsScreenDialog`, `Remote/RemoteOrderView` (Làm mới).

## 3. Nghiệm thu
- [ ] Mỗi nút ở §2 có `Icon` khác null là icon `refresh`; `Tag` không đổi.
- [ ] Chữ không bị cắt ở 125% DPI (ảnh dựng các màn có preview).
- [ ] Build 0 lỗi, `Test-Rules.ps1` ĐẠT. Selftest viết kèm, chỉ chạy khi Chiến đồng ý.

## 4. Bổ sung 15/12: icon nút Thùng rác (Chiến chọn "thống nhất mọi nút")
- Icon mới `Assets/icons/empty_trash.png` (vẽ từ `flat-color-icons/svg/empty_trash.svg`, tím, 96 px); gọi `IconCatalog.Named("empty_trash")`.
- Nút chữ "Thùng rác" (`_btnTrash`) ở `UnitCatalogView`, `ProvinceCatalogView`, `BookingPurposeCatalogView`, `RoomTypeCatalogView`, `ProductTypeCatalogView`: gán icon, giữ màu trung tính (không Tag danger), bề rộng đủ chữ + icon.
- Nút nhỏ trên thanh cây `BookingListView._folderTrash` (đang là glyph `\uE777` trông như mũi tên làm mới): bỏ glyph, dùng icon `empty_trash`, giữ AccessibleName/tooltip "Thùng rác", cùng cỡ với 3 nút bên cạnh.
- [ ] Nghiệm thu: 6 nút trên có Icon `empty_trash`; Tag không đổi; không cắt chữ.

## 5. Bổ sung 15/12 (đợt 2): Chiến yêu cầu "đổi luôn nút Tải lại TV, màn cảm ứng, và mục Thùng rác trong cây của các danh mục lớn"
- **Tải lại TV** (`Tv/TvAdminView.Devices.cs` `_btnReloadDevice`, tạo qua `TvUiHelpers.MakeButton`): gán icon `refresh`, cộng chỗ icon vào bề rộng; không đổi Tag/chữ.
- **Màn cảm ứng**: `TouchButton` (Touch/TouchButton.cs) chưa có icon. Thêm thuộc tính `Icon` (Image, mặc định null): khi có thì vẽ icon (cỡ theo chiều cao nút, khoảng 45%) bên trái cụm chữ, cả cụm căn giữa; null thì vẽ y như cũ (không ảnh hưởng nút khác). Gán `refresh` cho `TouchReportForm._btnLoad` ("TẢI DỮ LIỆU"), `TouchStockForm._btnRefresh` ("REFRESH", giữ chữ như gốc), `TouchTablePickerDialog._btnRefresh` ("LÀM MỚI"). Nút đủ rộng cho chữ + icon.
- **Mục "Thùng rác" trên cây danh mục lớn**: `FilterTree.ResolveNodeIconName` đổi "Thùng rác" từ `delete_row` sang `empty_trash` (áp cho mọi cây vẽ qua FilterTree, gồm CatalogView).
- [ ] Nghiệm thu: 3 nút cảm ứng + Tải lại TV có icon refresh; mục Thùng rác trên cây hiện `empty_trash`; nút TouchButton không Icon vẽ không đổi; không cắt chữ.
