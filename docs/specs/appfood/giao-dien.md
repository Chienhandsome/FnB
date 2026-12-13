# AppFood: giao diện

Theo [`../style-chung.md`](../style-chung.md): dùng design token và `ThemeManager`, không hard-code màu/cỡ chữ; hỗ trợ cảm ứng (nút cao tối thiểu như màn Sử dụng dịch vụ); không SQL trong View.

## 1. Menu

- Mục "AppFood" trên thanh menu mở **một tab** "AppFood" (không còn tab "sẽ được bổ sung"). Không thêm mục con; các khu bên dưới là tab trong màn.
- Mục "Từ xa" giữ như cũ.

## 2. Màn AppFood (3 tab trong màn)

### Tab "Đơn hàng" (mặc định)

- Thanh lọc trên cùng: nền tảng (Tất cả / 4 hãng, mỗi hãng một chip màu theo token), trạng thái (mặc định "Đang xử lý" = Mới + Đã nhận + Đang chuẩn bị + Sẵn sàng), ngày nhận (mặc định hôm nay), ô tìm mã đơn/tên khách/điện thoại.
- Lưới đơn (trái): Mã ngắn, Nền tảng, Giờ nhận, Khách, Hình thức, Số món, Tổng hãng thu hộ, Trạng thái. Đơn Mới tô nổi bật; đơn Mới quá hạn cảnh báo (§3) tô đỏ.
- Chi tiết đơn (phải): thông tin khách, ghi chú, danh sách dòng (cột tên hãng, SL, giá, mặt hàng POS đã ánh xạ hoặc nhãn "Chưa ánh xạ"), tiền hãng (hàng, ship, giảm, hoa hồng, thu hộ), nhật ký của đơn.
- Hàng nút dưới chi tiết **chỉ hiện nút hợp lệ với trạng thái hiện tại**: Xác nhận (Mới), Từ chối (Mới), Đang chuẩn bị, Sẵn sàng, Hoàn tất, Hủy (đã nhận trở đi), In lại. Từ chối/Hủy mở hộp nhập lý do bắt buộc.
- Thanh công cụ: Nhập đơn, Làm mới. Nút "Chạy giả lập" chỉ hiện khi bật cờ dev.

### Tab "Ánh xạ món"

- Lọc theo nền tảng. Lưới: Món hãng (tên, mã), Mặt hàng POS, ĐVT, Số đơn đã dùng. Dòng chưa ánh xạ (từ đơn đã nhập) đứng đầu, tô vàng.
- Sửa ánh xạ: chọn mặt hàng POS bằng hộp tìm; xóa ánh xạ (admin). Không cho tạo dòng ánh xạ không có đơn nào dùng, trừ khi admin bấm "Thêm tay".

### Tab "Cấu hình" (chỉ admin; người khác không thấy tab)

- Bảng 4 nền tảng: bật/tắt, chế độ (P1 chỉ "Thủ công"), ô "Mã cửa hàng trên hãng", "Cảnh báo đơn mới sau (phút)". Các ô URL/khóa hiện **khóa mờ** kèm nhãn "Sẽ có khi nối thật với hãng"; ở P2 quán nhập tài khoản đối tác của chính mình vào các ô này (nút "Thêm tài khoản hãng").
- Nền tảng tắt: không hiện trong hộp "Nhập đơn" và bộ lọc, đơn cũ vẫn xem được.

## 3. Thông báo đơn mới

- Khi có đơn Mới (nhập tay hoặc giả lập) và tab AppFood không đang mở: nút chuông trên thanh tiêu đề (giữa chip người dùng và Đăng xuất) hiện huy hiệu số đơn Mới chờ xử lý, mất khi mở tab; bấm chuông mở tab AppFood. Mục menu "AppFood" không nhấp nháy, không kèm số (Chiến đổi 13/12/2026).
- Âm báo ngắn khi có đơn Mới, bật/tắt ở tab Cấu hình, lưu theo máy ([`ToolbarSettings`](../../../Kazuko_FnB/Kazuko_FnB.Infrastructure/ToolbarSettings.cs) hoặc `AppSettings`).
- Cảnh báo quá hạn: đơn Mới quá `ThoiGianCanhBaoDonMoi` tô đỏ, huy hiệu trên chuông chuyển đỏ; nền tảng mất kết nối: chấm đỏ trên chuông, lý do trong gợi ý khi rê chuột.

## 4. Hộp "Nhập đơn"

- Gọn, không cuộn dọc ở 1366x768, 125% DPI (như quy tắc hộp thoại của dự án). Phần trên: nền tảng, mã đơn hãng, hình thức, khách (tên, điện thoại, địa chỉ), ghi chú. Phần giữa: lưới dòng (thêm bằng ô tìm mặt hàng, Enter thêm). Phần dưới: tiền hãng (hàng tự cộng từ dòng, ship, giảm, thu hộ nhập tay), nút Lưu / Hủy.
- Mã đơn hãng trùng trong cùng nền tảng: báo "Đơn này đã nhập" và mở đơn cũ.
