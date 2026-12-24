# Giao diện

Mọi màn dùng design token và `ThemeManager`, không cuộn dọc, đúng ở 100–150% DPI. Bản cảm ứng có cùng nội dung, nút to.

Ảnh mẫu Chiến gửi 24/12: `DONG_BO_KIVARO/man-mau/` (1: khóa và khai báo; 2: chờ và đã kích hoạt; 3: bản mới có 7 ngày dùng thử). Ảnh quyết định **bố cục, màu, kiểu nút**; chữ và số nút theo KV vì ảnh 1, 2 là bản cũ hơn.

## 1. Khung chung của màn Đăng ký
- Dải đầu `#85CED1`: hình chìa khóa cam và "Đăng ký sử dụng Kivaro" chữ trắng đậm. Thân nền trắng, nhãn đậm nằm trên ô.
- Nút phụ xám nhạt, nút chính nền `#85CED1`; cả hai chữ **đậm màu tối**. "Tôi đã có key" góc trái dưới; các nút còn lại góc phải dưới, nút chính ngoài cùng.
- Mở lại ở mục "Đăng ký" (đổi tên mục `help.license` "Đăng ký bản quyền..." hiện có, giữ chỗ trên menu).

## 2. Các trạng thái
| Trạng thái | Nội dung | Nút bên phải |
|---|---|---|
| Khai báo | Câu đầu theo KV §7, số ngày lấy thực tế. Các ô theo KV §7 | Để sau, **Gửi** (hình chìa khóa) |
| Đã gửi, còn ngày thử | "Đã gửi, dùng thử được ngay" (xanh lá). "Còn N ngày dùng thử, cứ bán hàng bình thường. Khi Kivaro kích hoạt, phần mềm tự chuyển sang bản chính thức." | Sửa thông tin, **Vào dùng ngay** |
| Đã gửi, hết ngày thử | "Đang chờ Kivaro kích hoạt" (cam). "Kivaro đã nhận thông tin cửa hàng. Khi được kích hoạt, phần mềm tự mở khóa, không cần làm gì thêm." | Sửa thông tin, **Đóng** |
| Đã kích hoạt | "Đã kích hoạt" (xanh lá), "Cửa hàng: …", "Dùng tới dd/MM/yyyy" | **Đóng** |

- Ba trạng thái sau có ô "Mã máy (đọc cho Kivaro khi cần hỗ trợ)" chỉ đọc và nút **Sao chép**. Màn đang mở tự chuyển trạng thái khi nhận key.
- Khai báo: thứ tự ô theo KV §7 và `man-khai-bao.png` (mã số thuế trên cùng, để tự điền các ô sau). Ảnh trong `man-mau/` xếp tên cửa hàng trên cùng.
- Lỗi: một dòng đỏ đậm trên hàng nút, ví dụ "Mã số thuế chưa đúng, phải có 10, 12 hoặc 13 số.", đưa con trỏ vào ô sai. Máy chủ từ chối thì hiện nguyên câu của máy chủ. Chữ đã gõ giữ nguyên.
- Đang gửi thì khóa nút Gửi, không đứng màn. Sửa thông tin: điền sẵn điều đã khai.

## 3. Tôi đã có key
Mã máy kèm **Sao chép**, ô dán key nhiều dòng, nút **Kích hoạt**, **Đóng**. Sai thì hiện đúng lý do từ `KeyInfo.Reason`.

## 4. Màn khóa
- Theo ảnh 1: nền tối, lý do màu cam nhạt trên cùng, dưới là chữ trắng đậm: "Quý khách vui lòng liên hệ Kivaro (Điện thoại …) để được hỗ trợ! Xin cảm ơn Quý khách đã tin dùng Kivaro FnB!"
- Liên hệ (điện thoại, Zalo, email) lấy từ máy chủ; trống hết thì bỏ phần trong ngoặc.
- Bốn nút theo KV §8: **Đăng ký** (nút chính), **Chọn dữ liệu**, **Xuất dữ liệu**, **Thoát**. Ảnh chỉ có ba nút vì là bản cũ.
- Hộp nằm giữa, phần app phía sau bị che kín và không bấm được. Nút X và Alt+F4 = Thoát; Esc không làm gì.
- **Chọn dữ liệu**: trỏ sang CSDL khác, đăng nhập lại, xét lại trạng thái. Không thêm ngày thử.
- Tự mở khi nhận được key.

## 5. Nhắc hạn
- Key còn từ 7 ngày trở xuống: nhãn ở Trang chủ và một lần nhắc mỗi ngày.
- Thanh trạng thái: "Đã kích hoạt, hạn dd/MM/yyyy" hoặc "Dùng thử, còn N ngày".

## 6. Thương hiệu
| Chỗ | Đổi thành |
|---|---|
| Tên app ở mọi tiêu đề, đăng nhập, menu, khay hệ thống, trang web điện thoại/KDS/TV/màn hình phụ, hộp Thông tin | Kivaro FnB |
| Khẩu hiệu ở màn đăng nhập | Chìa khóa vận hành, bứt phá doanh số |
| Chân hóa đơn | Powered by KIVARO |
| `AssemblyProduct`, `AssemblyTitle` | Kivaro FnB |
| Logo, biểu tượng | Lấy từ kivarosoft.tech, xem bảng dưới; không tự vẽ |

- Tên hiển thị lấy từ `ProductInfo.Name`; không ghi cứng rải rác như hiện nay (khoảng 20 chỗ).
- Chuỗi mã hóa nội bộ (`KazukoFnB.HDDT.v1`, `KazukoFnB.AppFood.v1`) giữ nguyên: đổi là không giải mã được mật khẩu đã lưu.

Logo đã tải về `DONG_BO_KIVARO/logo/` (24/12/2026):

| Tệp | Dùng làm |
|---|---|
| `icon-512.png` | `Assets/app.ico` (16–256), biểu tượng bộ cài, khay hệ thống, trang web |
| `logokivaro-wide.webp` (768×240, nền trong) | `Assets/logo.png`: đăng nhập, hộp Thông tin, nền sáng. Đổi sang PNG vì .NET Framework không đọc WebP |
| `kivaro-white.svg` | Logo trên nền tối; đổi sang PNG |

- `BrandLogo` đang cắt chữ K theo tọa độ ảnh cũ: phải đo lại hoặc dùng `icon-512.png`.
- Ảnh nền đăng nhập trên trang (`bannerlogin.webp`) ghi "PHẦN MỀM QUẢN LÝ BÁN HÀNG", không dùng cho FnB. Chưa có ảnh FnB thì nền đăng nhập và banner Truy cập nhanh dùng màu trơn kèm logo.

Màu:
- Thêm bảng màu "Kivaro" làm mặc định: chính `#85CED1`, nền có chữ trắng `#2E9EA4`. Vẫn giữ tính năng đổi bảng màu và các bảng cũ.
- Bỏ chuyển sắc ở mọi bảng màu. Đang có ở `FlatButton`, `MarqueeBar`, `PriceChoiceButton`, `QuickAccessCard`, `ThemedMenuStrip`, `ThemedDialog.Chrome`, `LoginForm`.
- Nút Xóa vẫn đỏ, chữ đậm.

## 7. Soát theo KV §9
Lập bảng đạt/chưa đạt cho từng dòng, sửa dòng chưa đạt: tiền dùng dấu phẩy, ô chọn danh mục có Thêm/Sửa/Tải lại/Danh mục, chức năng tắt thì ẩn, tài khoản ngân hàng sinh QR, màn điện thoại, mất mạng vẫn bán và in, lỗi không dùng từ kỹ thuật.
