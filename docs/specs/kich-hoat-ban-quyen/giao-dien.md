# Giao diện

Dùng token + `ThemeManager`, như hai hộp đang có. Desktop (`LicenseDialog`) và cảm ứng (`TouchLicenseForm`) cùng hành vi, cùng câu chữ.

## Hộp Đăng ký bản quyền
- Ô "Mã đăng ký" thành ô nhiều dòng; thêm nút "Nạp từ file..." (đọc file `.key` hoặc `.txt`).
- "Cập nhật":

| Trường hợp | Câu báo |
|---|---|
| Để trống | Mời bạn nhập mã đăng ký |
| Sai dạng hoặc sai chữ ký | Mã đăng ký không đúng. |
| Mã của máy khác | Mã đăng ký này cấp cho máy khác. |
| Không ghi được file | Không lưu được mã đăng ký. Hãy chạy phần mềm bằng quyền quản trị rồi thử lại. |
| Đúng | Đăng ký bản quyền thành công. (đóng hộp, thanh trạng thái đổi ngay) |

- Đã đăng ký: Họ và tên, Đơn vị, Mã đăng ký hiện sẵn, chỉ đọc; vẫn nạp được mã khác đè lên.

## Hộp Thông tin phần mềm
| Dòng | Đã đăng ký | Chưa |
|---|---|---|
| Họ và tên, Đơn vị | theo mã | Chưa đăng ký |
| Mã đăng ký | Đã đăng ký ngày dd/MM/yyyy | Bạn còn N ngày dùng thử. / Đã hết hạn dùng thử. |
| Phiên bản | Bản quyền vĩnh viễn | Dùng thử |
| Bảo hành | Đến dd/MM/yyyy (quá ngày: Đã hết bảo hành) | Chưa đăng ký |

Nút "Đăng ký" giữ nguyên.

## Thanh trạng thái
- Đã đăng ký: "Đăng ký bản quyền: Đã đăng ký".
- Chưa: giữ "Dùng thử, còn N ngày"; N = 0: "Đã hết hạn dùng thử".

## Khi bị chặn
"Phần mềm đã hết hạn dùng thử. Vui lòng đăng ký bản quyền để tạo mới." Desktop và cảm ứng: kèm lựa chọn mở hộp Đăng ký. Điện thoại order: hiện câu trên, không có nút.

## Tool cấp mã (`tools/license/`, project riêng, không vào bộ cài)
Console, hỏi từng bước:
- `tao-khoa`: sinh cặp khóa; khóa riêng ghi ra file đã mã hóa bằng mật khẩu (PBKDF2 + AES + HMAC) ở đường dẫn **ngoài repo**; in khóa công khai để dán vào app. Không ghi đè file khóa đã có.
- `cap-ma`: nhập mật khẩu, mã máy, họ tên, đơn vị, số tháng bảo hành; in mã, lưu file `.key`, ghi sổ `.csv` cạnh file khóa.
