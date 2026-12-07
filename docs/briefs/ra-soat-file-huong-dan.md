# Brief: rà soát file hướng dẫn (07/12/2026)

Base `05f4314`. Commit: `docs: sua cho sai va mau thuan trong file huong dan`.

## Đã làm (nhóm A: chỗ sai hoặc mâu thuẫn)
- `kazuko-patch`: viết lại cho Kazuko_FnB (bản cũ là của KAZUKO ERP).
- `CLAUDE.md`: 32-bit thay cho cấu hình x86; sửa đường dẫn CSDL dev và CSDL gốc.
- `workflow-agy.md`: không đồng ý selftest thì chạy với `-SkipSelfTest`; bỏ mốc "7 ca lỗi cũ".
- Hướng dẫn kiến trúc: bỏ tên `Kz*`, đường dẫn `pos-tap-review/`, câu cấm viết code thanh toán đã cũ.

## Còn lại
- Đã chốt 07/12: xóa cứng; hướng dẫn kiến trúc đã sửa. Giữ bộ lọc đọc `STATUS <> -30`.
- Chiến chốt 07/12: bỏ luôn Thùng rác ở Danh mục nhân viên (spec `nhan-su-cay.md` §3). Đã làm (xem `bo-thung-rac-nhan-vien.md`).
- Đã sửa (07/12): `Publish-AgyFeature.ps1` ghi "không chạy selftest" khi bỏ qua; `CLAUDE.md` bỏ chữ "x86". Chưa chạy cả script publish.

## Nhóm C (07/12, base `5c518c8`)
- Xóa `docs/HUONG-DAN-CHO-CLAUDE.md`.
- Hướng dẫn kiến trúc: bỏ lịch sử tách project, quy trình dựng UI 4 bước, câu Dapper, việc cũ ở §6.
- `kinh-nghiem.md` thành mục lục; nội dung chuyển nguyên văn sang `docs/kinh-nghiem/` (`app-goc`, `build`, `winforms`, `agy`). Rút thêm kinh nghiệm thì ghi vào file con.
- `tools/agy/prompt-template.md` trỏ thêm file con; `specs/menu-he-thong.md` bỏ trỏ theo số dòng.
- Chưa thử vòng agy nào với prompt mới.

## Nhóm B (commit `chore: kiem tu dong cac luat repo`)
- `.gitignore` chặn `.fdb`, `.fbk` ở mọi nơi.
- `tools/check/Test-Rules.ps1`: DB trong git, SQL trong UI, `Button`/`ContextMenuStrip` thô, 500 dòng, màu/font cứng ở dòng mới. Thử 13 ca trên repo tạm: đúng mã thoát cả 13.
- Ngoại lệ `// rule-ok: <lý do>` cho `Button`; đã gắn ở `BookingEditDialog.cs:96` (nút Màu). Script ĐẠT; build 0 lỗi, 3 cảnh báo (chưa so với mốc).
- Đã ghi vào `CLAUDE.md` và `kazuko-patch`. Chưa cài git hook, chưa nối vào `tools/agy`.

## Chưa kiểm
- Không build, không chạy selftest (chỉ sửa tài liệu).
- Các câu hỏi chặn cũ về thanh toán/công nợ đã được trả lời hết chưa.
