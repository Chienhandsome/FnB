# Nghiệp vụ: thư mục data mặc định

## Đường dẫn mặc định

- `DefaultDataDirectory` = `%ProgramData%\KAZUKO FnB\Data` (lấy qua `Environment.SpecialFolder.CommonApplicationData`, không ghi cứng `C:`).
- Tên file DB mặc định khi tạo mới: `DATA.FDB`. Đường dẫn gợi ý = `DefaultDataDirectory\DATA.FDB`.
- Tab "Cơ sở dữ liệu" (chế độ máy này): ô đường dẫn và hộp chọn nơi tạo mới mở sẵn ở thư mục này. Người dùng vẫn đổi được sang nơi khác như hiện nay; chọn nơi khác thì dùng đúng nơi đó, không ép về mặc định.

## Khi nào đường dẫn mặc định có hiệu lực

| Tình huống | Hành vi |
|---|---|
| Máy mới, chưa lưu `DatabasePath` | Gợi ý `DefaultDataDirectory\DATA.FDB`. Chưa có file thì "Tạo dữ liệu mới" tạo đúng ở đó. |
| Máy đã lưu `DatabasePath` (kể cả trên Desktop) | Giữ nguyên, không hỏi, không chuyển. File phụ vẫn cạnh DB đó. |
| `DatabasePath` trống nhưng có `Database\DATA.fdb` cạnh exe/thư mục cha (máy dev) | Giữ hành vi hiện tại (tìm `Database\DATA.fdb`). Mặc định mới chỉ áp khi không tìm thấy. |
| Chế độ máy chủ (kết nối Firebird qua mạng) | Không đổi; thư mục data mặc định chỉ dành cho chế độ máy này. |

## File phụ

Không đổi quy tắc: tên và vị trí file phụ suy từ đường dẫn DB (`DATA.FDB` → `DATA_HDDT.FDB`, `DATA_TRAM.FDB`, `DATA_APPFOOD.FDB`, cùng thư mục). Tạo DB ở thư mục mặc định thì cả bộ nằm gọn ở đó mà không sửa code đặt tên file phụ.

## Sao lưu

- Thư mục sao lưu mặc định (khi `DuongDanSaoLuu` rỗng) đổi từ `<thư mục app>\Data\Backup\` thành `DefaultDataDirectory\Backup\`. Quy tắc tên `bak_MM_dd_yyyy.gbk`, giữ 29 bản mới nhất: giữ nguyên ([sao-luu-tu-dong.md](../sao-luu-tu-dong.md)).
- Máy đã đặt `DuongDanSaoLuu` riêng: giữ nguyên.
- Máy để trống `DuongDanSaoLuu` và đã có bản sao lưu ở `<thư mục app>\Data\Backup\`: bản cũ nằm yên, không chuyển, không xóa; "đến hạn" tính theo thư mục mới nên lần đăng nhập đầu sau nâng cấp sẽ sao lưu thêm một bản mới. Chấp nhận.

## Quyền ghi

Bộ cài chạy quyền thường (`PrivilegesRequired=lowest`), không tạo được thư mục trong `ProgramData`. Vì vậy **app** tạo `DefaultDataDirectory` lúc cần (mở tab CSDL hoặc "Tạo dữ liệu mới"):

1. Tạo thư mục (và thư mục cha `KAZUKO FnB`) nếu chưa có.
2. Cấp nhóm `Users` quyền Modify, kế thừa cho file và thư mục con, để tài khoản Windows khác trên cùng máy cũng ghi được (mặc định, file tạo bởi tài khoản này chỉ tài khoản khác đọc được).
3. Cấp quyền không được (ví dụ chính sách máy cấm): không chặn; báo một dòng ngắn "Thư mục data đã tạo nhưng chưa cấp quyền cho các tài khoản khác" và vẫn dùng được với tài khoản hiện tại.
4. Không tạo được thư mục (không ghi được `ProgramData`): báo lỗi rõ ràng và để người dùng chọn nơi khác, không im lặng đổi sang chỗ khác.

## Gỡ cài đặt

Không đổi: gỡ app không xóa `DefaultDataDirectory` (dữ liệu bán hàng được giữ, đúng thông báo hiện tại của bộ gỡ). Nên thư mục `ProgramData\KAZUKO FnB` còn lại sau khi gỡ là có chủ ý; [Test-Installer.ps1](../../../tools/check/Test-Installer.ps1) khai `-Allow` cho đường dẫn này khi thử trên máy đã tạo dữ liệu.
