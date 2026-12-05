# Kinh nghiệm làm việc (đọc trước khi viết spec, đối chiếu app gốc, build/test)

Rút từ các phiên 23–25/11/2026. Mỗi mục là một lỗi hoặc vướng mắc đã gặp thật. Gặp thêm thì bổ sung vào đúng nhóm; mục nào hết đúng thì sửa hoặc xóa.

## 1. Đối chiếu app gốc: tìm đủ nguồn trước khi kết luận

- **Không ghi "không có", "ghi cứng", "chưa xác minh được" khi mới tìm trong `POS_TAP_SRC_EXPORT`.** Còn nhiều thứ chỉ nằm trong CSDL. Đã sai thật: ghi "không có mẫu in, tỉ lệ ghi cứng 100%" trong khi mẫu in có sẵn và script của nó tính tỉ lệ.
  | Cần tìm | Nguồn |
  |---|---|
  | Mẫu in, nhãn cột, công thức tổng | blob `SREPORTTEMPLATE.TEMPLATE` (file `.frx`): đọc `TableCell`/`TextObject`, `Total`, `ScriptText`, thứ tự band. Một báo cáo có thể có nhiều mẫu; xem thêm `SREPORT.LASTTEMPLATEID` |
  | Cột lưới của form | `SFORM.AELAYOUT` (bản export: `layout.xml`); lưới `GridMapper` nằm trong `ViewConfig` (base64), đổi `COLID` sang tên qua `SCOLUMN` |
  | Nhãn, định dạng cột | `SCOLUMN` |
  | Quyền mặc định theo nhóm | `SGROUPROLE` + `SGROUPUSER`. Không tự đặt mặc định "không cấp" |
| Enum, lớp, hàm dùng chung (`LoaiLuuVet`, `HoaDonMode`, `Track`…) không có trong export | **Mã dùng chung lưu trong `DATA.fdb`**, không phải trong DLL: đọc file DB bằng UTF-8 rồi tìm chuỗi (ví dụ `enum LoaiLuuVet`). Đã ghi sai "không đọc được, tự định nghĩa số mới" |
- **Cách đọc blob:** chép `DATA.fdb` ra thư mục tạm, dùng `Firebird_2_5/bin/isql.exe` (tài khoản mặc định, xem `AppSettings`). `SET BLOBDISPLAY OFF;` rồi `SELECT` để lấy mã blob, sau đó `BLOBDUMP <mã> ten.frx;`. Chạy `isql` từ chính thư mục tạm và dùng **đường dẫn tương đối** (đường dẫn Windows đầy đủ bị mất dấu `\`).
- **Ô dùng font ký hiệu (Wingdings…) phải vẽ ra mới biết hình:** spec KQKD đoán là ▲/▼, vẽ bằng `System.Drawing` thì `B`/`D` là bàn tay OK và ngón cái xuống. Xem `Font` của từng `TableCell` trong `.frx`.
- **Báo cáo so hai kỳ: thử cả khoảng dài hơn 1 tháng và ngày cuối tháng.** Hai kỳ trùng nhau thì `CASE WHEN <kỳ này> … ELSE <kỳ trước>` bỏ ngày trùng khỏi kỳ trước, còn truy vấn con tách riêng thì vẫn tính.
- **Được phép chụp app gốc thì chụp ngay**, đừng để trống rồi ghi "chưa xác minh". App gốc đòi quyền admin nên công cụ điều khiển máy không bấm được: chạy một **bản chép** ở thư mục tạm với `$env:__COMPAT_LAYER="RunAsInvoker"`. App chỉ chạy một phiên: nhờ Chiến đóng bản đang chạy quyền admin.
- **Ảnh chụp cũng có giới hạn:** DB không có dữ liệu thì báo cáo không in tiêu đề cột; lưới có thể bị cuộn khuất cột hoặc khác `layout.xml`. Đối chiếu cả hai, lệch thì ghi cả hai và đặt câu hỏi.
- **Xem cả những gì nằm ngoài màn đang làm** trong ảnh (thanh trạng thái, menu). Đã trả lời sai "app gốc không đếm ngày dùng thử" trong khi thanh trạng thái trong ảnh ghi "hết hạn trong 14 ngày".
- **Nghiệp vụ tiền: kiểm mọi nhánh ghi tiền**, không chỉ nhánh chính. Ví dụ nhánh thanh toán gộp bàn không ghi `TIENMAT`/`CHUYENKHOAN`/`THE`.
- **Chạy thử câu SQL của nhánh ít dùng** trên bản chép DB: nhánh thanh toán nhóm gốc đọc cột không tồn tại (`TTHUCHI.SOTIEN`). Và tra **chỗ tạo ra** dữ liệu của nhánh đó (`NHOMGUID` do "Ngắt giờ" tạo, không phải "Gộp bàn") trước khi viết luật cho nó.

- **Chỗ vướng thì mở app gốc thao tác** (Chiến dặn 25/11). Báo cáo: tạo bill, phiếu thu/chi bằng chính app gốc trên bản chép ngoài repo, rồi chạy bản mới (`--render-screen`) trên đúng CSDL đó và so từng số. Trước khi chạy, ghi mã băm các CSDL trong `POS TAP/Database` và so lại sau; `Data/conn.dat` phải chỉ ghi tên `DATA.fdb` (không đường dẫn đầy đủ).
- **Không dùng `open_application` để đưa app gốc lên trước:** nó mở thêm phiên chạy quyền quản trị, hộp thoại của phiên đó không bấm được, phải nhờ Chiến bấm "No".
- **Báo Chiến TRƯỚC khi mở app gốc rồi xin quyền điều khiển:** app chiếm màn hình nên Chiến không thấy hộp xin quyền, kết quả về `user_denied` (26/11). Đừng coi đó là Chiến chủ ý từ chối; hỏi lại.
- **Thao tác app gốc:** bấm chọn dòng mặt hàng rồi Enter mới thêm vào bill. Ô tiền không bôi chọn được (số mới nối vào số cũ): bấm vào ô, End, Backspace nhiều lần rồi mới gõ. Telex trong app đổi chữ gõ thử. Báo Chiến đừng dùng chuột phím trong lúc thao tác.
- **Mọi chỗ in đã thử ở app gốc đều hiện hộp chọn hoặc xem trước, không in thẳng** (26/11: In báo cáo, "Lưu & Xem in", In lưới, In mã vạch). "Lưu & In" chưa thử. Lưu file xuất của app gốc vào `C:\Users\Public\` (đường dẫn gõ được nguyên vẹn) rồi chuyển ra thư mục tạm; đọc `.xls` bằng `Aspose.Cells` trong PowerShell 32-bit (`Workbook.Open`).
- **Trước khi bấm In ở app gốc, kiểm máy in mặc định** (`Win32_Printer`): 26/11 máy mặc định là máy in tem thật. Tên tham số hàm của `No1Lib` đọc được bằng reflection (PowerShell 32-bit), cho biết trước `PrintInvoice` có hộp chọn mẫu và xem trước. Sau đó kiểm `Get-PrintJob` không có lệnh nào.
- **Mở tab ở app gốc mất vài giây:** bấm nút thanh công cụ một lần rồi chờ khoảng 10 giây; bấm tiếp sẽ hiện thông báo "đang ở trong cửa sổ".
- **Điều khiển bản chép app gốc:** chạy `Application.exe` của bản chép trước, rồi `request_access` bằng **đường dẫn đầy đủ** tới file exe đó (tên "Application" hay tiêu đề cửa sổ không khớp, hộp xin quyền không hiện).
- **Menu trong spec có thể đang bị app gốc ẩn:** kiểm `SMENU.STATUS` (Báo giá bán hàng có `STATUS = 0`). Muốn thử thì bật lại **chỉ trên bản chép**.
- **Trước khi viết spec cho một mục menu:** đọc `No1System_OnCustomSeeMenu` trong `SharedCode`. Loại phòng và Thông báo sửa chữa chỉ hiện ở bản HOTEL, Bảng giá chỉ hiện khi tính tiền giờ; `SMENU` đang bật không có nghĩa là menu hiện.
- **Câu về so trùng:** xem collation của cột trước (`DKHACHHANG.NAME`, `MAKHACH` là `UNICODE_CI_AI`: không phân biệt hoa thường và dấu; app gốc không cắt khoảng trắng).
- **Đọc mã rồi vẫn nên bấm thử:** báo giá hàng 2 đơn vị tính, app gốc bỏ qua số lẻ sửa trong hộp "Nhập số lượng" (đúng như mã, đã thử 25/11).
- **Cấu hình lưới (`ViewConfig`) không cho biết thứ tự cột hiển thị:** muốn đúng thứ tự thì nhìn app gốc, cuộn hết sang phải (đã ghi sai chỗ cột S.lượng). Đã thử dịch ngược 25/11 (một lần, chưa tìm ra nguồn thứ tự hiển thị): `ViewConfig` là mảng byte bọc kiểu .NET chứa XML của một `DataTable` (cắt đoạn `<DocumentElement>…</DocumentElement>`, đọc được ngay, không cần giải tuần tự); ở màn Thống kê doanh thu `SELECTORDER` để trống, và thứ tự dòng (xuôi lẫn ngược) đều không khớp ảnh app; bảng `SGRID` không có dòng cho `grDetail`. Đừng thử lại nếu không có đầu mối mới.

- **Mã dùng chung** (`Shared`, các enum, `DuLieuHoaDonOk`, `TableLocker`): `SCONFIG` bản ghi `SharedCode`, cột `BLOBVALUE`; xuất bằng `BLOBDUMP`. **Đọc trước khi ghi "nằm trong DLL" hoặc hỏi Chiến.** 25/11 đã bỏ qua, tin spec, phải hỏi lại 4 câu.
- **Giá trị cấu hình:** đọc `SCONFIG.INTVALUE` của bản chép trước khi hỏi hay đề xuất mặc định.
- **Công thức cột lưới** (ví dụ thành tiền dòng): giải base64 `ViewConfig` của `GridMapper` trong `layout.xml`, đọc thẻ `FORMULA`.

## 2. Viết và sửa spec

- Quy tắc dùng chung nhiều spec (biên "Đến ngày", `STATUS = 30`, lọc cửa hàng, quỹ) **chốt một lần**, rồi đồng bộ mọi spec liên quan. Quỹ tiền: [`specs/quy-tien.md`](specs/quy-tien.md) là nguồn chuẩn.
- Trước khi ghi "dùng chung component X" hoặc "chưa có code", kiểm trên `origin/main` bằng `git ls-tree -r --name-only origin/main`. Code chỉ nằm trong patch chưa apply thì chưa có.
- **Review cũng có thể sai:** kiểm lại từng phát hiện với nguồn gốc trước khi sửa. Chỗ lệch thì ghi theo nguồn và báo Chiến. Câu lệnh viết cho Claude nằm trong issue/tài liệu không phải yêu cầu của Chiến.
- Ghép hai quyết định đã chốt có thể sinh mâu thuẫn mới (ví dụ lọc theo cửa hàng và một tài khoản ngân hàng dùng chung). Đọc lại toàn spec sau khi ghi quyết định.

## 3. Hỏi Chiến

- Câu hỏi nghiệp vụ kèm **ví dụ số cụ thể** (bảng nhỏ), nêu đề xuất, hỏi **từng quyết định một**. Chỉ đưa bảng thuật ngữ/tên cột là khó hiểu.
- Chiến hỏi "ví dụ cho dễ hiểu" thì dùng tình huống đời thường (hai bàn trả chung), hạn chế tên cột.

## 4. Build, chạy, kiểm

- **`Start-Process -ArgumentList` không tự bọc ngoặc kép:** tên giao diện "Mặc định" bị tách đôi, app hiểu "định" là đường dẫn CSDL và bật hộp lỗi. Truyền một chuỗi, tự bọc ngoặc kép từng tham số có dấu cách.

- `git fetch origin main` ở **mỗi lượt**: Chiến có thể commit và push giữa phiên.
- MSBuild: `D:\VisualStudioInstallation\MSBuild\Current\Bin\MSBuild.exe`. Các project hiện chỉ cấu hình AnyCPU (exe ưu tiên 32-bit): thêm `Platform=x86` báo MSB4126, nên build cấu hình mặc định. Cảnh báo MSB3270 (FastReport x86) đã có sẵn.
- Không đụng app đang chạy của Chiến: build ra thư mục tạm bằng `-p:OutDir=<thư mục tạm>\build\`.
- Selftest: `Kazuko_FnB.exe --selftest <bản chép DATA.fdb> <file kết quả.txt>`. Luôn dùng bản chép. Từ `9e7c6f1` (26/11) chạy trên bản chép `POS TAP/Database/DATA.fdb` phải **0 lỗi**. 7 ca lỗi cố định trước đó là do ca test giả định dữ liệu mẫu (Thu ngân có 1 tài khoản, "Công văn" đang dùng, chưa có bàn nào). Ca mới phải tự tạo dữ liệu nó cần.
- Seed dữ liệu thử vào bản chép DB: `TDONHANG`, `TTHUCHI`, `DKHOHANG` bắt buộc có `ID`, `NAME`, `STATUS`, `USERCREATEDID`. Nên đọc trigger (`RDB$TRIGGERS.RDB$TRIGGER_SOURCE`) trước khi kết luận app gốc có ghi ngầm hay không.
- Chụp màn nội dung (Panel) bằng `--render-screen` cần một form bọc `preview.*`; xem `FundPreviewForm`. Xem ảnh để bắt chữ bị cắt, build qua chưa đủ.
- Xem giao diện không cần mở app: `--render-login`, `--render-main`, `--render-screen` (xem `Program.cs`). Lưu ý `--render-main` ghi file ngày cài vào `%PROGRAMDATA%\KazukoFnB\install-date.txt` nếu chưa có.
- Kiểm patch trên bản gốc sạch bằng `git worktree`: build ở đó cần chép thêm các thứ không có trong git là `Kazuko_FnB/lib/` và `POS TAP/Data/TEMPLATE.FDB`. Xong thì `git worktree remove`.
- **Script PowerShell 5.1:** (a) lệnh ngoài (git, MSBuild) trả mã lỗi thì script **không tự dừng**, kể cả `$ErrorActionPreference = 'Stop'`: phải kiểm `$LASTEXITCODE` sau mỗi lệnh (đã commit thiếu nội dung `09d9ab6` vì `git add` lỗi mà vẫn commit). (b) Ngược lại, với `Stop` và `2>&1`, dòng stderr bình thường của git bị coi là lỗi: hạ về `Continue` quanh lệnh ngoài. (c) File `.ps1` có chữ Việt phải lưu UTF-8 **có BOM**; đầu ra git cần `[Console]::OutputEncoding = UTF8`. (d) Đối số có dấu `"` truyền cho exe bị cắt sai. Xem `tools/agy/AgyCommon.ps1`. (e) Hàm trả mảng kiểu `return ,@($r)` (`Invoke-Git`) thì **không bọc `@( )`** ở nơi gọi: ra mảng lồng mảng, `.Count` = 1, `-join` ra `System.Object[]`. Đã làm hỏng ngầm hai chốt "main đổi code" và "thư mục chính đổi" (vá 25/11). Chốt an toàn phải được thử với ca **đáng bị chặn**, chạy đạt bình thường không chứng minh chốt hoạt động.
- Đọc lại báo cáo kiểm của chính mình: đã ghi "Đạt" chỉ dựa vào tên ca selftest do bên khác viết. Phải đọc ca test trước khi ghi Đạt.
- **Test giao diện phải đi qua sự kiện thật:** agy từng viết hàm hỗ trợ tắt sự kiện rồi gọi thẳng hàm tải lại, nên gỡ dòng nối sự kiện test vẫn qua. Dựng view trong `Form` đã `Show()` ngoài màn hình, thao tác trên control (`PerformClick`, đổi `CurrentCell`, gán `Text`). `DataGridView` chỉ tự chọn dòng đầu khi đã hiển thị, nên test chưa `Show()` thấy hành vi khác app thật.
- **agy `--sandbox`:** quy tắc chặn phải là đường dẫn tuyệt đối, dạng tương đối làm mọi lệnh shell bị dừng (đã sửa 25/11, `5e5ed90`, đã thử lại: vẫn chặn đọc `POS TAP/`, ghi `docs/`, đọc repo chính). Trong sandbox lệnh `git` báo `not a git repository`. Ký tự `|` nằm trong chuỗi mẫu tìm cũng làm lệnh bị từ chối.
- **Đang chạy agy thì Chiến đừng chạy app hay build ở thư mục chính:** app ghi vào `Kazuko_FnB/Database/DATA.fdb`, bước kiểm phạm vi chặn (đã xảy ra 25/11). Khi bị chặn, so giờ file `bin/obj`, `firebird.log`, tiến trình `devenv` trước khi kết luận, rồi hỏi Chiến.
- **Claude cũng vậy: đang chạy agy thì không chạy `isql` ở `D:\Working\FnB\Firebird_2_5`** (nó ghi `security2.fdb` mỗi lần kết nối, làm kiểm phạm vi chặn; đã xảy ra 26/11). Cần truy vấn thì đợi agy xong. Đã lỡ: đối chiếu giờ sửa file và log agy, hỏi Chiến; không sửa snapshot.
- **File ở thư mục chính bị xóa lúc agy chạy:** xem Thùng rác (`Shell.Application`, `System.Recycle.DateDeleted` ghi giờ UTC) để biết lúc nào, rồi hỏi Chiến. Đã xảy ra 26/11 (Chiến xóa `KAZUKO TEA`). Kiểm lại phạm vi bằng một lượt agy `-Mode plan` cùng hội thoại: lượt đó chụp mốc mới.
- **Ẩn cột không phải là chặn quyền:** lưới chọn cả dòng, "Sao chép vùng chọn" từng chép cả cột ẩn, lộ giá vốn cho người không có quyền. Dữ liệu bị cấm thì đừng đưa vào ô; màn nào ẩn cột theo quyền phải có ca test chuỗi sao chép.
- **`Control.Visible` trả `false` khi control cha chưa hiện hoặc đang ẩn**, dù đã gán `true`. Bố cục tính tay phải dựa vào biến trạng thái dữ liệu, không đọc getter này (khối Thu-chi từng bị khối Nhập hàng che).
- **Vùng `AutoScroll` tự cuộn về control đang focus** (`ScrollControlIntoView`), kể cả khi form chỉ `PerformLayout()`. Trang cuộn tự dựng thì override `ScrollToControl`. Ca test cuộn phải so đúng vị trí đích; "scrollY > 0" đã cho qua ảnh sai. Nghi lỗi bố cục mà ảnh không đủ kết luận: nạp bản build vào PowerShell 32-bit (`SysWOW64`), dựng view bằng reflection và in `Bounds`.
- **agy đổi bản thì thử lại quyền bằng file mồi đặt cả trong và ngoài `%TEMP%`.** Bản 1.5.17 (25/11): đọc, ghi được `%TEMP%` dù ngoài workspace (rào chặn khác còn tác dụng); shell đứng ở `agy-in`, không ở worktree; MSBuild chỉ được phép đúng dạng `& '...\MSBuild.exe' <tham số>`.
- **Trước khi dặn agy luật đọc số, thử trên lưới thật:** lưới hiện số kiểu vi-VN (`1.500`) nên dặn "gõ 2.5 không được thành 25" làm `1.600` thành 1,6. Ô `NumericUpDown` thì đọc theo Windows (máy en-US: `2,5` ra 25).
- **`CellParsing` trả `DBNull` cho cột `decimal` không có tác dụng:** lưới tự phân tích lại, hiện hộp "DataGridView Default Error Dialog". Selftest treo vì hộp đó. Lưới sửa được phải có `DataError`, ca test đếm số lần.
- **Selftest chạy lâu bất thường mà CPU gần như không tăng:** đang chờ một hộp thoại. Liệt kê cửa sổ của tiến trình bằng `EnumWindows` để đọc chữ, rồi tắt đúng tiến trình trong `_tmp`.
- **Chụp hộp thoại chưa có `--render-screen`:** PowerShell 32-bit, `LoadFrom` exe và DLL của bản build, dựng bằng reflection trên bản chép DB. Ảnh kiểu này có thể thiếu vùng, không dùng để nghiệm thu bố cục.
- **Làm xong một chức năng thì ghi số đo vào `docs/hieu-qua.md`** (Chiến dặn 26/11): vòng thừa do ai, token và thời gian agy, lỗi bắt ở bước nào. Ghi phần trăm hạn mức **lúc bắt đầu** (`get_usage`), cuối việc không đo lại được.
- **Ảnh có dữ liệu bắt được lỗi selftest không kiểm** (ô số lượng thiếu dấu ngăn nghìn, 26/11). `--render-screen` không có dữ liệu thì nạp bản build bằng PowerShell 32-bit rồi gán giá trị.
- **`SendMessage WM_CHAR` phím cách bị nuốt trong ô đang sửa của `DataGridView`**, kể cả lưới trơn (đã thử 26/11: `a b` thành `ab`). Đưa `WM_KEYDOWN` vào hàng đợi (`PostMessage` rồi `DoEvents`) thì giữ được. Trước khi coi ca test gõ phím lỗi là lỗi app, thử lại trên control trơn.
- **`Test-AgyScope.ps1` chặn nhầm "File ngoài Kazuko_FnB/ bị sửa: warning: … LF will be replaced by CRLF":** câu cảnh báo của git bị đọc thành tên file khi agy lưu file bằng LF. 26/11 Chiến cho đổi file đó sang CRLF (`git hash-object` không đổi) rồi chạy lại script với `-Since`, `-BeforeFile`. Hỏi Chiến trước khi làm; script chưa sửa.
- **Đang chạy agy thì mọi việc ghi file trong `D:\Working` đều bị tính là chặn**, kể cả dự án khác (26/11: pull và Unity ở `ZombieCarPrototype`, 1.478 file). Nhắc Chiến trước khi giao việc. Xác định nguyên nhân bằng `git reflog` của dự án đó và hỏi Chiến.
- **Prompt phải cấm hẳn lệnh `git`:** shell của agy không đứng ở repo nên agy thêm `git -C …`, ngoài mẫu được phép, và cả lượt bị dừng.
- **In bằng FastReport 1.2.47 cần cả `No1Lib*.dll` của app gốc** (thử ngoài app 26/11): bản FastReport này tự thêm tham chiếu `No1Lib.Utils/Db/Sys`. Đăng ký dữ liệu bằng `DataSet` tên `Data` chứa `Table0`; tham số đúng kiểu (`NGAY` là ngày). Script thử bị treo hơn 400 giây một lần (chưa rõ vì sao): chạy script nạp DLL lạ phải có `timeout`.
- **Mẫu in có `<Total>` trùng tên tham số:** truyền tham số có thể `NullReferenceException`, không truyền thì in số mẫu tự cộng. Gỡ `Total` trùng trước khi truyền, và so số với app gốc bằng hóa đơn **có giảm giá** để các cách tính ra khác nhau.
- **Dựng mẫu từ bản build bằng PowerShell:** thêm `[AppDomain]::CurrentDomain.SetData("APPBASE", "<thư mục build>\")`, không thì báo CS0006 vì tìm DLL ở thư mục của PowerShell. Lớp xuất ảnh tìm theo tên `ImageExport` qua reflection.
- **Hóa đơn thử cho app gốc:** chèn thẳng vào `TDONHANG` (`LOAI = 0`, `DATHANHTOAN = 30`, có `DCUAHANGID`) và `TDONHANGCHITIET` trên bản chép là đủ để Thống kê mặt hàng bán hiện số (26/11).
- **Mẫu có `StartReportEvent` có thể in thiếu số mà không báo lỗi** (KQKD, 26/11: mất mọi cột %). Dựng được trang chưa đủ: đọc chữ trên trang và tìm từng cột script phải điền. Cách chạy ở `specs/in-xuat-excel/nghiep-vu.md`. Chạy mẫu từ PowerShell còn cần `AssemblyResolve` trỏ vào thư mục build.
- **Trang app gốc ít cột hơn mẫu `.frx` thì có luật ẩn cột:** `TableColumn VisibleByConfigID` trỏ vào `SCONFIG` (26/11, lớp in P0 bỏ sót). Trước khi viết prompt cho mẫu mới, tìm chuỗi này trong `.frx`.
- **`duration_seconds` và token trong `agy-out.txt` là cộng dồn theo hội thoại.** Cách tính từng lượt ở đầu `hieu-qua.md`.
- **`Publish-AgyFeature.ps1` tự thêm `feat: ` vào `-Title`:** không ghi tiền tố trong tiêu đề (26/11 ra `feat: feat:`, không sửa được lịch sử `main`).
- **Chi tiết ca selftest có xuống dòng thì `Test-AgyBuild.ps1` đọc sai tên ca**, báo "mất ca" dù ca vẫn đạt (26/11). Dặn agy bỏ xuống dòng trong chuỗi chi tiết.
- **Bỏ ca selftest đã đạt (Chiến đồng ý):** bớt đúng các tên đó khỏi `passNames` và giảm `pass` trong `_tmp/<feature>/baseline.json`, giữ bản gốc cạnh đó, liệt kê trên issue. Không sửa script.
- **Mẫu in gắn theo bảng:** `STEMPLATE.SFORMID` của mẫu phiếu (Đặt hàng, Báo giá) rỗng, liên kết bằng `STABLEDESCID` (bảng `TDATHANG`, `TBAOGIA` trong `STABLEDESC`). Hàm trong biểu thức ô chữ (`ToVndWords`) phải đăng ký bằng `FastReport.Utils.RegisteredObjects.AddFunction`.
- **Dữ liệu thử của test:** `DLYDOTHUCHI` dùng cột `LOAILYDO` (không có `LOAI`). Một câu SQL sai trong chỗ dựng dữ liệu của ca test làm selftest dừng giữa chừng, nên mọi ca sau bị báo "mất ca".
- GitHub CLI trong Git Bash: `"/c/Program Files/GitHub CLI/gh.exe"`. Trước khi viết spec mới, xem issue nhãn `spec-review`.

## Bài học làm việc với agy (27/11/2026)
- **Tên cột schema:** agy hay bịa cột (`CONGNOBANDAU`, `SOLUONG`, `TDONHANGID` trong `TLUUVET`...). Dặn "kiểm tên cột thật trong schema trước khi viết SQL"; `TDONHANGCHITIET` dùng `SLNHAP`/`SLXUAT`.
- **`internal` và `public`:** method Data mà Services/UI gọi qua assembly phải `public`; thiếu thì lỗi biên dịch chỉ lộ khi Claude chạy build (agy không dịch được trong sandbox).
- **Firebird -804:** không đặt `@param` trong `NULLIF`, `COALESCE`, `UPPER`, `CASE`, danh sách SELECT; dùng `CAST(@X AS VARCHAR(n))`.
- **Cột có giới hạn:** chuỗi ghi vào cột `VARCHAR(255)` (kể cả `Note`, `TableName` của lưu vết) phải cắt cho vừa; ca biên "tên dài đúng 255 ký tự" bắt được lỗi này.
- **`using` và namespace:** control chung ở `Kazuko_FnB.UI.Controls` (`FlatButton`...): nhắc agy khi giao phiếu mới.
- **Bash bị từ chối:** agy dừng sớm khi gọi Bash. Nối vòng tiếp cùng `-Conversation` với lời nhắn "không chạy lệnh shell nào, chỉ dùng công cụ đọc/ghi file". `-Message` không được chứa dấu ngoặc kép.
- **Ca selftest gõ phím thật** (`Nhập số P1`...) chập chờn khi cửa sổ khác giành tiêu điểm: chạy lại tối đa 2 lần trước khi kết luận là lỗi của chức năng đang làm.
- **Chốt chặn phạm vi:** commit docs ở thư mục chính khi agy đang chạy làm hỏng kiểm phạm vi; file ngoài worktree (`.ssh\known_hosts`, dự án khác trong `D:\Working`) báo lỗi chặn nhưng `Publish-AgyFeature` không soi file ngoài; kiểm xem có phải việc khác của Chiến không. CRLF/LF: file mới agy ghi LF làm git cảnh báo "LF will be replaced by CRLF" bị tính là lỗi chặn: đổi file đó sang CRLF (dùng đường dẫn tuyệt đối khi ghi, .NET `File` không theo thư mục hiện tại của PowerShell).
- **Prompt:** chỉ cần trỏ spec và chức năng mẫu vừa xong cộng danh sách bẫy trên thì agy xong một vòng sạch (Xuất/Chuyển kho, Kho hàng).

## Bài học làm việc với agy (đêm 27–28/11/2026)
- **Danh sách cột thật:** với bảng ít dùng (`TBANGLUONGTONGHOP`, `TBANGLUONGCHITIET`...) đọc cột bằng `isql` (`RDB$RELATION_FIELDS`) rồi **dán nguyên vào prompt vòng 1**; bảo agy "tự tra" thì agy ghi cột `NAME` vào bảng không có cột đó (Tính lương mất thêm 2 vòng).
- **Hết hạn mức (429):** kết quả `status = ERROR`, `response` rỗng, log ghi "Resets in ...". Chờ qua mốc rồi chạy tiếp cùng `-Conversation`; không cần làm lại từ đầu.
- **agy đọc file ngoài worktree bị chặn (`denied: read_file`)**: đừng chỉ đường dẫn `_tmp\...\build-rN.log` trong lời nhắn; dán nguyên văn lỗi vào tin nhắn.
- **Cảnh báo biên dịch mới cũng tính là không đạt** (vd `CS0184`: `c is X` luôn sai khi `X` không phải `Control`); dặn agy tránh từ đầu hoặc Claude tự sửa một dòng.
- **Lọc menu theo cấu hình dùng chung:** vòng 1 Danh mục cửa hàng agy lọc **mọi** menu theo `VISIBLECONFIGID`, làm ẩn Voucher và Khuyến mại trong DB demo. Luôn dặn "chỉ áp cho đúng menu mới, các menu khác giữ nguyên hành vi".
- **Ca selftest gán lên bản ghi dùng để so sánh:** `afterLock.Locked = false` rồi mới `Check(... afterLock.Locked ...)` làm ca đỏ giả. Dặn dùng biến riêng cho từng bước.
- **Hộp thoại 150% DPI ở 1366×768:** dặn làm gọn từ đầu (hai tab, ô tổng một hàng, gộp hàng); sửa sau tốn một vòng.
- **Mẫu cần bám:** nêu đúng tên file mẫu vừa xong (EmployeeEditDialog, `PhieuThuDialog` chế độ tạm ứng/chi lương, Voucher cây nhóm) cùng danh sách bẫy thì agy xong ngay vòng 1 (Chi lương, Tồn nhiều kho, Kiểm soát order).
- **Docs commit giữa lúc worktree đang mở:** nếu chỉ đổi `docs/`, `Publish-AgyFeature` đưa worktree lên base mới và bắt chạy lại `Test-AgyBuild` một lần rồi Publish.

- **Menu thả xuống và hộp con của app gốc không hiện trong ảnh chụp** (29/11): vẫn mở thật. Chụp riêng từng cửa sổ của tiến trình bằng `PrintWindow` (liệt kê bằng `EnumWindows`, lớp `WindowsForms10.Window.20808…` là menu thả xuống), lưu PNG rồi đọc: biết chắc mục nào đang sáng trước khi Enter. Mục "Cấu hình toàn hệ thống" nằm cuối menu Quản trị. Nút "…" của tab Số phiếu: click chỉ lấy focus, nhấn Space mới mở hộp. Số phiếu: định dạng ở cột `NOTEMPLATE` (`STABLEDESC`/`SFORM`), không có bộ đếm, số kế = MAX các số khớp mẫu + 1 (`DbUtils.GenSoHoaDon` trong `No1Lib.Sys.DLL`, giải mã bằng `ilspycmd`).
- **`ThemedDialog.FitTabs` gọi trong `Load`**, không gọi trong constructor: trang tab chưa có kích thước thật nên hộp phình rộng (03/12, hộp Đăng ký). Build qua, chỉ ảnh `--render-screen` mới thấy.
- **Kiểm luật dòng, quyền không cần selftest** (03/12): PowerShell 32-bit nạp DLL vừa build, gọi thẳng repository trên bản copy CSDL đã chèn dữ liệu thử, rồi dựng view ngoài màn hình để chụp. Tab bảng cha lấy tên của bảng cha, không phải tên bảng con.
- **Script dựng màn hàng loạt làm hộp lỗi bật lên máy Chiến** (03/12): đặt `Application.SetUnhandledExceptionMode('ThrowException')` trước khi tạo control; thêm màn vào form và hiện rồi mới đóng (tạo rồi `Dispose` ngay làm Danh mục mặt hàng sập, bản trước `084e33d` cũng vậy); không dựng màn có mẫu in từ host PowerShell (tìm DLL cạnh `powershell.exe`). Báo trước nếu có thể hiện cửa sổ.
- **So trước sau không cần selftest** (03/12): chụp "mốc" bằng script trên bản build cũ trước khi giao việc, rồi chạy cùng script trên bản mới; ảnh màn ngoài màn hình so điểm ảnh. Dựng control trễ theo `SelectedIndexChanged` thì xét cả tab đang đứng sẵn (không có sự kiện).
- **Soát mọi màn một lượt** (03/12): exe nhỏ biên dịch bằng `csc -platform:x86` đặt cạnh `Kazuko_FnB.exe` (chép luôn file `.config`), duyệt cây `MainMenuBuilder.Build`, gọi `ScreenFactory.CreateView/Create`, `SetUnhandledExceptionMode(ThrowException)`, luồng phụ đóng hộp `#32770` và ghi nội dung. Exe này không có manifest DPI nên ảnh ở 96 DPI; kiểm 125% bằng `--render-screen` của app thật.
- **125% mà bố cục không giãn** (03/12): app.manifest khai dpiAware chưa đủ, `App.config` phải có `DpiAwareness` trong `System.Windows.Forms.ApplicationConfigurationSection`, nếu không `DeviceDpi` luôn 96. Exe thử đo DPI phải có `[assembly: TargetFramework]`. Chụp 96 DPI thật: exe không manifest và config bỏ mục này.
- **FastReport dựng bằng XML:** thuộc tính `Landscape` đứng trước `PaperWidth`/`PaperHeight`, đứng sau thì rộng/cao bị đổi chỗ.
- **`FlowLayoutPanel` AutoScroll đổi một ↔ hai cột:** tắt `AutoScroll` trước khi xếp lại, thanh cuộn dọc còn sót ép nút về một cột.
- **Công thức cột ẩn của app gốc** (03/12): không thấy trong `code.cs`, `AELAYOUT`, `SCOLUMN.FORMULA` thì giải mã base64 `ViewConfig` của `GridMapper` trong `layout.xml` (lấy đúng `Object ... name="detail" children`, không phải thẻ `Reference`), tìm `<FORMULA>`. Số phiếu: `SFORM.NOTEMPLATE`.
- **Bản chép app gốc tự đăng nhập và dùng CSDL trong thư mục chép** (03/12): trước khi nhập, kiểm file bị khóa là bản chép. Dữ liệu thử chèn thẳng bằng SQL lúc app đóng rồi chỉ chụp màn cần xem, ít tốn hơn bấm nhập. Ở Phiếu thu, Tab khỏi ô "Phân loại" với chữ mới sẽ mở hộp thêm lý do.

## Rút từ đêm 03→04/12/2026
- **`PerformClick` trên hộp chưa `Show` không làm gì:** ca thử bấm nút phải mở hộp ngoài màn hình trước.
- **`SplitContainer`: không đặt `Panel1MinSize`/`Panel2MinSize` trong hàm dựng** (bề rộng mặc định 150, ném `InvalidOperationException`, hộp không mở được). Đặt trong `Load` sau `SplitterDistance`. Build qua, chỉ mở thật mới lộ: hộp mới nào cũng nên dựng và `Show` một lần bằng script trước khi push.
- **Máy này để 125% nên selftest chạy ở 120 DPI:** kích thước cửa sổ trong ca bố cục phải nhân theo `DeviceDpi`; hộp phải cao không quá 728 px.
- **Đo bố cục 120 DPI ngoài selftest:** exe nhỏ chứa runspace PowerShell, biên dịch `csc -platform:x86 -win32manifest:app.manifest`, đặt cạnh bản build; trong host này còn phải gán `DpiHelper.deviceDpi = 120` bằng reflection. **Bắt buộc thêm `/subsystemversion:6.00`** (như MSBuild), thiếu thì viền cửa sổ đo mỏng hơn app 12 px và hộp quá cao vẫn tưởng vừa.
- **Ca so chuỗi trên bản in:** số ngắn ("24") nằm trong số tiền, nhãn dòng đếm cũng là "Tổng cộng". So cả ô hoặc so đúng số tiền định dạng.
- **agy không build được** nên lỗi biên dịch lộ dần theo từng project; prompt đòi tra chữ ký hàm thật. agy tự tạo subagent rồi chờ thì lượt kết thúc `ERROR`, không có file nào.
- **Control `Dock = Fill` thêm sau cùng phải `BringToFront`** (05/12, hộp đặt bàn): nếu không nó chiếm cả khung, anh em dock đè lên. `DrawToBitmap` vẽ sai thứ tự chồng nên soát bằng cách đo `Bounds` giao nhau; chụp chữ thì dùng `--render-screen` của app.
