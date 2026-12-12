# Thống kê (F9) ở màn Sử dụng dịch vụ

- Spec: `specs/thong-ke-su-dung-dich-vu/` (Chiến duyệt 12/12/2026, mở bill theo gốc). Base `b3dd4bf`, chưa commit.
- Đã làm: `Dialogs/ServiceStatsDialog.cs` + `.Grids.cs` (ngày, tài khoản, 9 ô tổng, 3 tab, Mở, In báo cáo, Esc/F5/Ctrl+P); `ServiceOrderView.Stats.cs` (`DoStats`: kiểm quyền, in nốt phiếu chế biến, nạp bill đã trả vào chính màn, bỏ chọn bàn và nhả khóa); F9 và nút Thống kê gọi `DoStats`.
- Dùng lại: `TouchStatsService/Repository/Calculator`, `ShiftClosingPrintCoordinator`. Thêm: `LoadForUser`, `LoadUsers`, `MaskMoney`, `CanOpenServiceStats`, `CanViewOtherAccounts`, hằng `FuncXemThongKeTaiKhoanKhac`.
- Quyền: mở được khi có xem `ThongKeTrongSuDungDichVu` hoặc `InLaiBill`; thiếu quyền thứ nhất thì tiền về 0, ẩn tổng, 2 tab, nút In.
- Kiểm: MSBuild đạt, `Test-Rules.ps1` ĐẠT.
- Chưa kiểm (chưa bấm tay): hộp mở đúng, đổi tài khoản/ngày, tài khoản thiếu quyền, mở bill rồi F8 in lại, in báo cáo, bảng màu và 125% DPI. Chưa có selftest. Đối chiếu cột 12/12 bằng cách giải mã `ViewConfig`: truy vấn Mặt hàng khớp, đã bổ sung cột thiếu ở Đơn hàng, Mặt hàng, Thu chi; còn thiếu cột Ngân hàng, thứ tự cột gốc không đọc được. Chưa đăng ký chụp màn (`ScreenFactory`).
