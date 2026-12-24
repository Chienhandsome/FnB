# Bộ cài đặt (Setup.exe)

> Từ 24/12/2026 bộ cài đổi tên thành Kivaro FnB (`installer/KivaroFnB.iss`), xem [theo-kivaro](theo-kivaro.md). Phần dưới là lịch sử.

Ngày 29/11/2026. Base: main 08a22e5. Chưa commit (chờ Chiến bảo).

## Đã làm
- `installer/KazukoFnB.iss` (Inno Setup 6, giao diện tiếng Việt), `installer/Build-Installer.ps1` (MSBuild Release rồi ISCC), `installer/.gitignore` (bỏ `Output/`).
- Kết quả: `installer/Output/KazukoFnB-Setup-1.0.0.exe` (~22 MB, cài ra ~67 MB, 106 tệp).
- Sửa 1 dòng code: `LoginForm.cs` điền sẵn `admin` vào ô tên tài khoản khi chưa lưu tên nào (Chiến yêu cầu 29/11). Ngoài ra không sửa code app. App đã có sẵn: `fbembed.dll` nhúng (máy người dùng không cần Firebird), tab "Cơ sở dữ liệu" ở màn đăng nhập tự mở khi chưa có DB, nút "Tạo dữ liệu mới từ mẫu" chép `Data\TEMPLATE.FDB` ra nơi người dùng chọn.
- `TEMPLATE.FDB` (lấy từ POS TAP\Data, giữ nguyên): 1 tài khoản `Admin`, mật khẩu rỗng, ISADMIN=1; 0 khách, 0 đơn, 0 nhân viên; 1 cửa hàng; 111 SFORM.
- Cài mặc định cho riêng người dùng (không cần quyền admin, thư mục cài ghi được vì Firebird ghi `firebird.log`); hộp thoại cho chọn cài cho mọi người. Kiểm .NET 4.8, shortcut Start Menu và Desktop (tùy chọn). Gỡ cài đặt không đụng DB.

## Đã kiểm (máy dev)
- Cài im lặng ra thư mục tạm: exe chạy, hiện màn "Đăng nhập"; `--login-test` với `admin` mật khẩu rỗng trên bản chép `TEMPLATE.FDB` đã cài: OK admin=True.
- Bấm tay như máy mới (cấu hình trống): tab Cơ sở dữ liệu tự mở, Tạo data, Kết nối, đăng nhập admin mật khẩu rỗng, vào màn chính (stores=0 vẫn mở được). Thanh dưới ghi "Dùng thử, còn 26 ngày".
- Gỡ im lặng: xóa thư mục cài, Start Menu, Desktop, khóa gỡ cài; DB người dùng còn.

## Chưa kiểm / còn lại
- Chưa chạy trên máy sạch thật (không có VS, không có Firebird); chưa kiểm bản có `admin` điền sẵn bằng bấm tay.
- Bản quyền FastReport, Aspose.Cells, Krypton trong `lib/`: chưa xác nhận được phép phát hành kèm; Aspose chưa license sẽ in watermark khi xuất Excel.
- Chưa ký số: Windows SmartScreen có thể cảnh báo.
- Không có Inno Setup trên máy khác: cài bằng `winget install JRSoftware.InnoSetup` (đã cài vào `%LOCALAPPDATA%\Programs\Inno Setup 6`). Bản ghi gỡ cài cũ của Inno trong registry trỏ vào `KAZUKO_ERP_JEWELRY` đã hỏng, không đụng tới.
- 03/12: thêm `installer/Build-Installer.bat` (nhấn đúp, hỏi số phiên bản). Đã commit theo yêu cầu 03/12, chưa chạy thử. Chiến chốt: không đóng gói bộ cài trong đợt này.

## 12/12: chặn thư mục cài không ghi được (base `305deff`, chưa commit)
- Sếp cài, bấm Chọn sang `C:\Program Files (x86)` -> "Error 5: Access is denied" (bộ cài chạy không quyền quản trị).
- Không chuyển sang Program Files vì app ghi ~10 tệp cấu hình cạnh exe (máy in, TV, KDS, VietQR, sao lưu...).
- `KazukoFnB.iss`: `IsDirWritable` thử tạo thư mục + ghi tệp nhỏ rồi dọn; kiểm ở `NextButtonClick` (trang chọn thư mục, báo tiếng Việt, gợi ý `%LOCALAPPDATA%\Programs\KAZUKO FnB`) và `PrepareToInstall` (cài im lặng `/DIR=`).
- Đã kiểm: ISCC biên dịch đạt; cài im lặng vào Program Files -> mã thoát 7, không tạo thư mục; vào thư mục thường -> cài được, không sót tệp thử, gỡ sạch.
- Chưa kiểm: bấm tay trang chọn thư mục (hộp báo, bấm OK ở lại trang); máy sạch. Phép thử tạo nhiều cấp thư mục chỉ xóa lại cấp cuối.
- Patch: `installer-thu-muc-ghi.patch`. `.iss` giữ BOM (Inno cần để đọc chữ Việt).

## 15/12: thêm bản cảm ứng, thư mục "Kazuko FnB" ngoài Desktop (base `8af2cf6`)
- Chiến yêu cầu: cài xong, ngoài Desktop có thư mục `Kazuko FnB` gồm 3 mục: gỡ cài đặt, bản desktop, bản cảm ứng.
- `KazukoFnB.iss` `[Icons]`: 3 shortcut trong `{autodesktop}\Kazuko FnB` (theo tùy chọn desktopicon, mặc định bật); bản cảm ứng là cùng `Kazuko_FnB.exe` với tham số `--cam-ung` (`TouchModeRunner.TouchArg`), không có exe riêng. Start Menu thêm "KAZUKO F&B Cảm ứng". `[UninstallDelete] dirifempty` xóa thư mục khi gỡ.
- Đã kiểm: ISCC biên dịch đạt (`installer/Output/KazukoFnB-Setup-1.0.0.exe`, 23 MB); cài im lặng `/CURRENTUSER /TASKS=desktopicon` vào thư mục tạm: 3 shortcut trỏ đúng (`unins000.exe`, `Kazuko_FnB.exe`, `Kazuko_FnB.exe --cam-ung`); gỡ im lặng có log: xóa cả 3 shortcut và thư mục Desktop, Start Menu, thư mục cài. Lượt gỡ đầu sót 1 shortcut, nghi do Claude vừa đọc nó bằng COM; lượt sau sạch.
- Chưa kiểm: bấm tay bộ cài; mở bản cảm ứng từ shortcut; máy sạch.
