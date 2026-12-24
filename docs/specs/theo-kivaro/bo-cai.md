# Bộ cài và thư mục

## 1. Tên và chỗ để
| | Mới |
|---|---|
| Tên | Kivaro FnB |
| Tệp | `KivaroFnB-Setup-<phiên bản>.exe` |
| AppId | GUID mới, tạo một lần rồi giữ mãi |
| Dữ liệu chung | `C:\ProgramData\Kivaro FnB` (key, mốc dùng thử); CSDL ở `Data\`, sao lưu ở `Data\Backup\` |
| Cấu hình người dùng | `%APPDATA%\Kivaro FnB`, `%LOCALAPPDATA%\Kivaro FnB` |
| Lối tắt | Start Menu "Kivaro FnB"; thư mục Desktop "Kivaro FnB" với 3 mục như cũ |

- Thư mục dữ liệu chung cấp nhóm Users quyền sửa, dùng lại cách của `AppPaths`.
- Không chuyển dữ liệu từ thư mục KAZUKO cũ (chưa có khách). Không tự xóa thư mục cũ trên máy dev.
- Cho một lần mở mỗi chế độ (desktop, cảm ứng) trên một tài khoản Windows; mở lần hai thì đưa cửa sổ đang chạy lên. Tên khóa riêng của Kivaro FnB.

## 2. Cổng điện thoại
Mặc định 8240. Cổng bận thì thử tiếp tới 8260, dùng cổng nào thì mã QR và luật tường lửa theo cổng đó. Hết dải thì báo cho khách. Người dùng tự đặt cổng khác thì giữ.

## 3. Cài đè
- Giữ dữ liệu và cấu hình.
- Trước khi app nâng cấp cột CSDL: tự sao lưu (hiện `MainDbUpgradeStep` chỉ hỏi, bấm Không vẫn nâng cấp). Sao lưu lỗi thì không nâng cấp và báo.

## 4. Gỡ
1. Trình gỡ gọi `Kazuko_FnB.exe --truoc-khi-go`.
2. App hỏi tài khoản quản trị của CSDL đang dùng, đúng thì sao lưu vào `Data\Backup\`.
3. Sai tài khoản, bấm Hủy hoặc sao lưu lỗi: dừng gỡ.
4. Chưa có CSDL hoặc tệp CSDL không còn: bỏ qua bước hỏi.
5. Gỡ xong giữ `C:\ProgramData\Kivaro FnB` và registry mốc dùng thử.

Gỡ im lặng cũng phải qua bước trên. `Test-Installer.ps1` chạy khi chưa có CSDL nên không bị chặn; sửa đường dẫn theo dõi sang tên mới.
