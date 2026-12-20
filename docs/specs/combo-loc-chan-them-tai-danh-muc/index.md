# Ô lọc và combo thường: thanh chân 4 nút cho danh mục

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 20/12/2026, Q1 và Q2 theo đề xuất; giao agy)
- Nối tiếp [`combo-chan-them-tai-danh-muc`](../combo-chan-them-tai-danh-muc/index.md). Chiến chốt 20/12: mọi combo liên quan danh mục đều có thanh nút Thêm / Sửa / Tải / Danh mục, kể cả ô lọc.

## Bối cảnh

Đợt trước gắn thanh chân cho mọi `LookupCombo` có danh mục, kể cả 3 ô lọc (Khách hàng ở Đặt phòng và Báo giá, Nhà cung cấp ở Nhập kho; đã code, chờ commit). Còn lại các ô là `ComboBox` thường (`System.Windows.Forms`): thanh chân chỉ chạy trên `LookupCombo` nên phải đổi kiểu ô rồi mới gắn.

## Phạm vi: LÀM (23 ô, 4 danh mục)

Mỗi ô: đổi `ComboBox` thành `LookupCombo`, giữ nguyên cách nạp, cách lọc và mục đầu "Tất cả"; gắn `CatalogLink` từ `CatalogLinks.*` (đã có sẵn), bọc `CatalogLinks.ForFilter(...)` khi ô có mục rỗng "Tất cả" đầu danh sách (mục đó không cho Sửa).

| Danh mục | `CatalogLinks.` | Ô (file: biến) |
|---|---|---|
| Cửa hàng (10) | `Stores` | `AppFood/AppFoodConfigPanel`: `_store`, `_receiveStore`; `AppFood/AppFoodReportPanel`: `_store`; `BusinessResultView`: `_cboStore`; `DailyActivityView`: `_cboStore`; `EInvoice/EInvoiceListView`: `_store`; `FundBalanceView`: `_store`; `ItemSalesView`: `_cboStore`; `RevenueReportView`: `_cboStore`; `VoucherListView`: `_store` |
| Kho hàng (5) | `Warehouses` | `OpeningStockView`: `_warehouse`; `PurchaseListView`: `_warehouse`; `StockDocumentListView`: `_sourceWarehouse`, `_destWarehouse`; `StockTakeListView`: `_warehouse` |
| Nhân viên (7) | `Employees` | `PurchaseListView`: `_importEmployee`; `StockDocumentListView`: `_exportEmployee`, `_importEmployee`; `SalaryAdvanceListView`: `_employee`; `CatalogView.RewardPenalty`: `_cboRpEmp`; `Dialogs/UserEditDialog`: `_emp`; `Touch/TouchUserEditForm`: `_emp` |
| Khu vực (1) | `Areas` | `Tv/TvDeviceEditDialog`: `_cboArea` |

## Phạm vi: KHÔNG LÀM, và lý do

| Ô | Lý do |
|---|---|
| `DailyActivityView._cboCashier`, `ServiceStatsDialog._cboUser`, `ActivityLogView._cboAccount`, `UserEditDialog._group`, `TouchUserEditForm._group` | Người dùng và Nhóm người dùng chưa có `CatalogLinks.*` (cần danh mục dạng hộp riêng, spec khác) |
| `PurchaseEditDialog`, `StockDocumentEditDialog`, `StockTakeEditDialog`: `_cboAddUnit` | Danh sách là đơn vị của mặt hàng đang thêm, không phải cả danh mục Đơn vị tính |
| `InventoryView._productType`, `CatalogView.Promotion` (loại, trạng thái), `CashReasonEditDialog` (loại), `EInvoice` (nhà cung cấp, ký hiệu, thuế), `AppFood` (sàn, loại, trạng thái), `PurchaseEditDialog._cboPayMethod`, cột Excel, máy in, mẫu in, font | Giá trị cố định hoặc cấu hình, không phải bản ghi danh mục |
| `AppFoodMappingPanel._product`, `AppFoodOrderDialog._pick` | Chọn mặt hàng để ánh xạ, không phải ô lọc danh mục; danh sách rất dài |
| `CatalogFilterPanel.Choice`, `DynamicForm` (`ComboBox` ở dòng 335), `AutoReportView.Filters`, `ReportSqlView` | Ô sinh động theo cấu hình; gắn được khi biết danh mục (đợt sau) |
| Cột combo trong lưới (`DataGridViewComboBoxColumn`/`Cell`) | Khác cơ chế; không thuộc đợt này |
| `ImageCombo` | Chiến đã loại |
| Bảng giá, Mẫu in, Hàng ký gửi, Nhóm phòng/bàn | Chưa có danh mục (xem `anh-xa-combo.md`) |

## Quy tắc đổi kiểu (để không vỡ nghiệp vụ)

1. Đổi khai báo sang `LookupCombo` và nạp bằng `SetItems(IList<LookupItem>)`; ô đang nạp bằng `Items.Add(new LookupItem ...)` thì giữ nguyên các mục, chỉ đổi cách nạp khi cần cho thanh chân tải lại được (`CatalogLink.LoadItems` trả đủ danh sách gồm mục "Tất cả").
2. Mã đọc `SelectedItem as LookupItem`, `SelectedIndex`, `SelectedIndexChanged` đang dùng phải còn chạy đúng; `LookupCombo` kế thừa `ComboBox`, ưu tiên không đổi các dòng này.
3. Ô lọc đang tự lọc khi đổi lựa chọn: nạp lại bằng nút Tải không được làm lưới nạp lại thừa nhiều lần (dùng cờ `_loading` sẵn có của view).
4. Ô lọc theo cửa hàng/kho được phép của người dùng (`_allowedWarehouses`, cửa hàng theo quyền): `LoadItems` phải trả đúng tập đó, không trả toàn bộ.
5. Thuộc tính `...ComboForTest` giữ kiểu trả về `ComboBox` (để selftest cũ vẫn biên dịch).
6. Mỗi file `.cs` tối đa 500 dòng; file đã quá 500 chỉ được dài thêm tối thiểu.

## Acceptance criteria

- [ ] 23 ô trong bảng "LÀM" mở danh sách xổ có thanh chân 4 nút; combo cùng danh mục trong một màn nạp lại cùng nhau.
- [ ] Mục "Tất cả" (Id rỗng) không cho Sửa; Thêm, Tải, Danh mục chạy bình thường.
- [ ] Không có quyền Thêm/Sửa/Xem danh mục thì nút tương ứng bị vô hiệu như các combo đã gắn.
- [ ] Chọn một mục thì lọc lưới đúng như trước; Tải xong giữ lựa chọn đang có (hoặc về "Tất cả" nếu mục đã vào thùng rác).
- [ ] Ô giới hạn theo quyền cửa hàng/kho vẫn chỉ hiện các mục được phép sau khi Tải.
- [ ] Build 0 lỗi; `tools/check/Test-Rules.ps1` ĐẠT; selftest hiện có không xấu đi (chạy khi Chiến đồng ý).
- [ ] Mỗi nhóm danh mục có ít nhất một ca selftest kiểm ô có `CatalogLink` đúng `CatalogKey` và mục "Tất cả" không sửa được.

## Kế hoạch implement

Giao `agy`, một chức năng, `-Model gemini-4-neon-high`, 4 lượt nhỏ theo bảng (Cửa hàng, Kho, Nhân viên, Khu vực) hoặc một lượt nếu agy làm kịp. Điều kiện trước: commit và push phần gắn 3 ô lọc (`CatalogLinks.ForFilter`) lên `main` để worktree có hàm này.

## Rủi ro / câu hỏi mở

- **Q1.** Đổi `ComboBox` thành `LookupCombo` đổi giao diện danh sách xổ (kiểu theme) ở các màn báo cáo; chấp nhận? Đề xuất: có, cùng kiểu với các ô đã gắn.
- **Q2.** `UserEditDialog._emp` và `TouchUserEditForm._emp` là ô chọn nhân viên để gắn tài khoản; nút Thêm/Sửa nhân viên ngay trong hộp tài khoản có hợp lý? Đề xuất: giữ (cùng mẫu `CustomerEditDialog._employee`).
- Mã mới ở `AppFood`, `Touch`, `Tv` chưa thuộc màn nào đã chụp thử; cần Chiến bấm thử sau khi giao.
