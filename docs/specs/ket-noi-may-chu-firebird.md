# Spec: Kết nối máy chủ Firebird (chế độ server, nhiều máy)

- **Đã thay bằng [may-chu-may-con](may-chu-may-con/index.md) (24/12/2026).** Giữ lại để tra.
- Trạng thái: **NHÁP, loại nặng, chờ Chiến** (Claude viết 10/12/2026 trong vòng lặp vắng mặt). Chưa code. **Chiến chốt 10/12: chưa cần, gác lại.**
- Nguồn: `Kazuko_FnB.Data/KazukoConnection.cs` (hiện chỉ `FbServerType.Embedded`); `POS TAP/Data/conn.dat` (4 dòng: số phiên bản, kiểu "Embbeded-DATA", tên tệp, mật khẩu đã mã hóa, cờ). **Không đọc được mã gốc xử lý chế độ server** (nằm trong `No1Lib`, bị làm rối), nên hành vi gốc của chế độ này **chưa có bằng chứng**; mọi mục dưới đây là đề xuất, không phải "giống app gốc".

## 1. Hiện trạng

- Bản mới luôn mở `DATA.FDB` bằng Firebird 2.5 embedded (một máy, một tiến trình ghi). Tab "Cơ sở dữ liệu" chỉ nhập tài khoản và mật khẩu, embedded bỏ qua cả hai.
- Quán nhiều máy (quầy, bếp, máy phụ) cần cùng một CSDL: chỉ làm được khi một máy chạy Firebird Server 2.5 và các máy còn lại nối qua mạng.

## 2. Đề xuất

1. Thêm lựa chọn "Kiểu kết nối": **Nhúng (mặc định, như hiện nay)** hoặc **Máy chủ** (địa chỉ máy chủ, cổng mặc định 3050, đường dẫn tệp **trên máy chủ**, tài khoản, mật khẩu).
2. Chỉ admin đổi; nút "Thử kết nối" chạy `SELECT 1` và đọc phiên bản schema, báo lỗi dễ hiểu (không tới máy chủ, sai mật khẩu, sai đường dẫn); đổi xong phải khởi động lại app.
3. Mật khẩu lưu mã hóa DPAPI `CurrentUser` (cùng cách HĐĐT), không ghi nhật ký, không đưa vào chuỗi hiển thị.
4. `BuildConnectionString` chọn `Embedded` hoặc `Default` theo cấu hình; mọi nơi gọi đã đi qua `KazukoConnection` nên không đổi chỗ khác. Pooling vẫn tắt.
5. Không đổi cấu trúc CSDL. Sao lưu/phục hồi, tạo CSDL mới ở chế độ server: **chưa làm** (đường dẫn nằm trên máy chủ, cần cách riêng).
6. Các tệp phụ cạnh CSDL (`_APPFOOD.FDB`, tệp HĐĐT, TV...) hiện tính theo đường dẫn cục bộ: ở chế độ server phải quyết định máy nào giữ chúng (câu hỏi 3).

## 3. Rủi ro

- Hai máy cùng ghi: các luật khóa/trùng số phiếu hiện viết cho nhiều phiên trong một tiến trình; chưa kiểm khi nhiều tiến trình thật sự song song (số phiếu, tồn kho, bàn đang mở).
- Poller AppFood, in bếp tự động, KDS sẽ chạy trên **mọi máy**: có thể nhận đơn hay in trùng (brief AppFood polling đã nêu).
- Mạng chập chờn giữa lúc thanh toán: cần giao dịch trọn gói (đã dùng giao dịch ở các luồng tiền, chưa kiểm khi mất kết nối).

## 4. Câu hỏi cho Chiến

1. Quán nào đang cần chạy nhiều máy ngay? Nếu chưa có, đề xuất gác lại (chỉ giữ spec).
2. App gốc ở chế độ server dùng Firebird Server cài sẵn hay đóng gói kèm? Có tệp cấu hình mẫu của một quán đang chạy server (đã bỏ mật khẩu) để đối chiếu không?
3. Tệp phụ (AppFood, HĐĐT, TV) đặt trên máy chủ hay mỗi máy một bản? Đề xuất: chỉ một "máy chủ ứng dụng" chạy poller và in tự động.
4. Cho phép đổi kiểu kết nối ngay trong app, hay chỉ qua tệp cấu hình do người cài đặt sửa?
5. Cần phiên bản Firebird Server nào (2.5 như hiện tại)? Cổng và tường lửa do ai cấu hình?

## 5. Nghiệm thu (khi được duyệt)

- [ ] K1. Chọn Nhúng: hành vi y hệt hiện nay.
- [ ] K2. Chọn Máy chủ: Thử kết nối đúng/sai từng trường hợp có thông báo rõ; mật khẩu không lộ ở tệp cấu hình hay nhật ký.
- [ ] K3. Hai máy cùng bán, cùng nhập phiếu: số phiếu không trùng, tồn kho đúng.
- [ ] K4. Build x86 đạt; mỗi tệp `.cs` mới tối đa 500 dòng.
