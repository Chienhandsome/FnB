# Thống kê (F9): nghiệm thu, kế hoạch, rủi ro

## 1. Acceptance criteria

Số liệu kiểm trên bản chép `DATA.FDB` (không dùng DB gốc). Đối chiếu số với app gốc khi cần, bằng bản chép ngoài repo.

- [ ] F9 và nút Thống kê mở hộp thay vì báo "chưa hỗ trợ"; trước đó in nốt phiếu chế biến của bàn đang chọn.
- [ ] Thiếu cả hai quyền `ThongKeTrongSuDungDichVu` và `InLaiBill`: báo không có quyền, không mở hộp.
- [ ] Ngày mặc định = ngày máy chủ CSDL; đổi ngày tải lại 3 tab.
- [ ] Có quyền xem tài khoản khác: ô Tài khoản hiện, chọn người khác thì số liệu đổi đúng theo `USERTHANHTOANID`/`USERCREATEDID`. Không có quyền: ô ẩn, chỉ số của mình.
- [ ] Hóa đơn chỉ gồm bill bán đã thanh toán của đúng ngày + tài khoản (bill chưa trả, bill hủy không lên).
- [ ] 9 ô tổng khớp bản cảm ứng cùng ngày và tài khoản; TỔNG = tiền mặt + thẻ + chuyển khoản + THU − CHI (không cộng voucher, thẻ trả trước, tích lũy, công nợ). Ví dụ: tiền mặt 500.000, CK 200.000, thẻ 100.000, voucher 50.000, thu 30.000, chi 80.000 → TỔNG = 750.000.
- [ ] Không có quyền `ThongKeTrongSuDungDichVu` (chỉ có `InLaiBill`): ẩn ô tổng, 2 tab, nút In; cột tiền ở tab Đơn hàng bằng 0 (kiểm cả giá trị nguồn, không chỉ ẩn).
- [ ] Mở bill (nút, double-click, Enter) đưa đúng bill vào màn Sử dụng dịch vụ ở dạng xem (theo §3).
- [ ] In báo cáo ra đúng mẫu `1f516fe7…` với đủ tham số §nghiệp vụ 6; bấm liên tiếp không in đôi.
- [ ] Ngày không có dữ liệu: lưới rỗng, tổng 0, không lỗi.
- [ ] Đổi bảng màu lúc chạy: hộp đổi theo; 125% DPI không cắt chữ.
- [ ] Build MSBuild đạt, `tools/check/Test-Rules.ps1` ĐẠT, mỗi file `.cs` mới ≤ 500 dòng. Selftest chỉ chạy khi Chiến đồng ý.

## 2. Kế hoạch implement

1. **Quyền:** thêm hằng `FuncXemThongKeTaiKhoanKhac` (`6baaab2b-…`) vào `ServiceOrderConstants` và hàm kiểm trong `TouchStatsCalculator` (hoặc lớp quyền dùng chung); xác nhận 2 mã có trong danh mục chức năng của `DATA.FDB`; kiểm `InLaiBill` (đã có trong `TableService`).
2. **Dịch vụ:** thêm `TouchStatsService.LoadForUser(date, userId)` (hàm cũ `LoadForCurrentUser` gọi lại), hàm liệt kê tài khoản cho ô chọn (đã có ở các màn khác, tái dùng), hàm che số tiền (§nghiệp vụ 4).
3. **UI:** `Dialogs/ServiceStatsForm*.cs` (khung, lưới, tổng; tách file ≤ 500 dòng) + dòng đăng ký trong `ScreenFactory`. Dùng token + `ThemeManager`.
4. **Nối màn:** `ServiceOrderView.Actions.cs` thay `ShowNotSupported("Thống kê")` ở nút và F9 bằng `DoStats()`: kiểm quyền → in chế biến → mở hộp → nếu OK thì nạp bill (§3).
5. **In:** gọi `ShiftClosingPrintCoordinator.Print` (kiểm hộp chọn mẫu có dùng được ở desktop không, nếu là hộp nút to cảm ứng thì làm bản desktop nhỏ).
6. Ghi `docs/briefs/thong-ke-su-dung-dich-vu.md`, dòng `docs/hieu-qua.md`; xóa dòng chờ ở `viec-con-lai.md`.

## 3. Rủi ro và câu hỏi mở

- **Mở bill: Chiến chốt 12/12 "Theo gốc"**: nạp bill vào chính màn Sử dụng dịch vụ ở dạng chỉ xem (không sang Quản lý bán hàng). Rủi ro còn lại: màn mới gắn bill với bàn, có thể phải thêm chế độ "xem bill đã thanh toán"; khi code bước 4 phải đọc `ServiceOrderView` để chọn cách nạp, nếu thay đổi lớn thì báo Chiến trước.
- **Truy vấn gốc không đọc được** (nằm trong cấu hình lưới ở CSDL). Dùng truy vấn bản cảm ứng đã đối chiếu; đã so lại, khớp. **Đã giải mã `ViewConfig` 12/12**: tập cột và điều kiện khớp (xem `giao-dien.md` §2); còn lệch thứ tự cột và cột Ngân hàng.
- **Mẫu in `ThongKe`:** đã nạp được ở cảm ứng; kiểm xem hộp chọn mẫu dùng ở desktop ổn không.
- **Quyền chưa kiểm trên DB mẫu:** cần bản chép có tài khoản không có quyền để bấm thử §nghiệp vụ 4 (Chiến tạo/hỏi tài khoản thử).
- **In chế biến trước khi mở:** nếu bàn chưa chọn hay không có phiếu chưa in thì bỏ qua, không lỗi.
- Không thêm bảng hay cột CSDL.
