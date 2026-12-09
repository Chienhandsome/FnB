# Cấu hình máy in (gom 2 chỗ thành 1 hộp)

Spec: `docs/specs/cau-hinh-may-in.md`, Chiến duyệt 09/12, Q1–Q3 theo đề xuất (a). Đã push `58fdcd2`, issue #99.

## Đã làm
- Hộp `Dialogs/PrinterSetupDialog*.cs` gồm 2 tab: hóa đơn theo khu vực (lưu cục bộ, ghi ngay) và trạm chế biến (`DATA_TRAM.FDB`). Hộp chỉ có nút Đóng.
- Menu Quản trị ▸ "Cấu hình máy in" mở hộp này (key `admin.areaprinters` giữ nguyên).
- Bỏ trang Trạm chế biến khỏi Cấu hình toàn hệ thống. Nhóm "In HĐ và in chế biến" có thêm nút "Cấu hình máy in…".
- Đã xóa `AreaInvoicePrinterDialog.cs` và `ConfigDialog.Stations.cs`.
- Logic in, cách lưu và CSDL giữ nguyên.

## Chưa kiểm
- F5 xem màn 1366×768.
- Lưu máy in theo khu vực.
- Các thao tác trạm và in thử.
- Hai nút dẫn qua lại giữa hai hộp.
- Combo trạm tải lại sau khi đóng hộp.
- In thật ra máy in.
