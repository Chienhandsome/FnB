# Spec: Sửa nhỏ theo feedback sếp 14/12/2026

- Trạng thái: **CHỜ CHIẾN DUYỆT**. Nghiệp vụ Chiến đã trả lời 14/12 (`docs/work/feedback-sep-14-12.md`). Base `b227e5a`.
- Loại: nhẹ, không đổi tiền/giá/kho. Mỗi mục là **một patch riêng** (skill `kazuko-patch`), làm theo thứ tự dưới.
- Không đổi cấu trúc DB. Không hard-code màu: dùng token + `ThemeManager`.

## S1. Đăng nhập xong không lộ desktop
- Hiện tại: `Program.cs` đóng `LoginForm` (ShowDialog trả OK) rồi mới `new MainForm(session)`; khoảng tạo MainForm và `OnShown` (sao lưu tự động, máy chủ từ xa, HĐĐT, AppFood...) không có cửa sổ nào → người dùng thấy desktop.
- Làm: sau khi đăng nhập đúng, LoginForm **không đóng** mà chuyển sang trạng thái "Đang mở chương trình..." (khóa nút, con trỏ chờ); MainForm tạo xong và vẽ xong lần đầu (`Shown` + `Application.DoEvents`/`BeginInvoke`) thì mới đóng LoginForm. Cách khác chấp nhận được: splash nhỏ topmost giữa màn hình, đóng khi MainForm `Shown`.
- Cũng áp cho đường đăng xuất → đăng nhập lại (vòng lặp trong `Program.cs`) và tự đăng nhập.
- AC: từ lúc bấm Đăng nhập tới khi MainForm hiện, luôn có một cửa sổ của app trên màn hình; lỗi khi tạo MainForm vẫn báo như cũ.

## S2. Enter sang ô tiếp, mở hộp thì về ô đầu
- Áp ở lớp chung `ThemedDialog` (`Kazuko_FnB.UI/Dialogs/ThemedDialog*.cs`) cho mọi hộp thêm/sửa danh mục.
- Enter trong ô nhập 1 dòng (TextBox, NumberBox, ComboBox, DateTimePicker, ô lookup): sang ô **nhập được** kế tiếp theo TabIndex (bỏ ô ẩn, khóa, chỉ đọc).
- Enter ở **ô nhập cuối cùng** = bấm **Lưu** (Chiến chốt).
- Không đổi: ô nhiều dòng (Enter xuống dòng), lưới (Enter theo luật lưới), combo đang xổ (Enter chọn mục), nút đang focus (Enter bấm nút đó). Esc giữ như cũ.
- Hộp mở ra (thêm mới hoặc sửa) và sau "Lưu và thêm tiếp": focus **ô nhập đầu tiên** (ô bắt buộc đầu tiên, thường là Tên/Mã), chọn sẵn chữ trong ô.
- Hộp nào đã tự xử lý phím Enter riêng (bán hàng, thanh toán, cảm ứng, bàn phím số) thì giữ nguyên, ghi danh sách hộp được loại trừ vào brief.
- AC: ở hộp mặt hàng, khách hàng, nhà cung cấp, kho, bàn: Enter đi hết các ô rồi lưu; không có hộp nào đóng khi Enter ở ô giữa.

## S3. Xuất Excel xong hỏi mở file
- Đã có câu hỏi `PrintConstants.ConfirmOpenExportedFileMessage` ở `GridExcelExporter` và `IPrintOutputHandler`. Rà **mọi** đường ghi file Excel còn lại (`ProductQuickAddExcelWriter`, `ProductQuickUpdateDialog.Actions`, `UncountedStockDialog`, xuất báo cáo qua `FastReportEngine`, tab báo cáo, thống kê...) và gọi cùng một hàm hỏi + mở (`Process.Start` với `UseShellExecute`).
- Mở lỗi (máy không có Excel) thì báo một câu, không văng.
- AC: mọi nút "Xuất Excel" sau khi ghi xong đều hỏi "Bạn có muốn mở file đã xuất không?"; Có → mở file.

## S4. Cấu hình toàn hệ thống
- **Vị trí menu:** trong `MainMenuBuilder.ArrangeAdminMenu`, đưa mục "Cấu hình toàn hệ thống" xuống **cuối** menu Quản trị (sau "Giao diện chương trình"). Thẻ Truy cập nhanh không đổi.
- **Lưu là đóng:** ở `ConfigDialog`, bấm Lưu thành công thì đóng hộp luôn (DialogResult OK). Lưu lỗi thì giữ hộp, báo lỗi.
- **Ô tìm kiếm đơ:** ô tìm của `ConfigDialog` đang lọc ngay mỗi phím. Đổi sang debounce ~300 ms (`Timer` một lần, gõ tiếp thì đặt lại); khi lọc thì `SuspendLayout`/`BeginUpdate`, không dựng lại control đã có nếu chỉ ẩn/hiện được. Đo trước/sau (ms cho một lần lọc với ~200 khóa) và ghi vào brief.
- Ô "Cho phép âm kho" ở hộp này: **bỏ**, xem `am-kho-theo-kho.md` (không sửa lỗi bấm không được nữa).

## S5. Số tách hàng nghìn ngay lúc gõ
- `Kazuko_FnB.UI/Controls/NumberBox.cs`: đang hiện `FormatForEdit` (không dấu chấm) khi focus, chỉ đổi sang `FormatForDisplay` khi rời ô.
- Làm: trong lúc focus, mỗi lần chữ đổi thì định dạng lại phần nguyên có dấu chấm hàng nghìn (`1.000.000`), giữ phần thập phân người dùng đang gõ.
- **Chiến chốt 14/12: phẩy là thập phân**, chấm chỉ là dấu nghìn khi hiển thị. Bấm phím chấm (hoặc chấm bàn phím số) ở ô có `DecimalPlaces > 0` thì chèn phẩy thập phân (gõ `1.5` ra `1,5`); ô không có số lẻ thì bỏ qua phím chấm/phẩy. Dán chuỗi vẫn đọc theo `NumberInput` như cũ. Đổi chốt 26/11 ("chấm hay phẩy đều là thập phân") ở **lúc gõ**: sửa dòng "Đọc số" trong `docs/khac-app-goc.md` và ghi chú `QUEUE.md` 26/11.
- Con trỏ phải giữ đúng vị trí tương đối với các chữ số (đếm số chữ số bên trái con trỏ trước và sau khi định dạng). Xóa/Backspace qua dấu chấm thì xóa chữ số bên cạnh.
- Ô dán, ô âm, ô có giới hạn min/max giữ luật cũ của `NumberInput`.
- AC: gõ `1234567` thấy lần lượt `1`, `12`, `123`, `1.234`, ... `1.234.567`; con trỏ luôn ở cuối; sửa chữ số giữa không nhảy con trỏ; giá trị lưu không đổi so với trước.

## S6. Nút Xóa trên thanh nút cây trái
- Mọi màn có cây thư mục bên trái (nhân viên, nhóm mặt hàng, nhóm khách hàng, nhóm NCC, voucher, báo cáo... xem `specs/tab-duoi-cay-trai`): thêm nút **Xóa** (biểu tượng thùng rác, kiểu nút Xóa đỏ theo `style-chung.md`) vào thanh nút của cây.
- Bật khi nút cây đang chọn **xóa được** (không phải gốc, không phải mục hệ thống, người dùng có quyền xóa, thư mục rỗng nếu luật đòi); tắt trong các trường hợp còn lại. Bấm = cùng hành động với menu chuột phải "Xóa" / phím Delete của cây đó (dùng lại hàm có sẵn, không viết luật xóa mới).
- Khi `thung-rac-danh-muc.md` xong, nút này đi theo luật thùng rác.

## S7. Ô đang nhập trên lưới rõ hơn
- Áp **mọi lưới nhập liệu** (lưới sửa được trong hộp: Thêm nhanh bàn, Cập nhật nhanh mặt hàng, chi tiết phiếu kho, định lượng, báo giá, khách đặt hàng...).
- Ô sửa được: nền token "input" khác nền ô chỉ đọc; ô đang sửa (`EditingControl`): viền 2px màu nhấn + nền sáng hơn; ô chỉ đọc không có con trỏ sửa.
- Làm ở lớp chung (lưới theme hoặc helper áp cho `DataGridView`), không sửa từng màn. Thêm token mới vào bảng màu nếu cần, có đủ cho mọi bảng màu.

## S8. Ô bàn cố định cỡ + tổng tiền
- `TableMapView.cs` / `TableTileButton.cs`: ô bàn đang dãn theo bề ngang. Đổi thành **cỡ cố định, không dãn** (Chiến chốt); màn rộng thì thêm cột. Cỡ mặc định **120 × 90 px ở 100% DPI** (nhân theo DPI; Chiến chốt 14/12); nếu cấu hình `KichThuocHienThiOGiaoDienDichVu` có giá trị thì vẫn theo cấu hình, chỉ bỏ phần dãn.
- Bàn đang có bill: hiện **tổng tiền bill** (định dạng `#.##0`) trên ô, dưới tên bàn. Tổng tiền lấy từ dữ liệu đã nạp cho sơ đồ bàn (không thêm truy vấn mỗi ô); tự làm tươi theo chu kỳ 20 giây sẵn có.
- Màn cảm ứng: áp cùng luật nếu dùng chung `TableTileButton`; nếu không, ghi lại là chưa làm.
- AC: ở 1280, 1366, 1920 ngang, ô bàn cùng cỡ; tên bàn dài thì cắt "...", không tràn.

## S9. Nút Từ xa ở thẻ Hóa đơn điện tử
- `MainMenuBuilder.QuickBorrow.cs`: nhóm "Hóa đơn điện tử" đổi `"Danh mục hóa đơn hủy"` thành mục **"Từ xa"** (mục menu ngoài trong `Shell/ExtraMenu.cs`). "Danh mục hóa đơn hủy" vẫn ở menu, chỉ bỏ khỏi thẻ.
- AC: thẻ HĐĐT ở trang chủ có nút Từ xa, bấm mở tab Từ xa.

## Kiểm
- Build MSBuild cấu hình mặc định, `tools/check/Test-Rules.ps1` ĐẠT. Không tự chạy selftest.
- Chụp ảnh trước/sau cho S1, S7, S8 bằng `--render-screen` nếu có; còn lại ghi checklist bấm tay vào brief.
