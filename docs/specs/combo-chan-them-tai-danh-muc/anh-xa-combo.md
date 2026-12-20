# Ánh xạ combo → danh mục

Suy từ tên biến và hàm nạp trong code ngày 07/12 (76 khai báo `LookupCombo`, 44 file). Bổ sung 07/12: `PhieuThuDialog` (6 ô khai báo không có `= new`, lần quét đầu bỏ sót). **Cột "Chắc?"**: `C` = danh mục có sẵn trong bản mới và tên khớp; `?` = đoán theo tên, cần Chiến hoặc app gốc xác nhận trước khi làm. Combo không có trong bảng và không phải bộ lọc → không hiện thanh chân.

Thêm = dialog Thêm mới của danh mục (lớp `*EditDialog` tương ứng); Danh mục = `CatalogView` của danh mục (chế độ tương ứng).

| Danh mục đích | Combo (file: biến) | Chắc? |
|---|---|---|
| Khách hàng | BookingEditDialog: `_customer`; LoyaltyPointDialog: `_customer`; QuoteEditDialog: `_customer`; PaymentDialog: `_cboCustomer`; SalesManageView: `_cboCustomer`; ServiceOrderView: `_cboCustomer`; PhieuThuDialog: `_customer` | C (ví dụ chuẩn: Sử dụng dịch vụ) |
| Nhóm khách hàng | CustomerEditDialog: `_group` | C |
| Nhân viên | CustomerEditDialog: `_employee`; PaymentDialog: `_cboEmployee`; PurchaseEditDialog: `_employee`; RepairNoticeEditDialog: `_employee`; RewardPenaltyEditDialog: `_employee`; StockDocumentEditDialog: `_exportEmployee`, `_importEmployee`; PhieuThuDialog: `_employee` | C |
| Thẻ trả trước | CustomerEditDialog: `_prepaidCard` | C |
| Nhà cung cấp | PurchaseEditDialog: `_supplier`; StockDocumentEditDialog: `_supplier`; GiftVoucherEditDialog: `_partner`; PhieuThuDialog: `_supplier` | C, riêng `_partner` là `?` |
| Nhóm mặt hàng | ProductEditDialog: `_group`; ProductQuickAddDialog.CommonProps: `_cboCommonGroup` | C |
| Nhóm voucher / Nhóm thẻ / Nhóm NCC / Nhóm wifi | GiftVoucherEditDialog `_group`; PrepaidCardEditDialog `_group`; SupplierEditDialog `_group`; WifiPasswordEditDialog `_group` | C |
| Kho hàng | PurchaseEditDialog `_warehouse`; StockDocumentEditDialog `_sourceWarehouse`, `_destWarehouse`; StockTakeEditDialog `_warehouse`; AreaEditDialog `_warehouse`; StoreEditDialog `_warehouse` | C |
| Cửa hàng | WarehouseEditDialog `_store`; CustomerDebtCollectDialog `_store`; PhieuThuDialog `_store` | C |
| Khu vực | RoomEditDialog `_area` | C |
| Loại phòng | RoomEditDialog `_type`; RepairNoticeEditDialog `_roomType` | `?` (spec [`danh-muc-loai-phong`](../danh-muc-loai-phong/index.md)) |
| Phòng/Bàn | RepairNoticeEditDialog `_room` | C |
| Nhóm phòng/bàn | RoomEditDialog `_group` | `?` |
| Ca làm việc | EmployeeEditDialog `_shift` | C |
| Tài khoản ngân hàng | PaymentDialog `_cboBank`; CustomerDebtCollectDialog `_bank`; RefundDepositDialog `_cboBank`; PurchaseEditDialog `_bankAccount`; PhieuThuDialog `_bank` | C |
| Lý do thu chi | CustomerDebtCollectDialog `_reason`; RefundDepositDialog `_cboReason`; PhieuThuDialog `_reason` | C |
| Lý do thưởng phạt | RewardPenaltyEditDialog `_reason` | đã gắn 20/12 (danh mục riêng `DLYDOTHUONGPHAT`, `../danh-muc-ly-do-thuong-phat/`) |
| Phương thức đặt phòng | BookingEditDialog `_method` | C (danh mục nằm trong `BookingListView`) |
| Đơn vị tính | ProductEditDialog `_unit`, `_bigUnit`; ProductQuickAddDialog.CommonProps `_cboCommonUnit`, `_cboCommonBigUnit`; ServiceOrderDialogs `_cboUnit`; ProductQuickUpdateDialog (combo tạo động) | `?` **bản mới chưa có danh mục Đơn vị tính** |
| Mục đích đặt | BookingEditDialog `_purpose` (`DMUCDICHDAT`) | `?` chưa có danh mục |
| Tỉnh thành | CustomerEditDialog `_province` (`DTINHTHANH`) | đã gắn 11/12 (`../danh-muc-tinh-thanh/`) |
| Bảng giá | AreaEditDialog `_priceLevel`, `_priceList`, `_hourlyPrice`; RoomEditDialog `_priceList` | `?` chưa có danh mục (và có thể là giá trị cố định) |
| Mẫu in/mẫu hóa đơn | AreaEditDialog `_template`; StoreEditDialog `_template` | `?` (xem [`mau-hoa-don.md`](../mau-hoa-don.md)) |
| Hàng ký gửi | ProductQuickAddDialog.CommonProps `_cboCommonConsign` | `?` |

**Không gắn (cố định hoặc bộ lọc):** AreaEditDialog `_icon`; ProductGroupEditDialog `_drinkType`; ProductQuickAddDialog `_cboCommonType`; BookingCalendarView `_cboType`; bộ lọc `BookingListView._customer`, `PurchaseListView._supplier`, `QuoteListView._customer`; combo do `DynamicForm` tạo ([`DynamicForm.cs:340`](../../../Kazuko_FnB/Kazuko_FnB.UI/DynamicForm.cs)) chỉ gắn khi biết danh mục (đợt sau).

Danh mục chưa có trong bản mới (Đơn vị tính, Mục đích đặt, Tỉnh thành, Bảng giá, Mẫu…): **chưa hiện thanh chân** cho tới khi Chiến quyết (làm danh mục đó, hay chỉ có Tải). Xem [`nghiem-thu.md`](nghiem-thu.md) câu hỏi Q2.
