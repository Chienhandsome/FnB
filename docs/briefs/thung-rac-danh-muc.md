# Thùng rác danh mục

Spec: `docs/specs/thung-rac-danh-muc.md` (đã duyệt 15/12, bằng chứng app gốc §6).

## Đã làm (15/12, Claude)
- Nền chung: `Data/RecycleBin.cs` (STATUS 30 ↔ -30, ghi USERMODIFIEDID/TIMEMODIFIED), `Domain/RecycleText.cs` (chữ hỏi đúng gốc), `UI/CatalogView.Trash.cs` (nút "Thùng rác" cuối cây, `SupportsTreeTrash`, Shift+Delete, menu Khôi phục / Xóa vĩnh viễn).
- Mẫu Khách hàng: `CustomerRepository.Recycle.cs` (đưa vào thùng rác, khôi phục chặn trùng tên/mã), `CatalogView.Customer.Trash.cs`; kiểm trùng bỏ qua bản STATUS -30.
- Xóa vĩnh viễn: tạm chỉ quản trị; vẫn kiểm tham chiếu như cũ.
- Chiến thử tay đạt 15/12.

- Nhóm 1 (agy 1 vòng, commit 87dfb9d): Mặt hàng, Phòng/bàn theo mẫu Khách hàng; kiểm trùng mã/mã vạch/tên bỏ qua bản -30 (DB không có unique index ngoài ID). Build đạt, chưa thử tay.
- ĐVT (Claude, patch `danh-muc-don-vi-tinh.patch`, chưa commit): hộp `RecycleBinDialog` dùng chung cho danh mục mở từ combo.

- Nhóm 2 (agy 1 vòng + fix(claude), commit 2403010): Nhân viên (đảo `bo-thung-rac-nhan-vien.md`), NCC, Kho, Cửa hàng, Ca, Lý do thu chi, TK ngân hàng; nút cuối cây (Chiến chốt 15/12). Cây Nhân viên chỉ "Tất cả" + "Thùng rác" vì pane thư mục đang ẩn. Chặn đưa kho/cửa hàng cuối cùng và lý do hệ thống vào thùng rác; kho/cửa hàng mặc định bị đưa vào thì bỏ mặc định. Nút Xóa trong hộp sửa MH/bàn đưa vào thùng rác. Build đạt, chưa thử tay.

## Còn lại
- Nhóm 3 (`RecycleBinDialog`): Mục đích, Phương thức đặt, Tỉnh thành, Loại phòng…
- `VoucherListView.Tree.cs:85` (cây lý do ở danh sách phiếu) vẫn xóa hẳn lý do thu chi. Lưu vết khi đưa vào thùng rác đang ghi kiểu "xóa" ở mọi danh mục.
- `ProductQuickAddRepository.cs:45`, `SqlReportB7Sql.cs`, `ServicePrintRepository.cs:358` đọc DMATHANG không lọc STATUS (agy ghi chú).

## Chưa kiểm
- Quyền xóa vĩnh viễn của user không phải admin ở app gốc.
- Selftest chưa chạy sau thay đổi.
