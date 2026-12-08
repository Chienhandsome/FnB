# Order từ xa: kỹ thuật, bảo mật, mạng

## 1. Server nhúng

- Chạy trong tiến trình app desktop (C6), lớp mới ở `Kazuko_FnB.Services/Remote/` (luật, phiên, định tuyến lệnh) và
  `Kazuko_FnB.UI/Remote/` (khởi động/dừng, phát sự kiện làm tươi màn hình). **Không SQL trong lớp server**: mọi việc đi
  qua `TableService` / `LoginService` / các service sẵn có.
- Dùng `System.Net.HttpListener` (có sẵn trong .NET 4.8, không thêm thư viện). Nghe ở `http://+:<cổng>/`.
  Cổng mặc định **8686** (không dùng 6868 để tránh đụng server gốc nếu cài chung máy), sửa được ở tab Từ xa.
- Mỗi request chạy trên luồng nền, **mỗi request một kết nối DB riêng** như server gốc; không đụng luồng giao diện, chỉ
  gửi sự kiện làm tươi sang UI bằng `BeginInvoke`.
- Server **chỉ chạy khi app đã đăng nhập** và tab/cấu hình bật. Đăng xuất hoặc đóng app thì dừng; điện thoại báo
  "Mất kết nối với máy quầy. Đang thử lại…" và tự thử lại 5 giây một lần.
- Đóng cửa sổ app khi server đang chạy: hỏi "Đang bật order từ xa. Thu xuống khay để điện thoại vẫn order được?"
  [Thu xuống khay] [Thoát hẳn] [Hủy].
- Chạy cùng lúc tối đa khoảng **20 thiết bị** (quán vừa và nhỏ); không giới hạn cứng, chỉ là mức nghiệm thu.

## 2. Web app

- HTML + CSS + JavaScript thuần (không framework, **không tải gì từ internet**: quán có thể mất mạng ngoài mà LAN vẫn
  chạy). Nhúng làm resource trong exe, server trả thẳng; cập nhật app desktop là web app mới theo.
- Màu lấy từ bảng màu đang chọn của `ThemeManager`, server xuất thành biến CSS (`/theme.css`), không hard-code màu.
- Lệnh: `GET` để đọc, `POST` JSON để ghi; trả `{ ok, data, message }`. Danh sách lệnh và hàm service tương ứng ghi ở
  [nghiem-thu.md](nghiem-thu.md) bước 2 khi làm; nguyên tắc: một lệnh = một hàm service desktop, không có lệnh "sửa cột tự do".
- Ảnh món/nhóm: `GET /img/<id>` từ `LoadMenuImages`, có cache trình duyệt; không có ảnh thì trả ảnh rỗng (gốc trả rỗng gây lỗi).
- Chống gửi trùng: mỗi lệnh ghi kèm mã lệnh ngẫu nhiên do điện thoại sinh; server nhớ 200 mã gần nhất của phiên, gặp lại
  thì trả kết quả cũ, không làm lần hai (mạng chập chờn bấm thêm món hai lần, thanh toán hai lần).

## 3. QR, mã kết nối, phiên

- QR = `http://<IP máy quầy>:<cổng>/?k=<mã kết nối>`. Mã kết nối: 16 ký tự ngẫu nhiên, sinh lần đầu bật, lưu ở máy quầy,
  nút **"Đổi mã kết nối"** (mọi điện thoại đang dùng phải quét lại).
- Máy có nhiều IP (Wi-Fi + dây, máy ảo): tab Từ xa liệt kê mọi IPv4 đang có, chọn một làm IP trong QR (mặc định IP của
  card có default gateway). Có ô nhập tay IP/tên máy cho trường hợp chuyển cổng qua router (§5).
- Phiên: cookie `HttpOnly`, mã phiên ngẫu nhiên 32 byte, chỉ lưu trong bộ nhớ server (khởi động lại app thì đăng nhập lại).
  Điện thoại lưu mã kết nối + tên đăng nhập gần nhất để lần sau không phải quét lại; **không lưu mật khẩu**.
- Sai mật khẩu 5 lần liên tiếp từ một IP: khóa IP đó 5 phút.

## 4. Bảo mật (khác server gốc)

| Server gốc | Bản viết lại |
|---|---|
| Đăng nhập chỉ bằng mã, mật khẩu trên URL | Tài khoản + mật khẩu qua `POST`, `LoginService` |
| SQL ghép chuỗi | Không SQL ở server; service dùng tham số |
| 28/38 lệnh không kiểm quyền, tin `USERID` client gửi | Người dùng lấy từ phiên; kiểm quyền mọi lệnh |
| Trả mật khẩu giảm đồ về thiết bị | Mật khẩu giảm đồ kiểm ở server, không bao giờ gửi ra |
| Ai trong mạng cũng gọi được | Phải có mã kết nối và phiên |

Giới hạn còn lại: **HTTP không mã hóa** trong mạng nội bộ (HTTPS cần chứng chỉ mà điện thoại tin, rất khó với IP nội bộ).
Người cùng mạng có công cụ bắt gói có thể đọc được mật khẩu. Biện pháp: tách Wi-Fi khách (§5), đổi mã kết nối khi nghi lộ.
Chiến chấp nhận (Q2, chốt 08/12).

## 5. Các kiểu mạng (C8)

Điều kiện duy nhất: **điện thoại mở được `http://<IP máy quầy>:<cổng>`**. Không dùng dò tìm tự động (broadcast không qua router).

| Kiểu mạng ở quán | Chạy được? | Cần làm |
|---|---|---|
| Một router, hoặc router phụ / bộ kích sóng chỉ phát Wi-Fi (cùng dải 192.168.x.x) | Được | Đặt IP cố định cho máy quầy |
| Router nối tầng, **máy quầy ở router trên**, điện thoại ở router dưới | Được | IP cố định máy quầy; QR dùng IP mạng trên |
| Router nối tầng, **máy quầy ở router dưới**, điện thoại ở router trên | Không, trừ khi cấu hình | Chuyển cổng (port forward) `<cổng>` trên router dưới về máy quầy, QR dùng IP WAN của router dưới; hoặc chuyển router dưới sang chế độ Access Point |
| Wi-Fi khách tách riêng (guest / client isolation) | Điện thoại nhân viên **không** được ở mạng khách | Cho điện thoại nhân viên vào Wi-Fi nội bộ; giữ khách ở mạng khách |
| Điện thoại dùng 4G | Không | Nhắc nhân viên bật Wi-Fi quán |

Tab Từ xa có nút **"Kiểm tra"**: server tự gọi `http://<IP trong QR>:<cổng>/ping` và báo được/không; điện thoại không vào
được mà kiểm tra ở máy quầy đạt thì nghi tường lửa hoặc mạng tách, hiện gợi ý theo bảng trên.

## 6. Cài đặt lần đầu trên máy quầy

Windows cần 2 việc có quyền quản trị: đăng ký địa chỉ nghe (`netsh http add urlacl url=http://+:<cổng>/ user=<Everyone>`)
và mở cổng tường lửa (`netsh advfirewall firewall add rule … localport=<cổng> profile=private,domain`).
Tab Từ xa có nút **"Cài đặt mạng (cần quyền quản trị)"**: chạy hai lệnh trên qua UAC một lần, báo kết quả; đổi cổng thì
làm lại. Bật server khi chưa cài: báo "Chưa cài đặt mạng cho order từ xa. Bấm 'Cài đặt mạng'." Mạng Windows đang ở chế độ
**Public** thì nhắc chuyển sang Private (luật tường lửa chỉ mở cho Private/Domain).

Hướng dẫn cài cho kỹ thuật viên (trong tab, nút "Hướng dẫn"): (1) đặt IP cố định cho máy quầy (DHCP reservation trên
router hoặc IP tĩnh trong Windows) — IP đổi thì QR in sẵn hỏng; (2) Cài đặt mạng; (3) bật server; (4) Kiểm tra; (5) dùng
một điện thoại trong Wi-Fi nhân viên quét thử; (6) in QR dán ở quầy.

## 7. Cấu hình lưu ở đâu

File `remote-order.dat` cạnh exe của máy quầy (như `kitchen-printers.dat`): bật/tắt, cổng, IP chọn cho QR, mã kết nối.
Không ghi vào `DATA.FDB`, không đổi cấu trúc DB. Không đưa vào sao lưu CSDL (thuộc máy, không thuộc dữ liệu).
