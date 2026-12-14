# Brief: style-v8-2 (tab chi tiết, lưới trống, thẻ tổng, thanh cuộn)

- Spec: `docs/specs/style-v8-2/` (Chiến duyệt 13/12: làm cả P4; P3 chỉ Thống kê doanh thu). Commit spec `7a985ee`, code `2b603f5`, issue #129.
- Người viết: agy 2 vòng (r1 Neon High, r2 Neon Medium) + 1 fix(claude) cùng commit.

## Đã làm
- P1 `Controls/ThemedTabControl(.Paint).cs`: tab bo góc, tab mở đủ chữ, tab khác tối thiểu 96px×DPI, tràn → nút "»"; ẩn mũi tên Windows (msctls_updown32), tự xử lý bấm chuột trái trên dải tab.
- P2 `Controls/GridEmptyState.cs`: lưới trống vẽ icon + "Chưa có dữ liệu"; danh mục đang lọc → "Không tìm thấy kết quả". Nhường khi lưới có Label con đang hiện (PaneGrid.AttachEmpty cũ).
- P3 `RevenueReportView.Cards.cs`: 3 khối + TỔNG THỰC THU là CardPanel; cỡ số nới +0/+1/+2 (spec +1/+2/+4) để giữ chiều cao; chữ TỔNG THỰC THU đỏ → màu chính.
- P4 `Controls/GridScrollBars.cs`, `ThinScrollBar.cs`: thanh mảnh đè lên thanh gốc; bỏ qua lưới `Tag` "native-scroll", VirtualMode, lưới nằm trực tiếp trong TableLayoutPanel/FlowLayoutPanel.
- fix(claude) `Dialogs/ThemedDialog.cs`: `ChromeHeight` dùng cờ `_subtitleShown` (Phiếu thu/chi hết thanh cuộn dọc).
- Màn có khối tổng chưa sửa (chờ Chiến): ItemSalesView, FundBalanceView, OrderControlView, ServiceStatsDialog.

## Chưa kiểm
- Selftest V8-P1..P4 viết, chưa chạy. Chưa thấy P2 trên ảnh (DB mẫu không có danh mục trống).
- Bấm tay: đổi tab chi tiết, nút "»", kéo/bánh xe/PageUp trên thanh cuộn mảnh, kéo chọn nhiều dòng, 125–150% DPI.
- Lỗi cũ: Thống kê doanh thu ở 1366×768 lưới hóa đơn chỉ còn dòng đầu cột (có từ trước).
