# Style V8: chi tiết giao diện

Quyết định V8-1…V8-6 ở [index.md](index.md). Quy tắc chung của [style-chung.md](../style-chung.md) (token, DPI, cảm ứng, kế thừa control hệ thống) vẫn áp dụng.

## 1. Token mới (`ThemeTokens`, `BuiltInThemes`)

Thêm token, khai giá trị cho cả 4 bảng màu dựng sẵn; không đổi màu token cũ.

| Token | Dùng cho | Gợi ý (Cam Nắng) |
|---|---|---|
| `RoleAdd` | nút Thêm, Tạo mới | = `Success` |
| `RoleEdit` | nút Chỉnh sửa | = `Info` |
| (dùng `Danger`) | nút Xóa | không thêm token |
| `RoleExcel` | Thêm excel, Xuất excel, Nhập excel | xanh rêu, đậm hơn `Success` |
| `RolePrint` | In, Xem in | tím |
| `RequiredFill` | nền ô bắt buộc | vàng kem nhạt (pha `Warning` với `Surface`) |
| `Neutral` | nút Đóng (V8-2) | xám đá, chữ trắng |

Màu nền mỗi nút và chữ trắng phải đạt AA (`ContrastChecker`), giống các cặp đang có.

## 2. Nút (`FlatButton`, `ThemeApplier.ApplyButton`)

- `FlatButton` thêm thuộc tính `Icon` (Image): vẽ icon bên trái chữ, cỡ 18px × DPI, cách chữ 6px. Không có icon thì vẽ như hiện tại.
- Thêm tag vai trò: `add`, `edit`, `excel`, `print`, `neutral` (ngoài `danger`, `selected` đang có). Tag rỗng, `primary`, `muted`: cam như S1.
- Vẫn vẽ 3D như ST1 (dải sáng tối, nhấn thì lún), chỉ đổi màu nền theo vai trò.

## 3. Hộp thoại (`Dialogs/ThemedDialog.cs`, áp cho 108 hộp)

- **Thanh tiêu đề tự vẽ:** bỏ khung Windows (`FormBorderStyle.None`). Dải đầu hộp thành thanh tiêu đề: nền chuyển `Primary` → pha sáng 15%, chữ tiêu đề IN HOA, trắng, đậm; bên phải có nút X đóng (viền trắng mờ, đổi màu khi rê chuột). Kéo thanh để di chuyển hộp. Thêm viền 1px `Primary` quanh hộp và bóng đổ (`CS_DROPSHADOW`). Hiện tại tiêu đề lặp 2 lần (khung Windows + dải cam), làm xong chỉ còn 1.
- **Thân hộp nền trắng (`Surface`)** thay nền kem (`Background`), để ô bắt buộc vàng nổi lên. Chân hộp giữ nền pha nhẹ như hiện tại.
- **Dòng tiêu đề phụ:** dòng mô tả (`subtitle`) nằm dưới thanh, nền `Surface`, chữ `Text` cỡ 13 Semibold, có icon 24px bên trái. Icon lấy theo nhóm menu của màn mở hộp (ví dụ Quỹ → `money_transfer.png`), từ `IconCatalog` có sẵn; hộp không xác định được nhóm thì không icon. Có đường kẻ mảnh `Border` ngăn với thân. Phần phím tắt cuối mô tả (cụm trong ngoặc chứa `Ctrl`, `ESC` hoặc `F<số>`) được `ThemedDialog` tự tách ra, không phải sửa từng hộp.
- **Dòng phím tắt ở chân:** cụm vừa tách hiện thành dòng chữ nhỏ (`TextMuted`, cỡ 9) dưới hàng nút, căn trái, ví dụ `(Ctrl+L: Lưu, Ctrl+S: Lưu & Mới, ESC: Đóng)`.
- **Nút chân:** `AddButton` tự gán icon theo chữ, từ `IconCatalog` có sẵn (V8-6):

| Chữ nút bắt đầu bằng | Icon (`Assets/icons`) | Màu |
|---|---|---|
| Lưu & Mới | `plus.png` | cam |
| Lưu & In, Lưu & Xem in, In | `print.png` | cam |
| Lưu, Đồng ý, OK | `approve.png` | cam |
| Đóng, Hủy, Thoát | `cancel.png` | `Neutral` |
| Xóa | `delete_row.png` | `Danger` |
| khác | không icon | cam |

  Nút chân cao 40px (đang 38), rộng tối thiểu 110px để gần ảnh mẫu và dễ chạm.
- Phím ESC, Alt+F4, Enter, thứ tự Tab giữ như cũ. Hộp vẫn căn giữa màn cha.

## 4. Ô nhập (`InputBox`, `NumberBox`, `DateBox`, `LookupCombo`, `ThemedComboBox`)

- Thêm thuộc tính `Required` (bool). Ô bắt buộc tô nền `RequiredFill`. Hộp nào đang đánh dấu `*` ở nhãn thì gắn `Required = true` và bỏ dấu `*` khỏi nhãn (ảnh mẫu không có `*`).
- Ô khóa (`Enabled = false` hoặc `ReadOnly`): nền pha `TextMuted` 12% với `Surface`, viền nhạt hơn. Hiện ô khóa của combo đã xám; thống nhất cho mọi loại ô.
- Ô đang nhập: viền `Primary` dày 2px (đang 1px, nhạt), để thấy rõ ô nào đang được chọn như ô "Phân loại" trong ảnh mẫu.
- Chữ gợi ý (`Placeholder`): mỗi ô trống trong hộp có gợi ý dạng "Tên nhãn…" (ví dụ "Lý do thu…"). Đây là việc dò từng hộp, làm theo lô ở [nghiem-thu.md](nghiem-thu.md) §Đợt V4.

## 5. Màn danh mục (`CatalogView*.cs`)

- Không thêm dải tiêu đề khung (V8-5).
- **Thanh nút:** mỗi nút có icon và phím tắt trong chữ, màu theo vai trò:

| Nút | Chữ mới | Icon | Tag |
|---|---|---|---|
| Thêm mới | Thêm mới (Insert) | `plus.png` | `add` |
| Chỉnh sửa | Chỉnh sửa (F4) | `view_details.png` | `edit` |
| Xóa | Xóa (Del) | `delete_row.png` | `danger` |
| Thêm excel / Xuất excel | giữ chữ | `import.png` / `export.png` | `excel` |
| In | giữ chữ | `print.png` | `print` |
| Làm mới, nút khác | giữ chữ | `refresh.png` / không | cam |

  Phím tắt ghi trong chữ phải là phím đang chạy thật trên màn đó; màn nào chưa có phím thì không ghi.
- **Ô tìm:** đặt bên phải thanh nút như ảnh mẫu, có nhãn "Lọc" kèm kính lúp ở trái ô (gắn liền khung ô), gợi ý "Tìm tên, mã, SĐT… (F3)" tùy màn.
- **Lưới (áp cả app qua `ThemeApplier.ApplyGrid`):** đầu cột nền `Primary`, chữ `OnPrimary` đậm, căn giữa. STT (`DrawRowNumber`) hiện 2 chữ số (01, 02…; từ 100 trở đi hiện đủ số), dòng đang chọn tô cột STT `Primary`.

## 6. Màn chính

Đã có thanh tiêu đề tự vẽ, dải nút icon, tab có Ghim / Đóng tất cả, thanh trạng thái. Đợt cuối chụp màn chính đặt cạnh ảnh mẫu, chỉ sửa lệch nhỏ (khoảng cách, cỡ chữ, vạch chia nhóm), không đổi chức năng, không đổi icon. Danh sách lệch ghi vào brief rồi trình Chiến trước khi sửa.
