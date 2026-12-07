# Brief: rà soát file hướng dẫn (07/12/2026)

Base `05f4314`. Commit: `docs: sua cho sai va mau thuan trong file huong dan`.

## Đã làm (nhóm A: chỗ sai hoặc mâu thuẫn)
- `kazuko-patch`: viết lại cho Kazuko_FnB (bản cũ là của KAZUKO ERP).
- `CLAUDE.md`: 32-bit thay cho cấu hình x86; sửa đường dẫn CSDL dev và CSDL gốc.
- `workflow-agy.md`: không đồng ý selftest thì chạy với `-SkipSelfTest`; bỏ mốc "7 ca lỗi cũ".
- Hướng dẫn kiến trúc: bỏ tên `Kz*`, đường dẫn `pos-tap-review/`, câu cấm viết code thanh toán đã cũ.

## Còn lại
- Chiến chốt: xoá mềm (`STATUS = -30`, hướng dẫn kiến trúc) hay xoá cứng (`workflow-agy.md` §8).
- `Publish-AgyFeature.ps1` vẫn ghi "selftest" vào commit khi đã bỏ qua selftest.
- Sót: `CLAUDE.md` mục "Trong repo" còn "net48 x86"; hướng dẫn kiến trúc §2 và §6 bước 4 còn nhắc x86 / "rồi mới viết code thanh toán".
- Nhóm B (kiểm tự động) và C (gọn bớt): chưa làm.

## Chưa kiểm
- Không build, không chạy selftest (chỉ sửa tài liệu).
- Các câu hỏi chặn cũ về thanh toán/công nợ đã được trả lời hết chưa.
