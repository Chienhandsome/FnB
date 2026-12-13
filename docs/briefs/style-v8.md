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

Còn lại: V2 (khung hộp thoại), V3 (danh mục, lưới, khung thẻ, cây), V4 (ô nhập), V5 (màn chính, dải tab).
