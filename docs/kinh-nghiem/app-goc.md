# Kinh nghiệm: đối chiếu app gốc

## Tìm đủ nguồn trước khi kết luận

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

## Thêm

- **Hộp con của màn Báo cáo app gốc** (07/12): bấm chuột vào Hủy/Thoát/Chấp nhận chỉ làm nút sáng lên, nhấn Space mới chạy; nút X đóng hộp không ghi. Chấp nhận ở "Thiết lập bộ lọc" ghi lại cả `NAME` (bỏ tiền tố bảng), nên đổi thử thì trả lại nguyên blob cũ bằng `UPDATE` (isql đổi CRLF thành LF, nội dung vẫn đúng). Ô "Tìm:" không bôi chọn bằng bấm ba lần: End rồi Backspace.
- **Mốc ngày phải đo bằng app, không suy từ tên** (07/12): "N ngày gần nhất" của gốc là hôm nay − N, tuần bắt đầu Chủ nhật; bản mới đã viết khác cả hai. Đặt hóa đơn thử đúng ngày biên (hôm nay − N và − N − 1) để thấy bằng số.
- **DB gốc trong `POS TAP` cũng gần rỗng** (07/12: 1 bill 0đ); đừng hứa "soi DB gốc" để có số, chèn hóa đơn thử vào bản chép.

- **Hóa đơn thử cho app gốc:** chèn thẳng vào `TDONHANG` (`LOAI = 0`, `DATHANHTOAN = 30`, có `DCUAHANGID`) và `TDONHANGCHITIET` trên bản chép là đủ để Thống kê mặt hàng bán hiện số (26/11).
- **Menu thả xuống và hộp con của app gốc không hiện trong ảnh chụp** (29/11): vẫn mở thật. Chụp riêng từng cửa sổ của tiến trình bằng `PrintWindow` (liệt kê bằng `EnumWindows`, lớp `WindowsForms10.Window.20808…` là menu thả xuống), lưu PNG rồi đọc: biết chắc mục nào đang sáng trước khi Enter. Mục "Cấu hình toàn hệ thống" nằm cuối menu Quản trị. Nút "…" của tab Số phiếu: click chỉ lấy focus, nhấn Space mới mở hộp. Số phiếu: định dạng ở cột `NOTEMPLATE` (`STABLEDESC`/`SFORM`), không có bộ đếm, số kế = MAX các số khớp mẫu + 1 (`DbUtils.GenSoHoaDon` trong `No1Lib.Sys.DLL`, giải mã bằng `ilspycmd`).
- **Công thức cột ẩn của app gốc** (03/12): không thấy trong `code.cs`, `AELAYOUT`, `SCOLUMN.FORMULA` thì giải mã base64 `ViewConfig` của `GridMapper` trong `layout.xml` (lấy đúng `Object ... name="detail" children`, không phải thẻ `Reference`), tìm `<FORMULA>`. Số phiếu: `SFORM.NOTEMPLATE`.
- **Bản chép app gốc tự đăng nhập và dùng CSDL trong thư mục chép** (03/12): trước khi nhập, kiểm file bị khóa là bản chép. Dữ liệu thử chèn thẳng bằng SQL lúc app đóng rồi chỉ chụp màn cần xem, ít tốn hơn bấm nhập. Ở Phiếu thu, Tab khỏi ô "Phân loại" với chữ mới sẽ mở hộp thêm lý do.
