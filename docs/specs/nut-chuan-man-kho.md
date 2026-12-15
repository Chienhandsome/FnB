# Spec: Nút theo chuẩn ở các màn kho

- Trạng thái: **ĐÃ DUYỆT** (Claude tự duyệt 15/12/2026 theo workflow-agy §10.1, loại nhẹ; Chiến giao 14/12 tối, `docs/work/yeu-cau-14-12-toi.md` #3: "liệt kê màn lệch chuẩn, chia nhóm, giao agy từng nhóm"). Mặc định đã áp: chỉ đổi kiểu nút, không đổi chữ, phím tắt, thứ tự, bố cục hay hành vi.
- Loại: nhẹ (chỉ hiển thị, không đụng tiền, kho, quyền, xóa dữ liệu).

## 1. Chuẩn (đã có ở danh mục, `CatalogView.StyleV8.cs` `InitStyleV8`)
Nút trên thanh công cụ mang màu theo việc qua `Tag` (`ThemeApplier.RoleColor`) và icon qua `IconCatalog.Named`:

| Nút | `Tag` | Icon |
|---|---|---|
| Thêm mới | `add` | `plus` |
| Chỉnh sửa | `edit` | `view_details` |
| Xóa | `danger` | `delete_row` |
| Xuất excel | `excel` | `export` |
| In / In danh sách | `print` | `print` |
| Làm mới | (giữ cam) | `refresh` |
| Lọc, Tổng, Lưu | (giữ cam, không icon) | — |

## 2. Màn lệch chuẩn (đo trên main `f124920`, ảnh render 15/12)
Các màn kho đang để mọi nút cam, "Thêm mới" dùng `Tag = "primary"` (không phải màu Thêm), không icon.

- **Nhóm 1, danh sách phiếu kho** (`nut-chuan-kho-phieu`): `PurchaseListView` (Nhập kho), `StockDocumentListView` (Xuất khác và Chuyển kho, cùng một lớp), `StockTakeListView` (Kiểm kê). Mỗi màn 8 nút: Lọc, Thêm mới, Chỉnh sửa, Xóa, In, Xuất excel, Tổng, Làm mới.
- **Nhóm 2, tồn kho** (`nut-chuan-kho-ton`): `InventoryView` (Lọc, In danh sách, Xuất excel, Làm mới (F5) đang `Tag = "primary"`), `OpeningStockView` (Lưu, Xuất excel, Làm mới (F5)).

- **Nhóm 3, danh sách phiếu ở Hoạt động** (`nut-chuan-hoat-dong`, Chiến giao 15/12 "làm tiếp các danh sách phiếu ở Hoạt động luôn"): `BookingListView` (Lọc, Thêm mới, Chỉnh sửa, Xóa, Xuất excel, In, Tổng, P.tích), `QuoteListView`, `SalaryAdvanceListView` (không có In), `VoucherListView` (8 nút như nhóm 1), `DebtListView` (chỉ Xuất excel và Làm mới (F5) theo bảng; nút thu/trả nợ `_btnAction` và "Trả nợ theo phiếu" giữ `primary` vì là thao tác tiền, không đổi).

Đã làm: nhóm 1 main `35f08fb`, nhóm 2 main `392cde1` (cách làm mẫu cho nhóm sau: `ApplyToolbarButtonRoles`, cộng bề rộng icon, `Controls/ToolbarFit.cs`).

## 3. Yêu cầu
- Gán `Tag` và icon theo bảng §1 cho các nút của màn trong nhóm. Nút không có trong bảng giữ nguyên.
- Đặt ngay sau khi tạo nút (khai báo field hoặc constructor), trước lần tô theme đầu, để `ThemeApplier.ApplyButton` tô đúng màu; đổi bảng màu lúc chạy vẫn đúng.
- Bề rộng nút phải đủ chữ khi có icon (không cắt chữ ở 1366×768, 100% và 125% DPI).
- Không đổi chữ, phím tắt, thứ tự, trạng thái bật/tắt, sự kiện.

## 4. Nghiệm thu
- [ ] Mỗi màn trong nhóm: nút Thêm mới tô `ThemeTokens.RoleAdd`, Chỉnh sửa `RoleEdit`, Xóa `Danger`, Xuất excel `RoleExcel`, In `RolePrint` (kiểm `FillColor` thật sau khi tô theme, không chỉ `Tag`).
- [ ] Các nút trên có `Icon` khác null.
- [ ] Đổi sang bảng màu khác: màu nút đổi theo token của bảng mới.
- [ ] Chữ nút không bị cắt (bề rộng ≥ bề rộng đo của chữ + icon).
