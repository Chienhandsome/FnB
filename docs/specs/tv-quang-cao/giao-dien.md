# TV quảng cáo — giao diện

Mục lục spec: [`index.md`](index.md). Quy tắc: [`nghiep-vu.md`](nghiep-vu.md).

## 1. Màn Quản trị ▸ TV quảng cáo

Mục menu mới **"TV quảng cáo"** trong nhóm Quản trị, sau "Cấu hình máy in"; quyền như "Cấu hình toàn hệ thống" (không đặt trong hộp Cấu hình toàn hệ thống — theo ngoại lệ Chiến đã chốt cho cấu hình thiết bị/nhà cung cấp). Mở dạng tab như các màn quản trị khác, theme + design token, cảm ứng được.

Đầu màn: dải **trạng thái máy chủ LAN** — IP:cổng hiện tại, Đang chạy/Tắt; chưa cài mạng thì nhắc "Bấm 'Cài đặt mạng'" như KDS; cảnh báo IP đổi ([`nghiep-vu.md` §5](nghiep-vu.md#5-ghép-tv-và-ip-máy-quầy-đổi)) hiện ở đây, màu cảnh báo.

### Tab 1 — TV
- Lưới: Tên TV, Khu vực, Danh sách phát, Trạng thái (chấm xanh Đang mở / xám Mất kết nối / trống Chưa ghép), Lần cuối, IP, Đang chiếu, Lỗi gần nhất.
- Nút: **Thêm TV**, **Sửa**, **Xóa**, **Ghép / Ghép lại** (hiện QR + link to, đếm ngược 15 phút, nút Mở trên máy này), **Thu hồi**, **Tải lại TV**.
- Hộp Thêm/Sửa TV: Tên, Khu vực (combo khu vực bàn + "(Không)"), Danh sách phát, Chữ chạy (đếm ký tự /180), Âm lượng (thanh trượt), Hiệu ứng chuyển. Thêm xong hỏi "Ghép TV này ngay?".

### Tab 2 — Thư viện media
- Lọc theo loại (Tất cả / Ảnh / Clip / Nhạc); lưới có ảnh thu nhỏ (ảnh; clip hiện biểu tượng), Tên, Loại, Dung lượng, Thời lượng, Ngày thêm, Đang dùng ở (số danh sách phát).
- Nút: **Thêm file…** (chọn nhiều, lọc theo đuôi ở [`nghiep-vu.md` §3](nghiep-vu.md#3-giới-hạn-media-mặc-định-claude); chép có thanh tiến độ, không treo màn), **Đổi tên**, **Xóa**, **Xem** (ảnh: xem lớn; clip/nhạc: mở bằng trình phát mặc định của Windows), **Mở thư mục**.
- Chân lưới: tổng dung lượng / 4 GB, số file từng loại / giới hạn.

### Tab 3 — Danh sách phát
- Trái: danh sách các danh sách phát + nút Thêm, Đổi tên, Xóa ("Mặc định" không xóa/đổi tên được).
- Phải, 2 khối:
  - **Hình (ảnh/clip):** lưới thứ tự — STT, thu nhỏ, Tên, Loại, Thời gian (ô số, chỉ ảnh), Khung giờ, Ngày, Đang dùng. Nút **Thêm từ thư viện…** (chọn nhiều), **Lên**, **Xuống**, **Bỏ khỏi danh sách**; hỗ trợ kéo thả đổi thứ tự. Khung giờ/ngày sửa trong hộp nhỏ (từ–đến + 7 ô tích).
  - **Nhạc nền:** lưới thứ tự Tên, Thời lượng + Thêm / Lên / Xuống / Bỏ; ô tích "Ngừng nhạc khi phát clip có tiếng".
- Dưới: dòng "Đang gán cho: TV Sân vườn, TV Tầng 1".
- Nút chung của màn: **Ghi** (primary, chỉ bật khi có thay đổi), **Thoát** (hỏi nếu chưa ghi). Thêm/xóa file media là thao tác ngay (không chờ Ghi) vì đụng ổ đĩa.

Dialog gọn, hạn chế cuộn dọc ở 1366×768; không hard-code màu/cỡ chữ.

## 2. Trang chiếu trên TV

- Toàn màn hình, nền đen, không thanh cuộn, không nút trừ các trường hợp dưới. Ảnh `object-fit: contain` (không cắt), clip toàn màn.
- **Chữ chạy:** dải đáy cao ~8% màn, chữ trắng trên nền mờ, chạy phải → trái, tốc độ cố định; không có chữ chạy thì không có dải.
- **Lần đầu mở / chưa có token:** "Mở link hoặc quét QR từ máy quầy (Quản trị ▸ TV quảng cáo)". Có `?pair=` → ghép, xong hiện "Đã ghép: TV Sân vườn" 3 giây rồi bắt đầu chiếu.
- **Âm thanh bị chặn:** nút lớn "Chạm để bật âm thanh" ở giữa, bấm 1 lần là tắt hẳn (nhớ trong phiên). Không chạm thì vẫn chiếu, không tiếng.
- **Màn chờ** (không mục nào khớp): logo + tên quán giữa màn + chữ chạy.
- **Mất kết nối:** chấm đỏ nhỏ góc trên phải; quá 2 phút thêm dòng nhỏ "Mất kết nối máy quầy <IP>". Bị thu hồi → "TV đã bị thu hồi, cần ghép lại".
- Nhấn phím OK/Enter trên remote TV 3 lần liên tiếp → hiện tên TV, danh sách phát, IP máy quầy trong 5 giây (để nhân viên biết TV nào).
- Chạy được trên Chrome/WebView Android TV 7+ và trình duyệt Smart TV phổ biến: JS ES5, không framework; CSS không phụ thuộc `var()` cho phần chính (bài học `cd.js`).
