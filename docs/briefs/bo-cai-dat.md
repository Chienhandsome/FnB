# Bộ cài đặt (Setup.exe)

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
