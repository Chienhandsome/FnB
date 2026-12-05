# ST3: hộp thông báo theo theme (05/12/2026)

Spec `docs/specs/style-st3.md`. Base `ceca0d1`. Claude tự viết. Chiến bảo selftest đạt thì push (05/12): đã commit lên `main`.

## Đã làm
- `Dialogs/ThemedMessageDialog.cs`: nút OK / Có-Không / Có-Không-Hủy bỏ, biểu tượng theo theme, chữ dài tự xuống dòng và cuộn dọc, Ctrl+C, phím Y/N, âm báo hệ thống.
- `Msg.*` dùng hộp mới, giữ chữ ký; thêm `Msg.Show(...)` tự chọn tiêu đề, nút, biểu tượng, nút mặc định.
- Thay hết `MessageBox.Show` gọi thẳng ngoài `Diagnostics/` (34 chỗ ở dialog và `MainForm`).
- `--render-screen` có thêm `preview.msgbox`.

## Đã kiểm
- Selftest 05/12: **1814/0**.
- Build đạt. Script mở hộp thật ngoài màn hình: 20/20 (nút, mặc định, Esc, ✕, Y, chép nội dung, nội dung dài, đổi theme, chế độ im lặng, chủ rỗng/đã đóng).
- Ảnh chụp bằng app ở 125%: đủ 3 dòng, nút không cắt.
- Không còn `MessageBox.Show` ngoài `Diagnostics/`.

## Chưa kiểm
- Chưa bấm tay, chưa thử màn cảm ứng.
- Hộp nội dung rất dài mới đo bằng script, chưa chụp bằng app.
- Kiểu khác của hộp Windows (Thử lại/Hủy…) không hỗ trợ, gọi sẽ báo lỗi; hiện không nơi nào dùng.
