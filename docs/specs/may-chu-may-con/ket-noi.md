# Kết nối, cài đặt, đứt mạng, key

## 1. Cách kết nối
Máy chủ chạy **Firebird 2.5.9 Server** (kiểu SuperServer) dạng dịch vụ Windows. Mọi máy, kể cả app trên chính máy chủ, đều nối qua dịch vụ này.

| Cách | Vì sao chọn hoặc bỏ |
|---|---|
| **Firebird 2.5 Server** (chọn) | Mở thẳng `DATA.FDB` hiện có, không chuyển đổi. Giữ nguyên câu SQL. Có khóa và giao dịch thật. Máy con vẫn bán khi app ở máy chủ đóng, miễn PC còn bật |
| Chia sẻ thư mục, máy con mở tệp nhúng | Dễ hỏng tệp dữ liệu. Cấm |
| Máy con gọi máy chủ web như điện thoại | Phải viết lại mọi màn hình thành lệnh web |
| Firebird 3 trở lên | Phải chuyển đổi dữ liệu, app gốc không mở được nữa |

- Máy con không cài Firebird: thư viện của app tự nói chuyện qua mạng. App vẫn 32-bit; dịch vụ là chương trình riêng nên 32 hay 64-bit đều được. Đóng gói bản 32-bit để chạy trên mọi Windows mà bộ cài đang hỗ trợ.
- Dịch vụ tên riêng `KivaroFnBServer`, cổng riêng **3055**, bận thì thử tới 3064. Không đụng Firebird khác đang có trên máy (thường ở 3050).
- Trong app, nơi chứa dữ liệu là một kiểu dùng chung `DataLocation` (máy này, hoặc máy chủ + cổng + tên dữ liệu). Mọi chỗ đang `File.Exists` hay ghép đường dẫn cạnh `DATA.FDB` phải đi qua kiểu này.

### Tệp phụ
- `_TRAM`, `_HDDT`, `_APPFOOD` nằm trên máy chủ, máy con mở qua dịch vụ như `DATA.FDB`.
- Thêm tệp phụ `_MAYCON.FDB` (cùng kiểu các tệp phụ đã có): danh sách máy con, phiên bản, bản sao key, tài khoản VietQR dùng chung. Sao lưu, phục hồi, xuất dữ liệu phải gồm cả tệp này.
- Cấu hình riêng từng PC (máy in, màn hình phụ, giao diện) vẫn lưu ở PC đó.

### Bảo mật
- Mật khẩu Firebird sinh ngẫu nhiên cho từng quán khi bật máy chủ. Không dùng `masterkey`, không hiện ra màn hình, không ghi nhật ký. Mỗi máy lưu dạng mã hóa của Windows (DPAPI).
- Firebird 2.5 chỉ tính 8 ký tự đầu của mật khẩu, không mã hóa đường truyền và đã ngừng phát triển. Vì vậy chỉ mở trong mạng nội bộ, tường lửa chỉ nhận máy cùng mạng, và khuyên quán tách Wi-Fi khách.
- Dịch vụ chỉ được mở thư mục dữ liệu của Kivaro (`DatabaseAccess = Restrict`), chạy bằng tài khoản Windows ít quyền.
- Tệp dịch vụ nằm trong `Program Files`, không nằm trong thư mục cài của người dùng, để người thường không thay được.
- Tài khoản dùng chung có toàn quyền trên dữ liệu: người lấy được mật khẩu trên một máy con sẽ đọc được hết. Chấp nhận trong đợt này.

## 2. Bật máy chủ
Vẫn **một bộ cài**. Vai trò chọn trong app, mặc định "Máy này" như cũ.

Quản trị ▸ **Máy chủ và máy con** ▸ "Dùng máy này làm máy chủ" (chỉ admin):
1. Kiểm: dữ liệu nằm trên ổ trong máy, bản cảm ứng và app khác đang mở dữ liệu đã đóng.
2. Sao lưu an toàn. Lỗi thì dừng.
3. Hỏi quyền quản trị Windows **một lần**: chép tệp dịch vụ, tạo dịch vụ tự chạy cùng Windows, mở tường lửa.
4. Nối thử qua dịch vụ rồi mới đổi cấu hình. Bước nào hỏng thì gỡ phần đã làm, quay về dạng cũ, báo đúng bước.
5. Nhắc: đặt PC không tự ngủ, nên cắm dây mạng.

"Thôi làm máy chủ" làm ngược lại và cảnh báo số máy con sẽ mất kết nối. Gỡ app cũng gỡ dịch vụ và luật tường lửa, giữ dữ liệu.

## 3. Ghép máy con
- Máy chủ bấm "Thêm máy con": hiện tên máy, địa chỉ IP, **mã ghép 6 số** dùng một lần, hết hạn sau 10 phút. Sai 5 lần thì hủy mã.
- Máy con, màn đăng nhập ▸ Cơ sở dữ liệu ▸ "Nối tới máy chủ": nhập địa chỉ và mã, bấm **Kiểm tra và ghép**. Lúc ghép, app ở máy chủ phải đang mở.
- Mật khẩu Firebird gửi sang phải được mã hóa bằng khóa sinh từ mã ghép và số ngẫu nhiên hai bên; không gửi chữ thường qua mạng.
- Nhớ cả tên máy và IP: IP đổi thì tự thử theo tên. Khuyên đặt IP cố định.
- Kiểm tra báo từng dòng Đạt/Lỗi kèm cách sửa: thấy máy chủ, cổng mở, đúng mật khẩu, đúng phiên bản, còn lượt máy con, lệch giờ.
- Máy con lệch giờ quá 2 phút thì cảnh báo. Giờ ghi vào phiếu lấy theo **giờ máy chủ**.
- Máy chủ có danh sách máy con: tên, lần cuối thấy, phiên bản, nút Đổi tên, **Gỡ**. Gỡ thì máy đó bị chặn từ lần kiểm tiếp theo, chậm nhất 1 phút.

## 4. Đứt mạng hoặc máy chủ tắt
- Máy con dò máy chủ mỗi 5 giây ở luồng nền, mỗi lần chờ tối đa 2 giây; hỏng 2 lần liền thì coi là đứt.
- Hiện lớp phủ "Mất kết nối tới máy chủ <tên>. Đang thử lại…". Giữ nguyên màn đang làm và chữ đang gõ. Có mạng thì tự mở lại và nạp lại bàn, bill.
- Lệnh đang chạy lúc đứt không được làm đứng app: quá 15 giây thì cắt kết nối.
- **Không bán khi đứt mạng.** Các máy khác và máy chủ vẫn bán bình thường.
- Dữ liệu: mỗi thao tác ghi trọn hoặc không ghi gì.
- Đứt đúng lúc bấm Lưu hoặc Thanh toán thì chưa biết đã ghi chưa. App **không tự bấm lại**; nối lại xong tra theo mã bill hoặc phiếu rồi báo "Hóa đơn … đã thanh toán" hoặc "Chưa thanh toán, mời làm lại". Đã thanh toán mà chưa in thì mời bấm In lại.
- Máy con chết giữa lúc ghi: máy chủ phải nhả khóa của nó trong 60 giây (Firebird mặc định có thể tới 2 giờ, đợt 1 phải thử và chọn cách). Bàn đang giữ tự nhả sau 120 giây như app gốc.

## 5. Lệch phiên bản
- Mọi máy phải **cùng số phiên bản**. App ở máy chủ ghi phiên bản vào `_MAYCON.FDB`; máy con so khi đăng nhập và khi nối lại.
- Khác thì máy con không vào được, báo số của hai máy và máy nào cần cập nhật.
- Thứ tự cập nhật: sao lưu, máy chủ trước, rồi máy con. Chỉ máy chủ nâng cấp cấu trúc dữ liệu.

## 6. Key và số máy con
Đã đọc `KivaroKey.cs`: key là các dòng `tên=giá trị` có chữ ký, gắn với một máy; app đang chạy bỏ qua dòng lạ. Đề xuất:
- Thêm dòng `clients=N` vào phần có chữ ký. Không có dòng này thì N = 0, tức key đã cấp vẫn dùng cho 1 máy.
- Máy con không cần key và không tự tính ngày dùng thử. Nó đọc bản sao key của máy chủ trong `_MAYCON.FDB`, tự kiểm chữ ký, hạn và N.
- Đếm theo **máy đã ghép**, không đếm máy đang mở. Đủ N thì không ghép thêm; gỡ một máy thì có lại một lượt. Điện thoại, màn hình bếp, TV không tính.
- N giảm: giữ các máy ghép trước, các máy ghép sau cùng bị chặn. Máy chủ không bị ảnh hưởng.
- Key máy chủ bị khóa hoặc hết hạn thì máy con khóa theo.
- Giới hạn: người rành kỹ thuật có toàn quyền trên máy chủ vẫn có thể lách. Đủ cho bán hàng, không phải chống phá khóa.

Máy chủ cấp key và trang quản trị phải thêm ô "Số máy con" thì mới bán được theo số lượng. Việc này ngoài repo, xem câu hỏi 1.
