# Thống kê (F9) ở màn Sử dụng dịch vụ

- Spec: `specs/thong-ke-su-dung-dich-vu/` (Chiến duyệt 12/12/2026, mở bill theo gốc). Base `b3dd4bf`, chưa commit.
- Đã làm: `Dialogs/ServiceStatsDialog.cs` + `.Grids.cs` (ngày, tài khoản, 9 ô tổng, 3 tab, Mở, In báo cáo, Esc/F5/Ctrl+P); `ServiceOrderView.Stats.cs` (`DoStats`: kiểm quyền, in nốt phiếu chế biến, nạp bill đã trả vào chính màn, bỏ chọn bàn và nhả khóa); F9 và nút Thống kê gọi `DoStats`.
- Dùng lại: `TouchStatsService/Repository/Calculator`, `ShiftClosingPrintCoordinator`. Thêm: `LoadForUser`, `LoadUsers`, `MaskMoney`, `CanOpenServiceStats`, `CanViewOtherAccounts`, hằng `FuncXemThongKeTaiKhoanKhac`.
- Quyền: mở được khi có xem `ThongKeTrongSuDungDichVu` hoặc `InLaiBill`; thiếu quyền thứ nhất thì tiền về 0, ẩn tổng, 2 tab, nút In.
- Kiểm: MSBuild đạt, `Test-Rules.ps1` ĐẠT.
- Bấm thử 12/12 trên bản chép dữ liệu (computer-use, tài khoản Administrator): F9 và nút mở hộp; đổi ngày (gõ 11/12/2026 rồi Tab) ra 2 bill, tổng tiền mặt 56.000 khớp; 3 tab chạy; double-click dòng nạp đúng bill vào màn Sử dụng dịch vụ ở dạng chỉ xem (các nút thao tác tắt); Esc đóng. Bắt được 1 lỗi: ô Ngày không hiện (chưa đặt kích thước), đã sửa.
- Số có ",00" vì DB mẫu bật `GiaBanLeUsd = 30` (đúng gốc: n2).
- Chưa kiểm: tài khoản thiếu quyền (DB mẫu chỉ có Administrator), ô chọn tài khoản khi có quyền ở người dùng thường, In báo cáo (tránh in thật), F8 sau khi mở bill, đổi bảng màu, 125% DPI. Chưa có selftest. Chưa đăng ký chụp màn (`ScreenFactory`). Cột Ngân hàng và thứ tự cột gốc xem phần trên.
