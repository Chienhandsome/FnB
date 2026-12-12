# Thống kê (F9) ở màn Sử dụng dịch vụ

- Trạng thái: **Đã duyệt 12/12, đã code (chờ bấm tay)** (viết 12/12/2026; Chiến đã chốt phạm vi, quyền, mở bill theo gốc)
- Mã gốc: `POS_TAP_SRC_EXPORT/SFORM/Thống kê__1f516fe7/code.cs` (form `ThongKe`), nơi gọi: `Hóa đơn nhà hàng__f3f7bb77` (`btnThongKe_Click`, dòng 2631), `Hóa đơn bán hàng__5f029a5b` (dòng 365)

## Bối cảnh

Màn Sử dụng dịch vụ của app mới có nút "Thống kê (F9)" nhưng chỉ báo "chưa hỗ trợ" (`ServiceOrderView.Actions.cs`, `ShowNotSupported`). App gốc mở hộp thống kê trong ngày: hóa đơn đã thanh toán, mặt hàng đã bán, thu chi, các ô tổng tiền, mở lại bill, in báo cáo. Mục này nằm trong `bao-cao-ra-soat-11-12.md` §7 và Chiến chốt làm ngày 12/12.

Bản **cảm ứng** của app mới đã làm màn Thống kê đầy đủ (`Touch/TouchStatsForm*.cs`, `TouchStatsService`, `TouchStatsRepository`, `TouchStatsCalculator`, in báo cáo kết ca qua `ShiftClosingPrintCoordinator`, mẫu in `SFORMID 1f516fe7-…`). Spec này dùng lại lớp dữ liệu, tính tổng và in đó, chỉ thêm hộp WinForms cho bản desktop, hai quyền và luồng mở bill.

## Mục tiêu

Bấm nút Thống kê hoặc F9 ở màn Sử dụng dịch vụ mở hộp thống kê giống app gốc (Chiến chốt 12/12: làm đủ 3 tab, có mở bill, có quyền, có in báo cáo).

## Phạm vi

Làm:
- Hộp Thống kê: chọn ngày, chọn tài khoản (có quyền), 3 tab Đơn hàng, Mặt hàng, Thu chi, các ô tổng.
- Hai quyền riêng (gốc có, app mới thiếu): "Xem thống kê của các tài khoản khác" và "Thống kê trong Sử dụng dịch vụ" (hiện chỉ cảm ứng dùng quyền thứ hai).
- Nút Mở bill (double-click, Enter).
- Nút In báo cáo (mẫu in `ThongKe`).
- In nốt phiếu chế biến trước khi mở hộp, như gốc nhà hàng.

Không làm:
- Đổi công thức tổng hay bộ lọc của màn cảm ứng (đã đối chiếu 07/12).
- Nút In lại bill trong hộp: gốc desktop **không có** (chỉ bản cảm ứng có); In lại vẫn dùng F8 ở màn chính.
- Bản bán hàng lẻ (`Hóa đơn bán hàng`): app mới chưa có màn tương ứng ở phạm vi này; hộp viết dùng lại được khi có.
- Hai form `Thống kê doanh thu`, `Thống kê mặt hàng bán`: là báo cáo khác (đã có `specs/thong-ke-doanh-thu.md`, `thong-ke-mat-hang-ban.md`).

## Các file phần

- [nghiep-vu.md](nghiep-vu.md): bộ lọc, công thức tổng, quyền, mở bill, in báo cáo.
- [giao-dien.md](giao-dien.md): bố cục hộp, cột từng tab, hành vi phím.
- [nghiem-thu.md](nghiem-thu.md): tiêu chí nghiệm thu, kế hoạch implement, rủi ro và câu hỏi mở.
