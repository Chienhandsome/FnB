# Kiểm cài/gỡ bộ cài

- Thêm `tools/check/Test-Installer.ps1`: chụp máy trước / sau cài / sau gỡ, so sánh; ĐẠT khi sau gỡ không còn gì khác trước. Có `-Watch` theo dõi thư mục dữ liệu (mặc định ProgramData/Local/Roaming `KazukoFnB`). File phải có BOM (PowerShell 5.1 đọc tiếng Việt).
- 20/12/2026, bộ cài FnB 1.0.0 (build 16/12): cài mã 0, gỡ mã 0, ĐẠT.
- 20/12/2026, bộ cài FnB 1.0.3 build từ main 8a32bb6: cài mã 0, gỡ mã 0, ĐẠT. Cài thêm: khóa HKCU Uninstall `{6C1D3B0E-...}_is1`, shortcut Start Menu và Desktop `Kazuko FnB`; gỡ xong không sót; dữ liệu dev theo dõi không đổi.
- 20/12/2026, bộ cài FnB 1.0.4 build từ main `c49beff` (có thư mục data mặc định): cài mã 0, gỡ mã 0, ĐẠT; `C:\ProgramData\KAZUKO FnB` không tồn tại trước và sau (bộ cài không tạo, app tạo lúc cần). Chưa kiểm phần app tạo thư mục (AC1, AC2, AC8, AC9 của spec thu-muc-data-mac-dinh).
- 20/12/2026, bộ cài FnB 1.0.5 build từ main `01d71fd` (có sửa cấp quyền Users cho thư mục data): cài mã 0, gỡ mã 0, ĐẠT. `ProgramData\KAZUKO FnB` đã có sẵn từ lần chạy thử app nên không kiểm được bộ cài có tạo nó không; thư mục không đổi trước/sau.
- Gỡ khi có `Data\*.FDB` giả trong thư mục cài: file `.FDB` và `.log` được giữ, thư mục `Data` còn lại (đúng thông báo "giữ dữ liệu").
- Build: máy không có `MSBuild.exe` (`D:\VisualStudioInstallation` thiếu), `Build-Installer.ps1` dừng ở bước tìm MSBuild. Đã build bằng `dotnet msbuild ... -p:Configuration=Release -p:Platform=AnyCPU -restore` rồi chạy `Build-Installer.ps1 -Version 1.0.3 -SkipBuild`. Chưa so với bản MSBuild của Visual Studio.
- Chưa kiểm: gỡ khi app đang mở; cài đè bản cũ; chữ ký số (bộ cài chưa ký, SmartScreen sẽ cảnh báo).
- Bộ cài V9 của KAZUKO SHOP (không thuộc repo) cũng đã thử cùng quy trình: sạch, nhưng gỡ xóa luôn dữ liệu `ProgramData\KAZUKO SHOP V9` và mở tường lửa `profile=any` cho cổng 3050/8090-8110.
