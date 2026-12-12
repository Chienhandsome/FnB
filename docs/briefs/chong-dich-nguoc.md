# Brief: Chống dịch ngược

Ngày 11/12/2026, base `9cb8526`. Làm theo bốn bước đã bàn (không có spec riêng; Chiến bảo "làm luôn"). Ngân sách 0đ.

## Đã làm
- `tools/release/Clear-TemplateCode.ps1`: xóa mã app gốc trong bản CHÉP của `TEMPLATE.FDB` (cột mã của `SFORM`, `STABLEDESC`, `SREPORT`, và `SCONFIG` `SharedCode` khoảng 82 KB), backup/restore, quét lại mọi cột chữ trừ mẫu in.
- `installer/Build-Installer.ps1`: đóng gói từ `installer/Output/stage` đã dọn; `bin` và DB gốc giữ nguyên.
- Bản Release không còn biên dịch `Diagnostics/` (selftest chỉ có ở Debug).

## Đã kiểm
- Build bộ cài đạt (bản này 1.0.0). Build Release lại đạt; `Test-Rules.ps1` đạt.
- 49 màn dựng ảnh trên DB gốc và DB đã dọn: giống nhau từng byte. `--login-test` trên DB đã dọn: OK.
- Exe Release không còn tên `SelfTest`.

## Còn lộ
- Mẫu in/báo cáo (`STEMPLATE`, `SREPORTTEMPLATE`) giữ script FastReport: đa số 483 ký tự, vài biểu đồ khoảng 1 KB, báo cáo kết quả kinh doanh khoảng 4,5 KB. App cần để in.
- DB của khách cũ vốn chứa mã app gốc, không dọn (app gốc còn dùng).

## Obfuscate (ConfuserEx 1.6.0, Chiến cho tải 11/12)
- `tools/release/Protect-Release.ps1` + `obfuscate.crproj`: đổi tên (giữ thuộc tính, trường, kiểu ẩn danh), mã hóa hằng, làm rối luồng cho 5 file; đã gắn vào `Build-Installer.ps1`. Công cụ ở `tools/release/bin/` (không commit).
- Bảng đổi tên: `installer/Output/symbols-<phiên bản>.map`, cần giữ theo mỗi bản phát hành.
- Đã kiểm: 47/49 màn giống từng byte (2 màn lệch do máy in mặc định và dòng nhật ký đăng nhập); màn chính, đăng nhập mở được; tên thuộc tính JSON và giá trị enum giữ nguyên.
- Chuỗi dạng `FROM T...` đọc thẳng được trong `Data.dll`: 366 còn 76 (hằng `const` không mã hóa được).

## Chưa kiểm
- Chiến cài bộ cài 1.0.0 ngày 11/12, mở lên thấy bình thường. In thử ổn (Chiến). Chưa chạy order điện thoại, KDS, TV, AppFood, HĐĐT trên bản đã làm rối.
- Chưa quét antivirus. Chưa thử cho AI đọc bản trước và sau. Selftest không chạy.

## Đợt 2 (11/12, base `7299af0`)
- 102 hằng SQL `const` (41 file) đổi sang thuộc tính hoặc biến cục bộ; 1333 giá trị chuỗi trước và sau giống nhau.
- Bật `anti tamper`. Trên đĩa: 1530/2000 thân hàm của `Data.dll` không đọc được, chuỗi `FROM T...` còn 0 (trước 76).
- 47/49 màn giống bản thường (2 màn lệch như đợt 1), màn chính, đăng nhập mở được; `Test-Rules.ps1` đạt.
- Chiến cài và in thử bản này: ổn. Chưa kiểm phần mạng. Selftest không chạy.

## Đợt 3 (12/12, sau báo cáo red-team ngoài, base `670a436`, commit `89c9d08`)
- Bỏ chuỗi mật khẩu Firebird mặc định khỏi app: `AppSettings.DefaultFbPassword` và `KazukoConnection` mặc định rỗng. Firebird embedded bỏ qua mật khẩu nên không mất chức năng; vẫn nhập được ở tab Cơ sở dữ liệu.
- Đóng lại bộ cài từ working tree (27.096.961 byte), quét 5 assembly: chuỗi mật khẩu cũ 0, `SELECT`/`FROM T`/`INSERT INTO`/`UPDATE T`/`DELETE FROM` 0. Còn `SYSDBA` 1 lần (tên tài khoản mặc định, không phải bí mật).
- `--login-test` admin mật khẩu rỗng: OK trên DB mẫu (Debug) và trên bản Release đã làm rối với `TEMPLATE.FDB` đã dọn.
- Bản bị red-team test là bộ cài lúc 22:30 11/12, trước commit `89291d2` (22:43), nên mục "Data.dll còn cột SQL" của họ là bản cũ.
- Còn lộ, chấp nhận: trigger/procedure/`AELAYOUT`/mẫu in trong `TEMPLATE.FDB` (app cần, schema phải tương thích app gốc); 25 file web nhúng (chạy trên trình duyệt khách).
- Chưa làm: ký số setup (cần chứng chỉ); test de4dot và license động trên Windows; kiểm API LAN có đòi đăng nhập không; chạy order điện thoại, KDS, TV, AppFood, HĐĐT trên bản đã làm rối.
