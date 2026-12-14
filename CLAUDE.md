# CLAUDE.md — KAZUKO TEA (bản viết lại, repo FnB)

Đọc trước khi làm bất cứ việc gì: spec trong `docs/specs/` liên quan tới task (spec dạng thư mục: đọc `index.md` trước, chỉ mở phần cần). Task đang dở hoặc đã xong có `docs/briefs/<ten>.md`: đọc file đó trước khi mở lại spec. Các quyết định trong `docs/` là chuẩn của dự án.

Trước khi viết/sửa spec, đối chiếu app gốc, hỏi nghiệp vụ, build hoặc test: đọc [`docs/kinh-nghiem.md`](docs/kinh-nghiem.md) và làm theo. Rút thêm được kinh nghiệm thì bổ sung vào file đó.

## Dự án

Viết lại nội bộ phần mềm quản lý F&B **KAZUKO F&B** (sản phẩm của chính công ty, sếp giao làm lại). Stack: **WinForms** desktop (Windows-only), **.NET Framework 4.8**, chạy **32-bit** (AnyCPU + `Prefer32Bit`), **Firebird 2.5 Embedded** (`fbembed.dll` 32-bit), SQL viết tay (không ORM), FastReport, MVP/MVVM nhẹ. Nghiệp vụ giữ **y hệt** app gốc; UI làm lại hiện đại hơn, có tính năng đổi bảng màu; dùng chung schema `DATA.FDB` (không đổi cấu trúc, trừ 6 cột thêm theo `docs/specs/nang-cap-csdl-va-du-lieu-pos-tap.md` §2, Chiến chốt 14/12).

Trong repo:
- `Kazuko_FnB/` — solution đang viết lại (WinForms net48, chạy 32-bit), tách 5 project classic (đã tách 19/11/2026): `Kazuko_FnB.UI` (exe, WinForms + theme), `Kazuko_FnB.Services` (luật nghiệp vụ), `Kazuko_FnB.Data` (repository Firebird), `Kazuko_FnB.Domain` (DTO/entity), `Kazuko_FnB.Infrastructure` (cấu hình). Tham chiếu một chiều UI → Services → Data → Domain. Mở `Kazuko_FnB/Kazuko_FnB.slnx`, startup = `Kazuko_FnB.UI`. `bin/obj/.vs` đã gitignore.
- `POS TAP/` — app gốc (binary + `Database/DATA.FDB`): chỉ tham chiếu, **không sửa**.
- `POS_TAP_SRC_EXPORT/` — mã form/báo cáo xuất từ DB để đọc (gitignored); có đồ thị graphify (`graphify-out/`) để tra cứu chức năng.
- `docs/specs/` — spec. Bản copy CSDL để dev/test ở `Kazuko_FnB/Database/` (gitignored).

## Làm việc với Chiến

- Trước mọi task và trước mọi câu trả lời về repo: `git fetch origin main` và xác nhận commit mới nhất. Không làm việc trên base cũ.
- Chạy app bằng F5 trong Visual Studio. Trước khi build/run phải tắt hẳn app đang chạy (đóng cửa sổ + Shift+F5 nếu đang debug), nếu không DLL bị lock (MSB3021/MSB3027). Nếu luồng bị chặn vì app đang chạy thì tự tắt đúng tiến trình của workspace này, không chờ Chiến tắt tay.
- Kiểm tra biên dịch bằng **MSBuild hoặc Visual Studio** ở cấu hình mặc định; không truyền `Platform=x86` (lỗi MSB4126). (`Kazuko_FnB` là .NET Framework classic, không phải SDK-style).
- **Không tự chạy selftest** (Chiến chốt 03/12/2026). Thấy cần thì đề xuất trước khi làm, nêu lý do; Chiến đồng ý mới chạy. Áp dụng cả khi spec hay quy trình khác ghi phải chạy selftest. Kiểm mặc định là build.
- Sửa code thì làm theo skill `kazuko-patch`: 1 patch/task, build trên đúng base, verify `git apply --check` trên main sạch, strip BOM, ghi rõ base commit.
- Trước khi giao việc cho `agy`: đọc [`docs/model-agy.md`](docs/model-agy.md) và truyền `-Model` theo bảng ở đó.
- Trước khi sửa `CLAUDE.md`, `.claude/`, `docs/workflow-agy.md` hoặc `tools/agy/`: trình bày diff, chờ Chiến bảo "go" mới sửa.
- Xong mỗi task có sửa file trong repo: ghi `docs/briefs/<ten>.md`, tối đa khoảng 30 dòng (đã làm gì, commit nào, còn gì, điều chưa kiểm). Có sẵn thì cập nhật, không chép lại spec.
- Xong mỗi chức năng (kể cả khi dừng giữa chừng): thống kê hiệu quả, báo trong chat và thêm một dòng vào `docs/hieu-qua.md` gồm số vòng và thời gian agy, nguyên nhân từng vòng thừa (do Claude, do agy, do đổi yêu cầu), số lần Claude tự sửa, selftest trước → sau, lỗi bắt được ở bước nào, hạn mức gói đầu và cuối, một bài học. Chỉ ghi số đo được; không đo được thì ghi "chưa đo".
- Code mới: mỗi file `.cs` tối đa 500 dòng, tách module nhỏ, rõ trách nhiệm. File cũ đã quá 500 dòng chỉ tách khi có việc đụng tới, không tách đồng loạt.
- Trước khi giao patch hoặc commit code: chạy `tools/check/Test-Rules.ps1`, phải ĐẠT.
- Không commit, không push khi chưa được Chiến bảo. **Ngoại lệ (Chiến duyệt 25/11/2026), chỉ khi làm chức năng theo [`docs/workflow-agy.md`](docs/workflow-agy.md) (Antigravity CLI viết code, Claude kiểm):**
  - Được chạy `agy` trong worktree của chức năng; được tạo/xóa worktree trong `D:\Working\fnb-agy-work\`.
  - Được commit và push lên `main` (chỉ fast-forward) code của `agy` đã qua đủ các bước kiểm ở §4 của file đó, cùng các commit `fix(claude)` của vòng đó, không cần hỏi.
  - Được tạo issue nhãn `agy-patch` và comment lên đó.
  - Được `git revert` commit của một chức năng khi Chiến yêu cầu.
  - Vẫn cấm: force-push, sửa lịch sử `main`, sửa `DATA.FDB` gốc, commit file DB. Có điểm phải dừng theo §4 thì dừng, không push.
- Không sửa `DATA.FDB` gốc (trong `POS TAP/Database/`); không commit file DB (có thể chứa dữ liệu thật). Dev/test dùng bản copy.

## Quy trình spec-driven

Idea → viết spec (lệnh `/spec`) → Chiến duyệt spec → plan → implement → verify theo acceptance criteria trong spec. Không code khi spec chưa được duyệt. Nghiệp vụ tiền/giá/kho/công nợ là lõi: chưa rõ thì hỏi, không đoán. **Ngoại lệ:** khi chạy vòng lặp tự động, Claude được tự duyệt spec theo [`docs/workflow-agy.md`](docs/workflow-agy.md) §10.1 (loại nhẹ) và §10.1.1 (loại nặng, chỉ khi Chiến bật chế độ vắng mặt).

## UI

Dialog gọn, hạn chế vertical scroll, high-DPI, hỗ trợ cảm ứng cho quầy bán hàng. Không hard-code màu/cỡ chữ trong màn hình nghiệp vụ: dùng design token + `ThemeManager` (tự vẽ, có đổi bảng màu lúc chạy). Không đưa SQL vào View/ViewModel.

## Quy trình làm việc

1. Trước khi implement phải tìm hiểu tài liệu/code liên quan. Tìm vài chuỗi, đọc vài file: tự dùng `Grep`/`Read`. Chỉ gọi subagent `researcher` (Haiku) khi phải đọc nhiều file mà chỉ cần kết luận ngắn.
2. Logic tiền/giá/kho/công nợ: không dựa vào tóm tắt của subagent, tự đọc đoạn nguồn được trích.
3. Chỉ code sau khi đã tìm hiểu xong.
