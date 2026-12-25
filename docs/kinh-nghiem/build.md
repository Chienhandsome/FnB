# Kinh nghiệm: build, kiểm, code và CSDL

## Build, chạy, kiểm

- **`Start-Process -ArgumentList` không tự bọc ngoặc kép:** tên giao diện "Mặc định" bị tách đôi, app hiểu "định" là đường dẫn CSDL và bật hộp lỗi. Truyền một chuỗi, tự bọc ngoặc kép từng tham số có dấu cách.
- `git fetch origin main` ở **mỗi lượt**: Chiến có thể commit và push giữa phiên.
- MSBuild: `D:\VisualStudioInstallation\MSBuild\Current\Bin\MSBuild.exe`. Các project hiện chỉ cấu hình AnyCPU (exe ưu tiên 32-bit): thêm `Platform=x86` báo MSB4126, nên build cấu hình mặc định. Cảnh báo MSB3270 (FastReport x86) đã có sẵn.
- Không đụng app đang chạy của Chiến: build ra thư mục tạm bằng `-p:OutDir=<thư mục tạm>\build\`.
- Selftest: `Kazuko_FnB.exe --selftest <bản chép DATA.fdb> <file kết quả.txt>`. Luôn dùng bản chép. Từ `9e7c6f1` (26/11) chạy trên bản chép `POS TAP/Database/DATA.fdb` phải **0 lỗi**. 7 ca lỗi cố định trước đó là do ca test giả định dữ liệu mẫu (Thu ngân có 1 tài khoản, "Công văn" đang dùng, chưa có bàn nào). Ca mới phải tự tạo dữ liệu nó cần.
- Seed dữ liệu thử vào bản chép DB: `TDONHANG`, `TTHUCHI`, `DKHOHANG` bắt buộc có `ID`, `NAME`, `STATUS`, `USERCREATEDID`. Nên đọc trigger (`RDB$TRIGGERS.RDB$TRIGGER_SOURCE`) trước khi kết luận app gốc có ghi ngầm hay không.
- Xem giao diện không cần mở app: `--render-login`, `--render-main`, `--render-screen` (xem `Program.cs`). Lưu ý `--render-main` ghi file ngày cài vào `%PROGRAMDATA%\KazukoFnB\install-date.txt` nếu chưa có.
- Kiểm patch trên bản gốc sạch bằng `git worktree`: build ở đó cần chép thêm các thứ không có trong git là `Kazuko_FnB/lib/` và `POS TAP/Data/TEMPLATE.FDB`. Xong thì `git worktree remove`.
- **Script PowerShell 5.1:** (a) lệnh ngoài (git, MSBuild) trả mã lỗi thì script **không tự dừng**, kể cả `$ErrorActionPreference = 'Stop'`: phải kiểm `$LASTEXITCODE` sau mỗi lệnh (đã commit thiếu nội dung `09d9ab6` vì `git add` lỗi mà vẫn commit). (b) Ngược lại, với `Stop` và `2>&1`, dòng stderr bình thường của git bị coi là lỗi: hạ về `Continue` quanh lệnh ngoài. (c) File `.ps1` có chữ Việt phải lưu UTF-8 **có BOM**; đầu ra git cần `[Console]::OutputEncoding = UTF8`. (d) Đối số có dấu `"` truyền cho exe bị cắt sai. Xem `tools/agy/AgyCommon.ps1`. (e) Hàm trả mảng kiểu `return ,@($r)` (`Invoke-Git`) thì **không bọc `@( )`** ở nơi gọi: ra mảng lồng mảng, `.Count` = 1, `-join` ra `System.Object[]`. Đã làm hỏng ngầm hai chốt "main đổi code" và "thư mục chính đổi" (vá 25/11). Chốt an toàn phải được thử với ca **đáng bị chặn**, chạy đạt bình thường không chứng minh chốt hoạt động.
- Đọc lại báo cáo kiểm của chính mình: đã ghi "Đạt" chỉ dựa vào tên ca selftest do bên khác viết. Phải đọc ca test trước khi ghi Đạt.
- **Làm xong một chức năng thì ghi số đo vào `docs/hieu-qua.md`** (Chiến dặn 26/11): vòng thừa do ai, token và thời gian agy, lỗi bắt ở bước nào. Ghi phần trăm hạn mức **lúc bắt đầu** (`get_usage`), cuối việc không đo lại được.
- **Dữ liệu thử của test:** `DLYDOTHUCHI` dùng cột `LOAILYDO` (không có `LOAI`). Một câu SQL sai trong chỗ dựng dữ liệu của ca test làm selftest dừng giữa chừng, nên mọi ca sau bị báo "mất ca".
- **Ca selftest gõ phím thật** (`Nhập số P1`...) chập chờn khi cửa sổ khác giành tiêu điểm: chạy lại tối đa 2 lần trước khi kết luận là lỗi của chức năng đang làm.
- **Kiểm luật dòng, quyền không cần selftest** (03/12): PowerShell 32-bit nạp DLL vừa build, gọi thẳng repository trên bản copy CSDL đã chèn dữ liệu thử, rồi dựng view ngoài màn hình để chụp. Tab bảng cha lấy tên của bảng cha, không phải tên bảng con.
- **So trước sau không cần selftest** (03/12): chụp "mốc" bằng script trên bản build cũ trước khi giao việc, rồi chạy cùng script trên bản mới; ảnh màn ngoài màn hình so điểm ảnh. Dựng control trễ theo `SelectedIndexChanged` thì xét cả tab đang đứng sẵn (không có sự kiện).

## Viết code với CSDL

- **Firebird -804:** không đặt `@param` trong `NULLIF`, `COALESCE`, `UPPER`, `CASE`, danh sách SELECT; dùng `CAST(@X AS VARCHAR(n))`.
- **Cột có giới hạn:** chuỗi ghi vào cột `VARCHAR(255)` (kể cả `Note`, `TableName` của lưu vết) phải cắt cho vừa; ca biên "tên dài đúng 255 ký tự" bắt được lỗi này.
- **`using` và namespace:** control chung ở `Kazuko_FnB.UI.Controls` (`FlatButton`...): nhắc agy khi giao phiếu mới.
- **Selftest có việc `await`:** không có `Application.Run` nên `Application.DoEvents` gỡ ngữ cảnh đồng bộ WinForms, phần sau `await` chạy trên luồng khác và đua với ca test; đặt `WindowsFormsSynchronizationContext.AutoInstall = false` và tự gán context, xong trả lại.
- **Đừng viết ca test giả định CSDL mẫu trống:** `POS TAP/Database/DATA.fdb` có thể đã thêm dữ liệu; tính kỳ vọng từ SQL đếm riêng của test.
- **FirebirdClient 2.5.2 qua mạng (25/12/2026):** đứt mạng đúng lúc `Commit()` thì thư viện **không báo lỗi**, tưởng đã lưu. Luôn dùng `DbHelper.Commit`, không gọi thẳng `tx.Commit()`. Đứt lúc khác thì hay ném `NullReferenceException` từ `FirebirdSql.Data.Client.Managed`: nhận bằng `DbHelper.IsConnectionLost`.
- **Script thử nhiều bước:** đặt `set -e`; bước sửa hoặc build hỏng mà vẫn chạy tiếp thì đang thử bản cũ.
- **Thêm màn vào `ScreenFactory` ngoài bảng `Map`:** `Has(id)` chỉ nhìn `Map`, phải sửa cả hàm đó, nếu không mục menu bị coi là chưa có màn.
