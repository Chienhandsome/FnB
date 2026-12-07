# Brief: dialog sửa lưu xong, màn gốc làm mới ngay

Lỗi (Chiến báo 07/12): bấm "Lưu"/"Lưu & Mới" (dialog vẫn mở) thì màn gốc không đổi; ở một số màn, đóng bằng Thoát cũng không đổi
(màn gốc viết `if (ShowDialog != OK) return; Reload();` nên Thoát = Cancel không bao giờ làm mới).
Spec: `docs/specs/dialog-luu-lam-moi-man-goc.md` (đã duyệt, loại nhẹ).

## Cách sửa
`ThemedDialog.Saved` + `RaiseSaved()`; mỗi dialog gọi `RaiseSaved()` một lần sau khi ghi DB thành công; nơi mở đăng ký `dlg.Saved += làm mới`,
sau `ShowDialog` chỉ làm mới thêm khi `Deleted`. Nhiều chỗ mở cùng dialog thì gom hàm `Show<Tên>Dialog`.

## Commit trên `main`
- `027c3fc` mẫu Mặt hàng, Nhóm mặt hàng, double-click nhóm ở cây mở dialog sửa (Mặt hàng, Khu vực) — Claude làm tay.
- `96604fc` đợt 1: 23 dialog danh mục (agy, 49 file) — Khách hàng/NCC/Nhân viên/Voucher/Thẻ/Wifi/Kho/Cửa hàng/Ca/Thưởng phạt/Sửa chữa/KM/Khu vực/Phòng/NH/Lý do thu chi/User.
- `9007830` đợt 2: Nhập hàng, Báo giá, Phiếu kho, Kiểm kho, Đặt phòng, Điểm tích lũy, Phiếu thu (+ chỗ mở ở Nợ, Voucher, Tạm ứng, Lương, Thẻ) (agy, 23 file).
- `63f82bc` (Chiến) `tools/agy`: thêm `-SkipSelfTest` cho New-AgyFeature và Test-AgyBuild.

## Chưa kiểm
- Build Debug đạt (0 lỗi, không cảnh báo mới) cả hai đợt; **chưa chạy selftest** (Chiến chỉ chạy khi bảo), **chưa bấm thử trong app**.
- Chiến bấm thử: sửa → Lưu → màn gốc đổi ngay; Lưu & Mới; Lưu rồi Thoát; Xóa; Trước/Sau. Ưu tiên phiếu (Nhập hàng, Phiếu kho, Phiếu thu, Đặt phòng từ lịch và danh sách).
- Bỏ qua có chủ ý: `BookingMethodEditDialog`, `GroupEditDialog` (chỉ Lưu rồi đóng, màn gốc đã làm mới khi OK); `CustomerDebtCollectDialog`, `EmployeeTrashDialog` ngoài phạm vi.
- `PhieuThuDialog` có 7 điểm ghi (chế độ thường, cọc, tạm ứng, thẻ, lương, và 2 nhánh Lưu & In); mỗi nhánh đúng một `RaiseSaved()`, đã đọc để chắc không bắn đôi.

## Lưu ý quy trình
- Scope check của agy từng chặn vì `POS TAP\Database\DATA.fdb` đổi (Chiến mở app gốc lúc agy chạy): đóng app gốc khi agy chạy, hoặc báo trước.
- Prompt còn `<CLAUDE GHI...>` thì `Invoke-Agy` từ chối: điền và Read file trước khi Edit.
