# Order từ xa: giao diện

## 1. Tab "Từ xa" trên desktop

Thay tab "sẽ được bổ sung" hiện tại. Chỉ **admin** hoặc người có quyền Cấu hình hệ thống được bật/tắt, đổi cổng, đổi mã;
người khác xem QR được (để nhân viên tự quét).

Bố cục một màn, không cuộn dọc ở 1366×768:
- **Trái — trạng thái và cài đặt:** công tắc "Cho phép order từ xa"; dòng trạng thái (Đang chạy ở `http://…` / Đã tắt /
  Lỗi: <lý do>); ô Cổng; chọn IP cho QR (danh sách IPv4 + ô nhập tay); nút **Cài đặt mạng**, **Kiểm tra**, **Đổi mã kết nối**,
  **Hướng dẫn**.
- **Giữa — QR lớn** (đủ quét từ 1 m), dưới QR là địa chỉ dạng chữ để gõ tay; nút **In QR** (khổ 80 mm và A4, dùng in hiện có).
- **Phải — thiết bị đang kết nối:** lưới Tài khoản | IP | Bàn đang giữ | Thao tác gần nhất (giờ); nút **Ngắt** (xóa phiên
  của dòng đó, điện thoại phải đăng nhập lại).

Màu, chữ, nút theo design token và style chung ([`style-chung.md`](../style-chung.md)); không hard-code.

## 2. Web app trên điện thoại / iPad

Thiết kế cho cảm ứng: nút cao tối thiểu 44 px, chữ tối thiểu 16 px, một tay dùng được trên điện thoại dọc; iPad ngang
chia 2 cột. Không cần zoom. Màu theo bảng màu của app (§2 ky-thuat-va-mang).

### 2.1 Đăng nhập
Tên quán (cửa hàng), ô Tên đăng nhập (nhớ lần trước), ô Mật khẩu, nút Đăng nhập. Lỗi hiện ngay dưới nút.

### 2.2 Sơ đồ bàn
- Trên: thanh tab khu vực (vuốt ngang). Góc phải: tên tài khoản, menu (Đăng xuất).
- Lưới ô bàn: tên bàn, tổng tiền (nếu được xem giá), số phút từ lúc mở; màu theo trạng thái (trống / có khách / đã in tạm
  tính / đang bị giữ — ô bị giữ hiện tên người giữ, mờ). Bộ lọc nhanh: Tất cả / Trống / Có khách.

### 2.3 Bill (gọi món)
- **Điện thoại:** 2 trang trượt — *Thực đơn* và *Món đã gọi* — chuyển bằng thanh dưới, thanh dưới luôn hiện số món chưa
  gửi bếp và nút **Gửi bếp**.
- **iPad ngang:** trái thực đơn, phải món đã gọi.
- *Thực đơn:* ô tìm trên cùng, hàng nhóm có ảnh (vuốt ngang), lưới món có ảnh, tên, giá. Chạm = thêm 1, có rung/nháy xác
  nhận và hiện "+1 <tên món>" ở dưới 1 giây.
- *Món đã gọi:* mỗi dòng: tên, ghi chú (chữ nhỏ), nút − SL +, thành tiền, nhãn **Chưa gửi bếp**. Chạm tên dòng mở hộp:
  Đặt SL, Ghi chú (ô chữ + nút ghi chú nhanh), Chuyển món, Xóa.
  Dưới cùng: Tổng cộng (nếu được xem giá).
- Menu "…" của bill: **Chuyển bàn**, **Gộp bàn**, **Thanh toán**. Ẩn mục không có quyền.

### 2.4 Chọn bàn đích (chuyển / gộp / chuyển món)
Sơ đồ bàn như 2.2 nhưng chỉ bật bàn hợp lệ (chuyển: trống; gộp, chuyển món: có khách, không bị giữ). Chuyển món hỏi thêm
số lượng (mặc định cả dòng). Xác nhận bằng câu hỏi desktop.

### 2.5 Thanh toán
Màn riêng: Tổng cộng, Đặt trước (nếu có), **Số phải trả** (chữ lớn). Ô Tiền mặt khách đưa (bàn phím số, nút nhanh: Đủ,
mệnh giá 50k/100k/200k/500k), ô Chuyển khoản (nút "Chuyển khoản đủ"), chọn Tài khoản nhận (hiện khi chuyển khoản > 0,
mặc định tài khoản dùng lần trước trên thiết bị; tài khoản có mã ngân hàng thì hiện VietQR lớn ngay dưới để khách quét — Q1),
Trả lại (tự tính), ô In hóa đơn. Nút **Thanh toán** chỉ bật khi đủ tiền.
Xong: "Đã thanh toán bàn <tên>" rồi về sơ đồ bàn.

### 2.6 Báo lỗi và mất mạng
- Lỗi nghiệp vụ: hộp nổi với câu báo của server, một nút Đóng.
- Mất kết nối: thanh vàng trên cùng "Mất kết nối với máy quầy. Đang thử lại…", khóa các nút ghi cho tới khi nối lại; lệnh
  đang gửi dở thì gửi lại đúng mã lệnh cũ (không ghi trùng, §2 ky-thuat-va-mang).
- Phiên hết hạn: về trang đăng nhập, giữ tên đăng nhập.
