# Thư mục data mặc định

Spec: [thu-muc-data-mac-dinh](../specs/thu-muc-data-mac-dinh/index.md) (ĐÃ DUYỆT 20/12/2026). Làm theo `kazuko-patch`, base `8a32bb6`, chưa commit.

- Mới: `Services/AppPaths.cs` (`DefaultRoot` = `%ProgramData%\KAZUKO FnB`, `DefaultDataDirectory` = `...\Data`, `DefaultDatabasePath`, `EnsureDefaultDataDirectory()` tạo thư mục và cấp `Users` Modify kế thừa; lỗi cấp quyền trả cảnh báo, không chặn).
- `DatabaseService.CreateFromTemplate`: đích nằm trong thư mục data mặc định thì gọi `EnsureDefaultDataDirectory`, cảnh báo ở `LastWarning`; nơi khác như cũ.
- `DatabaseMaintenanceService`: `NewDatabaseInitialDirectory` thành thuộc tính trỏ thư mục mặc định (trước là `C:\Users\Public`), thêm `PrepareNewDatabaseInitialDirectory()`; cảnh báo nối vào thông báo tạo mới.
- `LoginForm`: ô đường dẫn gợi ý `...\Data\DATA.FDB` khi chưa lưu đường dẫn; "Tạo dữ liệu mới" mở sẵn thư mục đó. Menu Tạo mới CSDL và form cảm ứng cũng mở thư mục đó.
- `AutoBackupService` / `DataWipeService`: gốc mặc định đổi từ thư mục app sang `AppPaths.DefaultRoot`, nên sao lưu mặc định vào `...\Data\Backup\`. Tham số `appBaseDirectory` giữ nguyên, selftest truyền riêng nên không đổi.
- Máy đã lưu `DatabasePath` hoặc `DuongDanSaoLuu`: không đụng.

Đã kiểm: build (`dotnet msbuild`, máy không có MSBuild.exe của VS), `Test-Rules.ps1` ĐẠT (cảnh báo: `LoginForm.cs` 852 → 860 dòng, file cũ).
Chưa kiểm (chưa chạy app, không selftest): AC1 đến AC11, nhất là cấp quyền `Users` thật và tài khoản Windows thứ hai (AC8), thư mục `ProgramData` không ghi được (AC9). `SelfTest.HeThong.cs:271` so `InitialDirectory` với hằng cũ, nay là thuộc tính; chưa chạy.

## Sửa lỗi 20/12/2026 (sau lần chạy thử app)

- Lỗi: sao lưu tự động chạy lúc đăng nhập tạo `...\Data` bằng `Directory.CreateDirectory`, không cấp quyền; `EnsureDefaultDataDirectory` thấy thư mục có rồi nên bỏ qua. Kết quả: `Users` chỉ có đọc và tạo file, không sửa được (AC8 sai nếu sao lưu chạy trước "Tạo dữ liệu mới").
- Sửa: `EnsureDefaultDataDirectory` không bỏ qua theo "thư mục đã có" nữa, mà kiểm `Users` đã đủ Modify (kế thừa) chưa, thiếu thì cấp. Thêm `AppPaths.EnsureDirectory(dir)`: thư mục trong `...\Data` đi qua hàm trên; `AutoBackupService` và `DataWipeService` dùng nó thay `Directory.CreateDirectory`.
- Đã thử: build ĐẠT, `Test-Rules` ĐẠT; gọi hàm từ DLL mới trên thư mục thật đang thiếu quyền: `Users` thành Modify (kế thừa xuống `Backup`), gọi lần 2 không đổi và không cảnh báo.
- Chạy thử app 20/12: "Tạo mới cơ sở dữ liệu" mở sẵn `...\Data`, tạo `DATA.FDB` đúng bằng `TEMPLATE.FDB` (AC1, AC2 đạt). AC8 mới thử phần cấp quyền, chưa thử đăng nhập tài khoản Windows thứ hai.
