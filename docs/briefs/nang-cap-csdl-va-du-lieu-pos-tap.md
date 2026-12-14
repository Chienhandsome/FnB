# nang-cap-csdl-va-du-lieu-pos-tap — thêm 6 cột khi mở CSDL

Spec: `docs/specs/nang-cap-csdl-va-du-lieu-pos-tap.md` (ĐÃ DUYỆT 14/12). Patch `nang-cap-csdl.patch`, base `64d0144`. Chưa commit.

## Đã làm
- Chiến "go" 14/12: sửa quy ước ở `CLAUDE.md`, `.claude/skills/kazuko-patch/SKILL.md`, `docs/workflow-agy.md` §8 (trừ 6 cột của §2).
- `Kazuko_FnB.Data/MainDbUpgrade.cs`: kiểm `RDB$RELATION_FIELDS`, thiếu thì `ALTER TABLE ... ADD` (NULL, không default), mỗi cột một giao dịch. Charset/collation theo cột `NAME` (MST, CCCD) hoặc `ID` (TDONHANGGOCID, cùng độ dài). Cờ `HasSupplierTaxCode`, `HasEmployeeIdCard`, `HasReturnSourceLink` cho các spec sau. Lỗi quyền ALTER: trả câu báo, app vẫn chạy.
- `Kazuko_FnB.UI/MainDbUpgradeStep.cs` + `Program.cs`: sau đăng nhập (cả tự đăng nhập), trước MainForm. Thiếu cột thì hỏi "CSDL này sẽ được nâng cấp để dùng với phần mềm mới. Sao lưu trước?"; Có → hộp Sao lưu sẵn có; rồi nâng cấp.

## Đã kiểm
- Build 0 lỗi, Test-Rules ĐẠT.
- Bản chép `POS TAP/Database/DATA.FDB` (scratchpad): lần 1 thêm 6 cột, lần 2 không thêm; kiểu: VARCHAR(20) UTF8, DATE, SMALLINT, DATE, VARCHAR(36) UTF8.

## Chưa kiểm
- §3 app gốc mở bản đã nâng cấp: xem dòng dưới (cập nhật sau khi mở app gốc).
- §1 mục 1 (bấm các màn chính trên bản chép DATA.FDB gốc và DEMO.FDB): chưa làm.
- Chế độ máy chủ không có quyền ALTER: chưa thử.