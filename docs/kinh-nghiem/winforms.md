# Kinh nghiệm: giao diện WinForms, DPI, mẫu in FastReport

## Giao diện và test giao diện

- Chụp màn nội dung (Panel) bằng `--render-screen` cần một form bọc `preview.*`; xem `FundPreviewForm`. Xem ảnh để bắt chữ bị cắt, build qua chưa đủ.
- **Test giao diện phải đi qua sự kiện thật:** agy từng viết hàm hỗ trợ tắt sự kiện rồi gọi thẳng hàm tải lại, nên gỡ dòng nối sự kiện test vẫn qua. Dựng view trong `Form` đã `Show()` ngoài màn hình, thao tác trên control (`PerformClick`, đổi `CurrentCell`, gán `Text`). `DataGridView` chỉ tự chọn dòng đầu khi đã hiển thị, nên test chưa `Show()` thấy hành vi khác app thật.
- **Ẩn cột không phải là chặn quyền:** lưới chọn cả dòng, "Sao chép vùng chọn" từng chép cả cột ẩn, lộ giá vốn cho người không có quyền. Dữ liệu bị cấm thì đừng đưa vào ô; màn nào ẩn cột theo quyền phải có ca test chuỗi sao chép.
- **`Control.Visible` trả `false` khi control cha chưa hiện hoặc đang ẩn**, dù đã gán `true`. Bố cục tính tay phải dựa vào biến trạng thái dữ liệu, không đọc getter này (khối Thu-chi từng bị khối Nhập hàng che).
- **Vùng `AutoScroll` tự cuộn về control đang focus** (`ScrollControlIntoView`), kể cả khi form chỉ `PerformLayout()`. Trang cuộn tự dựng thì override `ScrollToControl`. Ca test cuộn phải so đúng vị trí đích; "scrollY > 0" đã cho qua ảnh sai. Nghi lỗi bố cục mà ảnh không đủ kết luận: nạp bản build vào PowerShell 32-bit (`SysWOW64`), dựng view bằng reflection và in `Bounds`.
- **`CellParsing` trả `DBNull` cho cột `decimal` không có tác dụng:** lưới tự phân tích lại, hiện hộp "DataGridView Default Error Dialog". Selftest treo vì hộp đó. Lưới sửa được phải có `DataError`, ca test đếm số lần.
- **Selftest chạy lâu bất thường mà CPU gần như không tăng:** đang chờ một hộp thoại. Liệt kê cửa sổ của tiến trình bằng `EnumWindows` để đọc chữ, rồi tắt đúng tiến trình trong `_tmp`.
- **Chụp hộp thoại chưa có `--render-screen`:** PowerShell 32-bit, `LoadFrom` exe và DLL của bản build, dựng bằng reflection trên bản chép DB. Ảnh kiểu này có thể thiếu vùng, không dùng để nghiệm thu bố cục.
- **Ảnh có dữ liệu bắt được lỗi selftest không kiểm** (ô số lượng thiếu dấu ngăn nghìn, 26/11). `--render-screen` không có dữ liệu thì nạp bản build bằng PowerShell 32-bit rồi gán giá trị.
- **`SendMessage WM_CHAR` phím cách bị nuốt trong ô đang sửa của `DataGridView`**, kể cả lưới trơn (đã thử 26/11: `a b` thành `ab`). Đưa `WM_KEYDOWN` vào hàng đợi (`PostMessage` rồi `DoEvents`) thì giữ được. Trước khi coi ca test gõ phím lỗi là lỗi app, thử lại trên control trơn.
- **`ThemedDialog.FitTabs` gọi trong `Load`**, không gọi trong constructor: trang tab chưa có kích thước thật nên hộp phình rộng (03/12, hộp Đăng ký). Build qua, chỉ ảnh `--render-screen` mới thấy.
- **Script dựng màn hàng loạt làm hộp lỗi bật lên máy Chiến** (03/12): đặt `Application.SetUnhandledExceptionMode('ThrowException')` trước khi tạo control; thêm màn vào form và hiện rồi mới đóng (tạo rồi `Dispose` ngay làm Danh mục mặt hàng sập, bản trước `084e33d` cũng vậy); không dựng màn có mẫu in từ host PowerShell (tìm DLL cạnh `powershell.exe`). Báo trước nếu có thể hiện cửa sổ.
- **Soát mọi màn một lượt** (03/12): exe nhỏ biên dịch bằng `csc -platform:x86` đặt cạnh `Kazuko_FnB.exe` (chép luôn file `.config`), duyệt cây `MainMenuBuilder.Build`, gọi `ScreenFactory.CreateView/Create`, `SetUnhandledExceptionMode(ThrowException)`, luồng phụ đóng hộp `#32770` và ghi nội dung. Exe này không có manifest DPI nên ảnh ở 96 DPI; kiểm 125% bằng `--render-screen` của app thật.
- **125% mà bố cục không giãn** (03/12): app.manifest khai dpiAware chưa đủ, `App.config` phải có `DpiAwareness` trong `System.Windows.Forms.ApplicationConfigurationSection`, nếu không `DeviceDpi` luôn 96. Exe thử đo DPI phải có `[assembly: TargetFramework]`. Chụp 96 DPI thật: exe không manifest và config bỏ mục này.
- **`FlowLayoutPanel` AutoScroll đổi một ↔ hai cột:** tắt `AutoScroll` trước khi xếp lại, thanh cuộn dọc còn sót ép nút về một cột.
- **`PerformClick` trên hộp chưa `Show` không làm gì:** ca thử bấm nút phải mở hộp ngoài màn hình trước.
- **`SplitContainer`: không đặt `Panel1MinSize`/`Panel2MinSize` trong hàm dựng** (bề rộng mặc định 150, ném `InvalidOperationException`, hộp không mở được). Đặt trong `Load` sau `SplitterDistance`. Build qua, chỉ mở thật mới lộ: hộp mới nào cũng nên dựng và `Show` một lần bằng script trước khi push.
- **Máy này để 125% nên selftest chạy ở 120 DPI:** kích thước cửa sổ trong ca bố cục phải nhân theo `DeviceDpi`; hộp phải cao không quá 728 px.
- **Đo bố cục 120 DPI ngoài selftest:** exe nhỏ chứa runspace PowerShell, biên dịch `csc -platform:x86 -win32manifest:app.manifest`, đặt cạnh bản build; trong host này còn phải gán `DpiHelper.deviceDpi = 120` bằng reflection. **Bắt buộc thêm `/subsystemversion:6.00`** (như MSBuild), thiếu thì viền cửa sổ đo mỏng hơn app 12 px và hộp quá cao vẫn tưởng vừa.
- **Ca so chuỗi trên bản in:** số ngắn ("24") nằm trong số tiền, nhãn dòng đếm cũng là "Tổng cộng". So cả ô hoặc so đúng số tiền định dạng.
- **Control `Dock = Fill` thêm sau cùng phải `BringToFront`** (05/12, hộp đặt bàn): nếu không nó chiếm cả khung, anh em dock đè lên. `DrawToBitmap` vẽ sai thứ tự chồng nên soát bằng cách đo `Bounds` giao nhau; chụp chữ thì dùng `--render-screen` của app.
- **Tệp `.ico` nạp bằng `System.Drawing.Icon` phải lưu cỡ dưới 256 dạng BMP 32 bit, không nén PNG** (24/12): cỡ nhỏ nén PNG thì `Icon.ToBitmap`, `DrawIcon` ra nhiễu màu, trong khi trình duyệt và Explorer vẫn hiện đẹp nên khó thấy. Đổi icon xong phải chụp `--render-main` xem góc trên bên trái.

## Mẫu in

- **In bằng FastReport 1.2.47 cần cả `No1Lib*.dll` của app gốc** (thử ngoài app 26/11): bản FastReport này tự thêm tham chiếu `No1Lib.Utils/Db/Sys`. Đăng ký dữ liệu bằng `DataSet` tên `Data` chứa `Table0`; tham số đúng kiểu (`NGAY` là ngày). Script thử bị treo hơn 400 giây một lần (chưa rõ vì sao): chạy script nạp DLL lạ phải có `timeout`.
- **Mẫu in có `<Total>` trùng tên tham số:** truyền tham số có thể `NullReferenceException`, không truyền thì in số mẫu tự cộng. Gỡ `Total` trùng trước khi truyền, và so số với app gốc bằng hóa đơn **có giảm giá** để các cách tính ra khác nhau.
- **Dựng mẫu từ bản build bằng PowerShell:** thêm `[AppDomain]::CurrentDomain.SetData("APPBASE", "<thư mục build>\")`, không thì báo CS0006 vì tìm DLL ở thư mục của PowerShell. Lớp xuất ảnh tìm theo tên `ImageExport` qua reflection.
- **Mẫu có `StartReportEvent` có thể in thiếu số mà không báo lỗi** (KQKD, 26/11: mất mọi cột %). Dựng được trang chưa đủ: đọc chữ trên trang và tìm từng cột script phải điền. Cách chạy ở `specs/in-xuat-excel/nghiep-vu.md`. Chạy mẫu từ PowerShell còn cần `AssemblyResolve` trỏ vào thư mục build.
- **Trang app gốc ít cột hơn mẫu `.frx` thì có luật ẩn cột:** `TableColumn VisibleByConfigID` trỏ vào `SCONFIG` (26/11, lớp in P0 bỏ sót). Trước khi viết prompt cho mẫu mới, tìm chuỗi này trong `.frx`.
- **Mẫu in gắn theo bảng:** `STEMPLATE.SFORMID` của mẫu phiếu (Đặt hàng, Báo giá) rỗng, liên kết bằng `STABLEDESCID` (bảng `TDATHANG`, `TBAOGIA` trong `STABLEDESC`). Hàm trong biểu thức ô chữ (`ToVndWords`) phải đăng ký bằng `FastReport.Utils.RegisteredObjects.AddFunction`.
- **FastReport dựng bằng XML:** thuộc tính `Landscape` đứng trước `PaperWidth`/`PaperHeight`, đứng sau thì rộng/cao bị đổi chỗ.
- **`TabControl` vẽ lại một lần sau khi tạo** (20/12): nó tự gửi thông điệp `WindowsForms12_TabBaseReLayout`, chạy ở vòng thông điệp kế tiếp. Muốn màn hiện đủ một lần phải xử lý thông điệp này trước khi cho hiện (`SwitchCover.RunPendingTabLayout`).

## Hoãn bố cục ToolStripDropDown thì menu tự hủy (20/12/2026)

`SuspendLayout` trên `ContextMenuStrip` để khỏi bố cục sau mỗi mục: nếu tới `OnOpening` mới bố cục thì đã muộn. WinForms xét `DisplayedItems.Count == 0` trước khi gọi `OnOpening`, coi menu rỗng và đặt `Cancel = true`, nên menu không hiện mà không báo lỗi. Phải `ResumeLayout(true)` ở đầu `SetVisibleCore(true)`.
- **`Items.Clear` rồi đổ lại một `ComboBox` có gợi ý tốn khoảng 20 ms dù chỉ vài mục.** Màn nạp lại thường xuyên thì so danh sách trước, giống thì chỉ chọn lại. Dựng lại control cũng vậy: đổ số liệu mới vào control đang có.
- **`ComboBox.Text` trả tên mục đang chọn, không phải chữ đang hiện.** Gõ đè lên một mục đã chọn thì `Text` vẫn là tên mục cũ. Muốn kiểm thì so hình hoặc đọc bằng `GetWindowText`; muốn bỏ chữ gõ dở thì đặt `SelectedIndex = -1` rồi chọn lại.
