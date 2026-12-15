# Spec: Nút theo chuẩn ở các màn còn lại (việc 55)

- Trạng thái: **ĐÃ DUYỆT** (Claude tự duyệt 15/12/2026 theo workflow-agy §10.1, loại nhẹ). Chiến giao 15/12: "đưa các màn khác về theo thanh nút của Danh mục mặt hàng và cột nút dọc của Sử dụng dịch vụ" (`temp/fix.md` việc 55). Mặc định đã áp: chỉ đổi màu nút (`Tag`) và icon, không đổi chữ, phím tắt, thứ tự, bố cục hay hành vi.
- Loại: nhẹ (chỉ hiển thị, không đụng tiền, kho, quyền, xóa dữ liệu).
- Tiền lệ: `docs/specs/nut-chuan-man-kho.md` (3 nhóm đã xong: kho phiếu, tồn kho, danh sách phiếu ở Hoạt động).

## 1. Chuẩn
### 1.1 Thanh nút ngang (Danh mục mặt hàng, `CatalogView.StyleV8.cs` `InitStyleV8`/`SetRole`)
| Nút (chữ chứa) | `Tag` | Icon (`IconCatalog.Named`) |
|---|---|---|
| Thêm, Thêm mới, Thêm dòng | `add` | `plus` |
| Sửa, Chỉnh sửa | `edit` | `view_details` |
| Xóa, Xóa dòng, Xóa lưu vết | `danger` | `delete_row` |
| Xuất excel / Xuất Excel (mọi biến thể) | `excel` | `export` |
| Nhập excel / Nhập từ excel | `excel` | `import` |
| In, In danh sách, In mã vạch | `print` | `print` |
| Làm mới, Tải lại | giữ màu hiện có, bỏ `primary` nếu có | `refresh` |
| Nút khác (Lọc, Lưu, Cập nhật, Chi lương, Tặng/giảm điểm, Tải dữ liệu, Xem trước, Bảng dữ liệu, Thùng rác…) | giữ nguyên | giữ nguyên |

### 1.2 Cột nút dọc (Sử dụng dịch vụ, `SalesActionColumnStyle.ConfigureButton`)
Đã áp cho Sử dụng dịch vụ và Quản lý bán hàng (việc 81). Khảo sát 15/12 trên main `a0b7eb3`: không còn màn desktop nào khác có cột nút dọc kiểu này (màn cảm ứng `Touch/*` có kiểu nút riêng, ngoài phạm vi). Spec này không đổi phần cột dọc.

## 2. Màn lệch chuẩn (đo trên main `a0b7eb3`: có từ 3 nút, không nút nào có `Tag` vai trò hay icon)
- **Nhóm 1, danh mục nhỏ và màn danh sách** (`nut-chuan-man-con-lai-1`):
  - Danh mục nhỏ (Thêm (Insert), Sửa (F4)/Chỉnh sửa (F4), Xóa (Del), Tải lại (F5)/Làm mới (F5), Thùng rác): `UnitCatalogView`, `ProvinceCatalogView`, `BookingPurposeCatalogView`, `RoomTypeCatalogView`, `ProductTypeCatalogView`.
  - `LoyaltyView`: Thêm (đang `primary`), Sửa, Xóa, 3 nút Xuất excel, Làm mới (F5). Giữ: Lọc (F3), Tặng/giảm điểm.
  - `PayrollView`: Thêm (đang `primary`), Xóa, Tải lại. Giữ: Cập nhật, Chi lương, các nút chấm công "0. Xóa", "1. Đi làm", "2. Nghỉ có phép", "3. Nghỉ không phép" (là phím chấm công, không phải xóa dữ liệu).
  - `OpeningDebtView`: Xuất excel, Làm mới (F5). Giữ: Lưu (Ctrl+L).
  - `AutoReportView`, `ReportSqlView`: In, Xuất Excel. Giữ: Tải dữ liệu (F5), Xem trước, Bảng dữ liệu.
  - `BarcodePanel`: Thêm, Xóa, Xuất excel, In (đang `primary`). Giữ nút "×" đóng khung.
  - `OrderControlView`: 2 nút Xuất Excel. Giữ: Xem (F5).
  - `ActivityLogView`: Xóa lưu vết. Giữ: Tất cả thao tác, Theo hóa đơn, Tải dữ liệu.
- **Nhóm 2, thanh nút dòng chi tiết trong hộp phiếu** (`nut-chuan-man-con-lai-2`): chỉ thanh nút trên lưới dòng chi tiết; thanh điều hướng trên cùng (Phím tắt ▾, Trước, Sau, Tạo mới, Xóa) và thanh đáy (Lưu, Đóng…) đã theo chuẩn hộp, không đổi.
  - `BookingEditDialog`: Thêm, Xóa dòng (F8), Nhập từ excel, Xuất excel. Giữ: Đặt tiền trước, Chọn (F8).
  - `QuoteEditDialog`: Thêm, Xóa dòng (F8), Nhập Excel, Xuất excel.
  - `PurchaseEditDialog`, `StockDocumentEditDialog`: Thêm, Xóa dòng (F8), Xuất excel.
  - `StockTakeEditDialog`: Thêm, Xóa dòng (F8), Nhập từ excel, Xuất excel. Giữ: Mặt hàng chưa kiểm kê.
  - `AreaEditDialog`: Thêm dòng (F4), Xóa dòng (F8).

Ngoài phạm vi: hộp cấu hình (ConfigDialog, EInvoiceConfigView, AppFoodConfigPanel, RolesPanel, ToolbarCustomizeDialog, TemplateEditorView), PaymentDialog, LookupFooterPopup, màn cảm ứng.

## 3. Yêu cầu
- Gán `Tag` và icon theo bảng §1.1 cho đúng các nút liệt kê ở §2. Nút ghi "Giữ" và nút không có trong bảng giữ nguyên.
- Đặt ngay sau khi tạo nút (khai báo field hoặc constructor), trước lần tô theme đầu, để `ThemeApplier.ApplyButton` tô đúng màu; đổi bảng màu lúc chạy vẫn đúng. Màn tự tô nút bằng tay (gọi `ApplyButton(b, t, "primary")` hoặc tương tự) thì sửa chỗ đó để dùng `Tag` của nút.
- Bề rộng nút phải đủ chữ khi có icon (không cắt chữ ở 1366×768, 100% và 125% DPI). Màn đã có `ToolbarFit` thì để nó tính; màn đặt bề rộng cố định thì cộng thêm chỗ cho icon như cách nhóm 2 của `nut-chuan-man-kho` (`InventoryView.ApplyToolbarButtonRoles`).
- Không đổi chữ, phím tắt, thứ tự, trạng thái bật/tắt, quyền, sự kiện.
- File mới ≤ 500 dòng; file cũ đã quá 500 dòng thì đặt phần mới vào file partial riêng nếu thêm quá vài dòng.

## 4. Nghiệm thu
- [ ] Mỗi nút ở §2: Thêm tô `ThemeTokens.RoleAdd`, Sửa `RoleEdit`, Xóa `Danger`, Xuất/Nhập excel `RoleExcel`, In `RolePrint` (kiểm `FillColor` thật sau khi tô theme, không chỉ `Tag`).
- [ ] Các nút ở §2 có `Icon` khác null.
- [ ] Đổi sang bảng màu khác: màu nút đổi theo token của bảng mới.
- [ ] Chữ nút không bị cắt (bề rộng ≥ bề rộng đo của chữ + icon).
- [ ] Nút "Giữ" không đổi `Tag` và không có icon mới.
- [ ] Build 0 lỗi, `tools/check/Test-Rules.ps1` ĐẠT. Selftest viết kèm, chỉ chạy khi Chiến đồng ý.
