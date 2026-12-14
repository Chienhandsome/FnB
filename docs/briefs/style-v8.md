# Brief: Style V8

Spec: [`docs/specs/style-v8/`](../specs/style-v8/index.md) (đã duyệt 13/12/2026).

## Đợt V1 (13/12/2026), patch `style-v8-v1.patch`, base `a840b47`

Đã làm:
- `ThemeTokens`: token `RoleAdd`, `RoleEdit`, `RoleExcel`, `RolePrint`, `Neutral`, `RequiredFill`. Bảng màu không khai thì getter tự suy ra (bảng màu trong selftest vẫn chạy). 4 bảng màu dựng sẵn khai đủ.
- `ContrastChecker`: thêm 7 cặp (chữ trắng trên 6 màu nút, chữ trên ô bắt buộc). Tự tính: thấp nhất 5,35 (nút Đóng), đều ≥ 4,5.
- `FlatButton.Icon` + `IconSize`: icon bên trái chữ, cụm căn giữa; nút tắt vẽ icon xám. Không có icon thì vẽ như cũ.
- `ThemeApplier.RoleColor`: tag `add`/`edit`/`excel`/`print`/`neutral`. Chưa màn nào gắn tag hay icon: đợt V2, V3 mới gắn.
- `Theme/AppFonts.cs` (Body = Segoe UI Semibold, Bold, Light). Đổi 137 chỗ `new Font("Segoe UI…")` trong 43 file (không tính `Diagnostics/`, `Printing/`, `Touch/`). Chữ thường thành Semibold; chữ đã Semibold hoặc Bold giữ nguyên. `BaseForm` mặc định `AppFonts.Body(10)`.
- Selftest `BaseForm: font…` sửa sang so với `AppFonts.BodyFamily`.

Đã kiểm: build MSBuild đạt; `Test-Rules.ps1` ĐẠT; `git apply --check` trên base sạch.

Chưa kiểm:
- Chưa chạy app. Chưa xem 5 màn mẫu có bị cắt chữ vì chữ đậm hơn không (tiêu chí V1).
- Chưa chạy selftest (cần Chiến đồng ý). Ca tương phản sẽ chạy 7 cặp mới.
- Ghi chú nhanh (QuickNote) cố ý giữ font RTF cũ "Segoe UI".

## Đợt V2 (13/12), commit `11bc54e`, issue #125
- agy 2 vòng: hộp thoại không viền, thanh tiêu đề tự vẽ, thân trắng, phím tắt xuống chân, nút chân có icon (Đóng xám), AllowResize thay Sizable ở 12 hộp.
- Claude sửa: màu cứng nút X; lỗi V1 đo chữ nút có icon thành "L…".
- Ngưỡng `fits150` của 3 ca cũ nâng 700 → 728 (mất caption Windows).

## Đợt V3 (13/12), commit `35d46cd`, issue #126
- agy hết hạn mức ở phút 11 (đã viết CardPanel, cây style-v8, đầu cột lưới). Chiến cho Claude làm tiếp phần CatalogView.
- Thanh chật: bỏ chữ phím tắt, rồi nút Excel/In chỉ còn icon (thêm ngoài spec, cần Chiến xem).
- Chụp màn: `KAZUKO_RENDER_ONSCREEN=1` + `--render-screen catalog:DMATHANG` mới thấy viền ô nhập thật.

Chưa kiểm (V2, V3): selftest chưa chạy; kéo/đổi cỡ hộp, rê chuột cây, dòng chọn STT, 125–150% DPI.

## Đợt V4 (13/12), commit `e50fb87`, issue #127
- `Controls/FieldStyle.cs`: ô bắt buộc nền vàng (DynamicForm theo cờ hoặc nhãn "*"; hộp tự dựng: dò nhãn "*" khi Load), ô khóa xám chung, focus 2px, gợi ý "Tên nhãn…" (chỉ ô chữ DynamicForm).

## Đợt V5 (13/12), commit `23b110e`, issue #128
- Dải tab: icon, tab mở nền trắng chữ đậm, Truy cập nhanh pha cam, Ghim icon link, Đóng tất cả nền đỏ.

### Lệch màn chính so với ảnh mẫu (Chiến chốt 13/12: chỉ sửa mục 5, commit `079c6cb`; mục 1–4, 6 giữ nguyên)
1. Thanh menu: mẫu là chữ HOA phẳng, không khung; mình là nút có khung viền.
2. Thanh nút icon: mẫu có vạch chia giữa các nhóm (4 vạch), mình có 1; nút mẫu chữ nhỏ hơn, xuống 2 dòng khi dài.
3. Thanh tiêu đề: mẫu nền cam chuyển sắc như thanh tiêu đề hộp thoại V2; mình nền phẳng.
4. Dải tab: tab mẫu thấp và vuông hơn.
5. Vùng nội dung: mẫu chừa lề khoảng 8px quanh khung; mình sát mép.
6. Thanh trạng thái: mẫu "Xin chào …" bên trái, "giờ · ngày · CSDL: …" bên phải; mình khác thứ tự. Đổi nội dung, nên hỏi trước.
Không làm: hotline trên tiêu đề, nút chuông (chức năng mới, V8-3).

Chưa kiểm (V2–V5): selftest chưa chạy; bấm tay (kéo/đổi cỡ hộp, rê cây, Lưu khi bỏ trống ô bắt buộc, Đóng tất cả với tab ghim); 125–150% DPI.

Còn lại: soát các màn tự tô đầu cột lưới riêng; test tay và selftest khi Chiến cho.
