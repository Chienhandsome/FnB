# Soát UI mức C – thực hiện quyết định (12/12/2026)

Base: 4ebc19c. Chưa commit. Bảng quyết định: docs/work/soat-ui-muc-c.md §4.

## Đã làm
- T4: mọi hộp ghi "Đóng" (62 file, 102 chỗ: AddButton, CancelButtonText ở PrintDialogOptions/PrintTemplateDialog, gợi ý "ESC: Đóng", menu "Đóng (Esc)", TouchReducePasswordDialog). Giữ "Thoát" ở: hỏi thoát hệ thống (MainForm), nút thanh công cụ tb.exit, RemoteExitConfirmDialog, TouchScreenHostForm, TvAdminView (là thoát màn/hệ thống, không phải đóng hộp).
  Selftest đổi theo: 7 file Diagnostics (`.Text == "Đóng"`); SelfTest.HeThong:193 giữ Caption "Thoát".
- SM2: "Đặt SL" (SalesManageView, ServiceOrderView); nút +/− rộng max(h, 52*s), chữ +3pt đậm. Không rộng bằng "Đặt SL" vì khung 1366 đẩy CK% xuống dòng (đã thấy khi chụp).
- FastReport: Printing/ReportNumberCulture.cs – đổi tạm CurrentCulture (chấm ngăn nghìn, phẩy thập phân) quanh 2 lời gọi report.Prepare() trong FastReportEngine. Giữ thanh công cụ tiếng Anh. Mẫu gốc dùng Format Custom/UseLocale nên ăn theo culture.
- M4: HomeStats.NoStore; QuickAccessView ghi "Chưa gắn cửa hàng" ở 3 ô Doanh thu, Số đơn, Tồn kho sắp hết.

## Đã kiểm
Build rc=0, Test-Rules ĐẠT, chụp Quản lý bán hàng + Sử dụng dịch vụ (thanh nút một dòng).

## Chưa kiểm
- Selftest chưa chạy (đổi 7 assert "Thoát"→"Đóng").
- Thẻ M4: --render-main không nạp số liệu nên chưa thấy chữ; cần mở app bằng admin.
- In thật/xem trước FastReport với Windows để en-US: chưa xem số "125.000"; ô ngày/giờ dùng định dạng tường minh nên không đổi.
- Còn treo: T5/C2 ô nhập (đợt riêng), B3 chờ ảnh gốc.
