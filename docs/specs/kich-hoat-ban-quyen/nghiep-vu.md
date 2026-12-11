# Nghiệp vụ

## 1. Mã đăng ký
- Dạng `KZ1.<dữ liệu>.<chữ ký>`, hai phần mã hóa Base64Url. Dán vào có xuống dòng hay khoảng trắng vẫn nhận.
- Dữ liệu (UTF-8, thứ tự cố định): mã máy, họ tên, đơn vị, ngày cấp, ngày hết bảo hành.
- Chữ ký ECDSA P-256 + SHA-256 trên đúng các byte dữ liệu (64 byte, `ECDsaCng`, không thêm thư viện).
- App chỉ chứa **khóa công khai**. Khóa riêng không nằm trong repo, bộ cài hay app.
- Mã hợp lệ khi: đúng tiền tố, chữ ký đúng, mã máy trong mã trùng `MachineCode.Get()`.
- Không có ngày hết hạn. Hết bảo hành không chặn gì. Mã dùng được cho mọi phiên bản sau.
- Họ tên, đơn vị hiển thị lấy từ **trong mã**, không lấy từ ô người dùng gõ.

## 2. Lưu mã
- `%PROGRAMDATA%\KazukoFnB\license.key`, dùng chung mọi tài khoản Windows trên máy.
- Mỗi lần mở app đọc và kiểm lại chữ ký. File hỏng hoặc sai máy: coi như chưa đăng ký.
- Mỗi máy chạy app (kể cả máy trạm nối máy chủ) cần một mã. Điện thoại order, KDS, TV, màn hình phụ không cần.

## 3. Dùng thử
- Giữ 30 ngày như `TrialRules`.
- Ngày cài ghi thêm ở `HKCU\Software\KazukoFnB`; đọc cả hai nơi, lấy ngày **sớm hơn**, ghi bù nơi thiếu.
- Lưu "ngày dùng gần nhất"; ngày tính hạn = max(hôm nay, ngày đó) để lùi giờ máy không thêm ngày.
- Xóa cả hai nơi hoặc cài lại Windows thì được dùng thử lại: chấp nhận.

## 4. Hết dùng thử và chưa đăng ký
**Chặn** (tạo mới):
- Mở bàn, tạo hóa đơn bán mới (desktop, cảm ứng, order qua điện thoại, đơn AppFood).
- Tạo mới: phiếu nhập, xuất, chuyển kho, kiểm kê, phiếu thu/chi, thu nợ, đặt bàn, báo giá, bảng lương, tạm ứng.

**Không chặn:**
- Đăng nhập, xem, báo cáo, in, xuất Excel, sao lưu.
- Bàn **đang mở**: gọi thêm món, giảm giá, thanh toán, in (xem câu hỏi mở C1).
- Danh mục và cấu hình.

Chặn đặt ở tầng `Services` (`LicenseGate`), không chỉ ở nút bấm, để order từ điện thoại cũng bị chặn. Câu báo ở [giao-dien.md](giao-dien.md).

Bản Debug luôn coi là đã đăng ký (để dev và selftest không bị khóa); biến môi trường `KAZUKO_LICENSE_ENFORCE=1` bật kiểm để thử. Bản Release không có đường bỏ qua.

## 5. Cấp mã (phía công ty)
1. Khách gửi mã máy, họ tên, đơn vị.
2. Nhận tiền (ngoài app), chạy tool cấp mã, gửi mã cho khách.
3. Tool ghi sổ mỗi lần cấp: ngày, mã máy, họ tên, đơn vị, hết bảo hành, ghi chú.

Đổi máy hoặc cài lại Windows làm đổi mã máy: cấp mã mới bằng tay, ghi chú vào sổ. Mã cũ không thu hồi được.
