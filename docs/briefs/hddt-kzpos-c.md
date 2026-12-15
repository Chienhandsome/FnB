# hddt-kzpos-c — Báo cáo trong Danh sách HĐĐT (phiếu c)

Spec: `docs/specs/hddt-appfood-kzpos/index.md` §2.6, AC6. Issue #132 (đã đóng).

## Đã làm (commit 468ad65, agy gemini-4-neon-high, 1 vòng)
- 4 ô tổng trên một hàng dưới nút thao tác: Số bill có HĐĐT, Tiền hàng trước thuế, Tổng tiền có thuế (nhấn màu), Tổng thuế.
- Chỉ cộng dòng có hóa đơn trạng thái Thành công; số lấy thẳng từ hóa đơn đã lưu (HDDT_HOADON), cộng decimal, không tính lại từ bill. Đổi Trạng thái / Cửa hàng / ô Tìm thì tính lại theo lưới đang hiện.
- Tính toán ở `Services/EInvoice/EInvoiceListSummary.cs` (thuần C#); giao diện ở `EInvoiceListView.Summary.cs`.
- Dòng chân: "Đã xuất thành công" và "Tổng tiền đã xuất" dùng cùng kết quả tính.
- Nút Xuất Excel (GridExcelExporter chung), tên file HDDT_<từ>_<đến>; lưới rỗng báo nhẹ, không mở hộp lưu.
- fix(claude): nút Xuất Excel đặt ở hàng lọc cạnh Tải lại để hàng nút thao tác không xuống dòng.

## Chưa kiểm
- Selftest chưa chạy (6 ca mới trong SelfTest.HddtKzposC.cs).
- Ảnh dựng chỉ có dòng Chưa xuất (4 ô = 0); chưa xem với HĐĐT Thành công thật, chưa xem 5 bảng màu.
- Chưa bấm tay Xuất Excel trên app.
