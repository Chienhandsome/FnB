# Giao diện — KDS theo trạm

Quay lại [`index.md`](index.md). Luật ở [`nghiep-vu.md`](nghiep-vu.md).

## 1. Máy quầy (WinForms, theo `ThemeManager`, 1366×768 / 125% DPI)

- **Quản trị ▸ Cấu hình máy in ▸ tab "Phiếu chế biến — theo trạm"**: lưới thêm cột **Nhận món** (In giấy / Màn hình / In + Màn hình). Hộp Thêm/Sửa trạm thêm ô chọn này dưới Số liên; chọn Màn hình thì ô Máy in và Số liên không bắt buộc. Dòng giải thích của tab thêm: "Trạm nhận bằng màn hình: mở trang KDS trên TV/máy tính bảng của bếp."
- Tab đó thêm nút **Màn hình bếp…** mở hộp "MÀN HÌNH BẾP (KDS)":
  - Trạng thái máy chủ LAN (dùng chung Order từ xa); nút **Bật** nếu đang tắt, liên kết "Cài đặt mạng" như Order từ xa.
  - Mã QR + đường dẫn KDS (to, dễ quét); nút **Đổi khóa** (thiết bị cũ phải quét lại).
  - Danh sách thiết bị đang mở: tên/IP, trạm, lần cuối kết nối; nút **Thu hồi**.
  - Nút **Mở trên máy này**.
- Hộp In chế biến (F10): danh sách phiếu ghi thêm cột "Gửi tới" (Máy in / Màn hình / Cả hai) cho từng trạm; trạm Màn hình không báo lỗi máy in.
- Thông báo lỗi ghi KDS (nghiep-vu §3) theo `Msg` theo theme, một lần mỗi lần F10.

## 2. Trang web KDS (trình duyệt trên TV, máy tính bảng, máy tính)

Trang tĩnh nhúng trong app (như trang Order từ xa, `RemoteWebAssets`), không thư viện ngoài, chạy được ở trình duyệt TV Android; nền tối mặc định (bếp), nút **Sáng/Tối**. Chữ lớn đọc được từ 2–3 m; vùng chạm tối thiểu 48 px.

### 2.1. Chọn trạm

- Lần đầu mở (hoặc bấm tên trạm ở góc): danh sách trạm đang dùng có chế độ Màn hình/Cả hai, chạm để chọn.

### 2.2. Màn chính

- **Thanh trên:** tên trạm, đồng hồ, **bộ đếm** Đang chờ / Chuẩn bị / Đang chế biến / Hủy (mỗi ô một màu), nút **Đã xong** (xem lại 30 phút), nút **Cài đặt** (bánh răng), chấm kết nối.
- **Lưới thẻ** (cuộn ngang theo cột hoặc lưới tự xuống dòng theo bề rộng màn): mỗi thẻ một dòng `TR_KDS_MON`:
  - Trên: nhãn chỗ (bàn + khu vực, hoặc "GrabFood #A12" với chip màu nền tảng), giờ gửi + **thời gian đã chờ** (mm:ss; đổi vàng sau 10 phút, đỏ sau 20 phút **[mặc định Claude]**).
  - Giữa: ảnh món (nếu có), **tên món + số lượng** to; **ghi chú đậm** ngay dưới tên.
  - Dưới: trạng thái hiện tại; nút **Xong ngay**.
  - Màu viền theo trạng thái; thẻ hủy chưa xác nhận: nền đỏ nhấp nháy, chữ "HỦY n", nút **Đã nhận hủy** to thay cho các nút khác.
- Chạm thẻ = sang bước kế (nghiep-vu §4). Sau mỗi chạm hiện dải "Đã chuyển <món> sang <trạng thái> — **Hoàn tác**" 10 giây.
- **Đã xong:** danh sách món xong 30 phút gần nhất, mỗi dòng có nút **Trả lại**.
- Không có món: chữ mờ giữa màn "Chưa có món".

### 2.3. Cài đặt màn (lưu trên thiết bị)

- Âm báo: **Chuông** / **Đọc tiếng Việt** (dùng giọng đọc của trình duyệt nếu có giọng tiếng Việt; không có thì tự về Chuông và ghi chú) / **Tắt**.
- Âm lượng (thanh kéo); nút **Nghe thử**.
- Bật/tắt báo theo sự kiện: Món mới, Món hủy (luôn lặp tới khi xác nhận), Đơn AppFood mới.
- Nội dung đọc: "Bàn 5, hai trà sữa trân châu" / "Hủy: Bàn 5, một mì cay".
- Cỡ thẻ: Nhỏ / Vừa / Lớn; Hiện ảnh món: bật/tắt.
- Trình duyệt chặn phát âm thanh khi chưa chạm: lần đầu mở hiện nút "Chạm để bật âm thanh".
