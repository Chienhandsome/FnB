# Brief: Style chung ST4 (ô chọn, nút tròn, khung nhóm, danh sách, tab, màu lịch)

- Spec: [`docs/specs/style-chung.md`](../specs/style-chung.md), đợt ST4 (S6 và phần control còn lại), **trừ `DateTimePicker`** (xem "Còn").
- **Đã push `f8e46d7` lên main** (base 30fcd80). Claude viết trực tiếp (agy hết hạn mức), Chiến duyệt ảnh và cho push 02/12.
- Làm: `Controls/ThemedToggles.cs` (`ThemedCheckBox`, `ThemedRadioButton`, vẽ chung ở `ToggleDrawing`: ô bo góc, chọn = Primary, chưa chọn = Surface, di chuột viền Primary, hỗ trợ CheckAlign/ThreeState); `Controls/ThemedGroupBox.cs` (`ThemedGroupBox` khung bo góc, tiêu đề đậm; `ThemedListBox` dòng chọn Primary/OnPrimary); `ThemeApplier` thêm nhánh GroupBox thô.
- Đổi `new CheckBox/RadioButton/GroupBox/ListBox` sang bản Themed ở 31 file; 3 `TabControl` (Area/Product/Room EditDialog) sang `ThemedTabControl`. Giữ nguyên: `LoginForm` (kiểu riêng), `PrintTemplateDialog` (ListBox đã tự vẽ).
- S6: `BookingCalendarView` thay 7 hằng màu bằng thuộc tính lấy từ `ThemeManager.Current` (Primary, Info, Danger, Accent…); chữ trên nền thanh/ô phòng chọn bằng `ReadableOn`. Màu từng thanh và loại phòng do DB, giữ nguyên. Icon cây `BookingListView` (bitmap minh họa) không đổi.
- Kiểm: build 0 lỗi, 0 cảnh báo mới; selftest 1693/0 → 1697/0 (4 ca ST4-1..4, `SelfTest.StyleSt4.cs`; ST4-3 quét IL tìm `newobj` control thô). Ảnh trước/sau ở hai theme (ô chọn, radio, nhóm, danh sách, tab, lịch, màn Báo giá). Vòng thừa: build lỗi `ShowFocusCues` protected, ca ST4-4 sai kỳ vọng (Info giống nhau hai theme).
- Chưa kiểm: bấm tay trên app thật; lịch với dữ liệu có thanh đặt phòng (DB mẫu trống); `GroupBox` do DynamicForm tạo.
- Còn: **ST4b** `DateTimePicker` → ô ngày/giờ tự vẽ (12 chỗ/7 file; `BookingEditDialog` dính ~37 chỗ, nhiều ca selftest gọi thẳng `DateTimePicker`); ST3 (MessageBox, Chiến bảo bỏ qua); áp style theo từng màn.
