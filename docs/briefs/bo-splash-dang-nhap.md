# Brief: Bỏ splash, giữ màn đăng nhập tới khi màn chính sẵn sàng

- Chiến chốt 15/12: bỏ splash; bấm Đăng nhập thì màn đăng nhập đứng (chấp nhận đơ) tới khi màn chính vẽ xong rồi mới chuyển; không có lúc màn hình trống.
- Patch `D:\fnb-claude\patches\bo-splash-dang-nhap.patch`, base `48f2d1c`, chưa commit.
- `AppStartFlow.cs` (mới, ApplicationContext): vòng đăng nhập → khung chính → đăng xuất chạy trong một vòng thông điệp. Khung chính hiện và vẽ xong (Shown + Update) mới đóng màn đăng nhập. Trong lúc tạo khung chính, màn đăng nhập bị khóa (Enabled = false) để bấm thêm không mở hai lần.
- `LoginForm`: thêm `KeepOpenOnSuccess` + sự kiện `LoggedIn`; mặc định vẫn đóng như cũ (`--render-login` không đổi).
- `Program.cs`: thay vòng while bằng `Application.Run(new AppStartFlow(settings))`. Xóa `StartupSplash.cs`.
- Chống nhấp nháy (`WindowCloak.cs`): khung chính tạo và vẽ trong lúc bị DWM che (cloak), vẽ xong toàn bộ mới bỏ che đè lên màn đăng nhập, rồi mới đóng màn đăng nhập ở dưới. Màn đăng nhập cũng vẽ xong mới hiện. Đăng xuất: màn đăng nhập hiện đè lên trước khi khung chính đóng (FormClosing).
- Tự đăng nhập: không còn splash; lúc khởi động không có cửa sổ cho tới khi màn chính hiện.
- Lỗi khi tạo khung chính: mở khóa màn đăng nhập rồi văng lỗi như cũ.
- Đã kiểm: build, Test-Rules ĐẠT. Chưa kiểm: chạy thật (đăng nhập, đăng xuất rồi đăng nhập lại, tự đăng nhập, hộp nâng cấp CSDL), Windows báo "Not responding" nếu tạo khung chính quá 5 giây. Bản cảm ứng không đổi.
- Selftest 15/12 (một lần, Chiến bảo, main `48f2d1c`, trước patch này): 2085 đạt / 33 lỗi; lần 14/12 tối 2033/43. Hết 13 lỗi cũ, mới 3 lỗi đều do ca test chưa theo thay đổi đã duyệt (ô Loại phòng, Mục đích có Thêm/Tải/Danh mục; thanh lọc KM nền Surface từ `f124920`). Patch sửa ca: `D:\fnb-claude\patches\selftest-cap-nhat-15-12.patch`, chưa chạy lại.
