# Spec: Style chung cho toàn bộ UI

- Trạng thái: **ĐÃ DUYỆT 02/12/2026** (Chiến: "Duyệt, giao ST1"; S6, S7 duyệt theo đề xuất). Thay bản nháp 29/11 ở worktree `heuristic-bouman`.
- Base: `origin/main` @ `b254b5a` (sau B7; số đếm ở bảng hiện trạng vẫn đúng vì B7 không đụng control dùng chung).
- Loại: nhẹ về nghiệp vụ (không đụng tiền/kho), nặng về số file. Không đổi logic, không đổi DB.
- Nguồn: đọc `Controls/*`, `ThemeApplier.cs`, `Draw.cs`, `Msg.cs`, quét `Kazuko_FnB.UI/` (không tính `Diagnostics/`) ngày 02/12.

## Quyết định của Chiến

| # | Quyết định | Ngày |
|---|---|---|
| S1 | **Mọi nút cùng một kiểu: nút cam 3D có viền.** Không còn nút trắng viền (kiểu "phụ"). | 01/12 |
| S2 | **Nút Xóa: nền đỏ, chữ trắng rõ nét, chữ đậm.** | 01/12 |
| S3 | **Bỏ hẳn spinner** (mũi tên lên/xuống) ở ô số. | 02/12 |
| S4 | **Viền cam** (như ô nhập) cho lưới, cây, danh sách, tab; bỏ viền đen. | 02/12 |
| S5 | **MessageBox đổi sang hộp tự vẽ theo theme** cho cả app. | 02/12 |
| S6 | Màu lịch đặt phòng đưa vào token theme (Info/Success/Danger/Accent/TextMuted…), không giữ màu hằng. | Duyệt theo đề xuất 02/12 |
| S7 | Mỗi đợt kiểm 2 bảng màu: "Cam Nắng" và "Xanh Biển" (bộ màu có sẵn không có theme tối; sửa 02/12). | Duyệt theo đề xuất 02/12 |

## Hiện trạng (đếm 02/12 trên main)

| Loại | Số chỗ / file | Ghi chú |
|---|---|---|
| Nút `FlatButton` không gắn `primary`/`danger` | ThemeApplier.ApplyButton: nhánh else = nền trắng viền cam | vi phạm S1 |
| Nút `danger` | 36 chỗ | chưa chữ đậm (S2); một số nút "Xóa…" chưa gắn `danger` (cần lọc: chuỗi "Xóa" có 109 lần, gồm cả câu hỏi/nhãn) |
| `FlatButton` vẽ phẳng | Controls/FlatButton.cs | chưa 3D (S1) |
| `TextBox` thô | 146 / 52 file | viền FixedSingle đen (ThemeApplier.cs:99) |
| `NumberBox` (kế thừa NumericUpDown) | 124 / 32 file | spinner Windows, viền FixedSingle (ThemeApplier.cs:117) |
| `ComboBox` thô | 46 / 31 file | |
| `CheckBox`/`RadioButton` thô | 53 / 26 file | |
| `ListBox`/`TreeView`/`ListView` thô | 18 / 17 file | viền đen (ThemeApplier.cs:81,90) |
| `DateTimePicker` | 12 / 7 file | |
| `TabControl` thô | 3 / 3 file | AreaEditDialog, ProductEditDialog, RoomEditDialog |
| `ThemedTabControl` viền `SystemColors.WindowFrame` | ThemedTabControl.cs:44,61 | S4 |
| Lưới `DataGridView` viền đen | ThemeApplier.cs:203 | S4 |
| `GroupBox` thô | 7 / 7 file | |
| `MessageBox.Show` | `Msg.cs` (4 hàm) + 34 chỗ gọi thẳng / 29 file | S5 |
| Màu cứng | BookingCalendarView.cs (24), LoginForm.cs (10), BookingListView.cs (5) | S6; BuiltInThemes.cs là định nghĩa theme, hợp lệ |

## Đợt làm (mỗi đợt một vòng agy, control chung trước)

| Đợt | Việc | File chính |
|---|---|---|
| **ST1 Nút + viền** | `FlatButton` vẽ 3D (dải sáng tối dọc, viền đậm hơn nền, bóng dưới nhẹ, nhấn thì lún); `ApplyButton`: mọi tag khác `danger` → kiểu cam (Primary/OnPrimary); `danger` → Danger + chữ trắng **Bold**; tag `muted` cũ cũng thành cam. Rà mọi nút có chữ bắt đầu "Xóa" (Xóa, Xóa dòng, Xóa phiếu…) → gắn `danger`. Viền cam cho lưới/cây/danh sách/tab: `Draw.FieldBorder(t)` + `BorderStyle.None` + khung vẽ bằng host; `ThemedTabControl` bỏ `SystemColors.WindowFrame`. | FlatButton.cs, ThemeApplier.cs, Draw.cs, ThemedTabControl.cs, Controls/BorderedHost.cs (mới), các màn có nút Xóa |
| **ST2 Ô nhập** | `TextBox` → kiểu bo góc viền cam (mở rộng `InputBox` hoặc `ThemedTextBox` mới, giữ API TextBox); `NumberBox` ẩn spinner (S3), khung bo góc; `ComboBox` → `ThemedComboBox` (mũi tên, viền, danh sách theo token); **sửa bố cục Quản lý bán hàng / Điều chỉnh hóa đơn**: nhãn bị cắt ("Ng", "Số", "Ghi", "Tiền", "Thuế"…), ô ngày cắt chữ ("02/12/202"), khung phải tràn mép (Chiến chỉ ra 02/12, ảnh màn Quản lý) | Controls/*, ThemeApplier.cs |
| **ST3 Hộp thoại thông báo** | `ThemedMessageDialog` (tiêu đề theo loại Cảnh báo/Thông báo/Lỗi/Xác nhận, nút cam, mặc định nút "Không" ở Confirm như cũ); `Msg.*` dùng hộp mới; 34 chỗ `MessageBox.Show` thẳng đổi sang `Msg.*`. Selftest: hộp phải có cơ chế đóng/tự trả lời khi chạy selftest (không chặn như ca Payroll). | Msg.cs, Controls/ThemedMessageDialog.cs |
| **ST4 Control còn lại** | `ThemedCheckBox`/`ThemedRadioButton`, `ThemedListBox`, `ThemedGroupBox`, `TimeBox` thay `DateTimePicker`, `TabControl` thô → `ThemedTabControl`; S6 màu lịch đặt phòng | Controls/*, BookingCalendarView.cs, LoginForm.cs |
| **ST5..n Áp từng màn** | Thay kiểu thô bằng control mới theo lô ~8–10 file/lô; chỉ đổi kiểu + gán token, không đụng logic | các file ở bảng hiện trạng |

## Quy tắc chung

- Không hard-code màu/cỡ chữ ngoài `Theme/`; mọi màu lấy từ `ThemeTokens` / `Draw.*`.
- Control mới kế thừa control hệ thống (giữ API, sự kiện, bàn phím, cảm ứng), để code nghiệp vụ chỉ đổi `new X` → `new ThemedX`.
- High-DPI: vẽ theo `DeviceDpi`; chạm cảm ứng: vùng bấm không nhỏ hơn hiện tại.
- Không đổi kích thước/bố cục màn ngoài phần do control mới gây ra; nếu control mới làm chữ bị cắt thì sửa bố cục màn đó trong cùng đợt.

## Tiêu chí nghiệm thu (mỗi đợt có ca selftest tên "ST<n>-<số>")

- ST1: mọi `FlatButton` trên các màn mẫu (mở bằng selftest) có FillColor = Primary trừ nút `danger`; nút `danger` có Font Bold và FillColor = Danger; mọi nút có chữ bắt đầu "Xóa" là `danger`; không còn `BorderStyle.FixedSingle` ở lưới/cây/danh sách; `ThemedTabControl` không dùng `SystemColors`.
- ST2: duyệt cây control các màn mẫu: không còn `TextBox`/`ComboBox` thô; `NumberBox` không hiện spinner; nhập số, Enter, Tab, cảm ứng như cũ (ca nhập số cũ vẫn đạt).
- ST3: không còn `MessageBox.Show` trong `Kazuko_FnB.UI` (trừ `Diagnostics/`); `Msg.Confirm` trả đúng Yes/No, mặc định No; selftest không bị chặn bởi hộp thông báo.
- ST4: không còn `DateTimePicker`, `TabControl`, `GroupBox`, `CheckBox`/`RadioButton`, `ListBox` thô; lịch đặt phòng đổi màu khi đổi theme.
- Mọi đợt: selftest toàn bộ không thêm ca lỗi; chụp trước/sau 5 màn mẫu (Tồn kho, Sử dụng dịch vụ, Quản lý bán hàng, Phiếu xuất kho, Cấu hình) ở 2 theme (S7), Claude xem ảnh bắt chữ cắt.

## Không làm

Không đổi nghiệp vụ, không đổi DB, không đổi bộ màu theme có sẵn, không làm POS tablet.
