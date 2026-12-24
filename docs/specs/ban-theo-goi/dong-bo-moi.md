# Chênh lệch với DONG_BO_KIVARO bản mới

Bản chuẩn trong spec [theo-kivaro](../theo-kivaro/index.md) là bản cũ. Dưới đây chỉ ghi phần KV mới có thêm.

| KV mới | App | Việc |
|---|---|---|
| Dòng `features` trong key | Chưa đọc | [phan-a-cach-lam.md](phan-a-cach-lam.md) §1 |
| `/api/v1/link`, `cloudflared`, `CF-Connecting-IP` | Chưa có gì | Mục 1 dưới |
| Chức năng tắt thì ẩn hẳn (§9) | Chưa soát hết | Làm cùng phần chặn theo gói |
| Quầy và điện thoại cùng lúc (§12) | Có một phần | Mục 2 dưới |
| Nghiệm thu 16–20 | Chưa kiểm | Cần máy chủ thật, Chiến hẹn |

## 1. Link Internet cho điện thoại
Khách bật ở màn "Từ xa" thì điện thoại ngoài wifi quán cũng vào được, địa chỉ dạng `https://….kivarosoft.tech`.

**Cách chạy theo KV**
1. App đã kích hoạt gửi mã máy, cổng và `secret` tự sinh; nhận `url` và `token`.
2. App tải `cloudflared` 2026.12.0, đối chiếu SHA-256 trong KV, sai thì không chạy.
3. Chạy đường hầm, chờ tối đa 20 giây, đứt thì tự nối lại. Tắt app là tắt đường hầm, cả khi app bị đóng ngang.

**An toàn, bắt buộc trước khi cho bật**
- **IP khách:** qua đường hầm, mọi yêu cầu đều đến từ `127.0.0.1`. `RemoteOrderRouter.GetClientIp` đang lấy IP kết nối, nên một người gõ sai mật khẩu nhiều lần sẽ **khóa cả quán**. Chỉ khi kết nối từ `127.0.0.1` mới tin `CF-Connecting-IP`.
- Tài khoản quản trị phải có mật khẩu. Dữ liệu mới của app để mật khẩu `admin` **trống**: chưa đặt thì không cho bật.
- `token` và `secret` mã hóa khi lưu, không ghi nhật ký. `token` chỉ gồm chữ, số và `+/=_-`, sai thì từ chối trước khi đưa vào dòng lệnh.
- Mã 409 (mất `secret`): báo liên hệ nơi bán, không tự tạo lại.
- Cookie đăng nhập đặt `Secure` khi vào bằng https.
- `/kds`, `/cd`, `/tv` qua Internet: chặn, chỉ cho gọi món.

`cloudflared` KV đưa là bản **64-bit**. App chạy 32-bit vẫn gọi được trên Windows 64-bit; Windows 32-bit thì ẩn chức năng.

Không gọi máy chủ thật khi viết: dùng máy chủ giả như đã làm với key.

## 2. Mục 12: quầy và điện thoại cùng lúc
| Yêu cầu | Hiện trạng | Ai làm |
|---|---|---|
| Chung một đường lưu | Đạt: điện thoại gọi cùng `TableService` | – |
| Số hóa đơn không trùng | **Hở** khi hai kết nối cùng mở ngày mới | Phiên máy con, đợt 1 |
| Cùng bàn chỉ một máy thành công | Khóa bàn so theo tài khoản, cùng tài khoản thì không chặn | Phiên máy con, đợt 1 |
| Trừ kho cùng lần ghi | Cùng một giao dịch; hai máy cùng bán món cuối còn hở | Phiên máy con, đợt 1 |
| Mã đơn do điện thoại sinh, chống trùng | Có mã theo từng yêu cầu (`X-Req-Id`), nhớ 200 mã gần nhất mỗi phiên, chỉ trong bộ nhớ. Tắt mở app thì mất | Spec này: nghiệm thu lại; nếu hở thì lưu xuống tệp phụ |
| Tự hiện thay đổi | Sơ đồ bàn trên điện thoại tự tải lại mỗi 5 giây. Bàn đang mở và màn quầy: chưa kiểm | Spec này |
| Mất kết nối giữ giỏ | Mỗi lần bấm món là gửi ngay, không có giỏ chờ. Cần thử: mất sóng thì báo rõ và không mất món đã gửi | Spec này |
