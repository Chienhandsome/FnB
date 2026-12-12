# Brief: soát và sửa UI nhóm 3 (12/12/2026)

Base `ff98d61`. Chưa commit. Danh sách + trạng thái: `docs/work/soat-ui-nhom-3.md` (27 lỗi); ảnh `docs/work/soat-ui/n3-*.png` (trước), `n3-*-sau.png` (sau).

## Đã sửa (5 lỗi mức A)
- K1 phiếu kiểm kê (`StockTakeEditDialog.Lines.cs`): ô Tìm từng co về 0; ô Tìm/ĐVT chia 60/40, khung trái max(470, 42%).
- K3 phiếu xuất/chuyển kho (`StockDocumentEditDialog.Lines.cs`): như phiếu nhập, 60/40, khung trái max(500, 46%).
- K4 phiếu chuyển kho (`StockDocumentEditDialog.cs`): hàng đệm Percent cuối bảng đầu phiếu, hết khoảng trống trên "Diễn giải".
- Q1 Tồn quỹ (`FundBalanceView.cs`): bỏ FullRowSelect của cây; hết dải xanh hệ thống chồng nền cam.
- R1 (`RevenueReportView.cs`, `ItemSalesView.cs`): "Refresh (F5)" thành "Làm mới (F5)".

## Đợt 2: mức B (base `bdc5574`)
- K5 `StockDocumentEditDialog.cs`: phiếu xuất, khung Tổng tiền 3 hàng cao cố định + hàng đệm.
- K8 `ThemeApplier.cs`: `RowHeadersDefaultCellStyle.SelectionBackColor/ForeColor` theo theme (mọi lưới).
- R2 `RevenueSummaryCalculator.FormatDiscount`: 0 → "0". R3 `RevenueReportView`: mục đầu "Tất cả cửa hàng" (Id rỗng, nghĩa không đổi). Sửa 2 assert trong `SelfTest.cs` theo (chưa chạy selftest).
- D3: `caption.TrimEnd(':')` trong helper nhãn tab Thông tin ở `CatalogView` và 7 `*ListView`.
- Không sửa: K7 (tổng ở cột giá trị), Q2/Q3 (chỉ khi khung < ~1400px; bản chụp 1300px).

## Còn lại
Cần quyết / xem app gốc: K6, B1-B4, R4, N1, D1, D2.

## Đã kiểm
Build đạt; Test-Rules ĐẠT (cảnh báo `FundBalanceView.cs` 513 -> 514); chụp 125% trên màn hình 5 màn sau sửa.

## Chưa kiểm
Bấm tay; phiếu kiểm kê: ô ĐVT giờ hẹp (~60px) nhưng vẫn đọc được "cái", chưa thử ĐVT tên dài; cây quỹ chọn bằng chạm vào khoảng trống bên phải chữ không còn chọn được (do bỏ FullRowSelect); 100%/150%.
