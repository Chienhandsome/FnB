# Thùng rác danh mục

Spec: `docs/specs/thung-rac-danh-muc.md` (đã duyệt 15/12, bằng chứng app gốc §6).

## Đã làm (15/12, Claude)
- Nền chung: `Data/RecycleBin.cs` (STATUS 30 ↔ -30, ghi USERMODIFIEDID/TIMEMODIFIED), `Domain/RecycleText.cs` (chữ hỏi đúng gốc), `UI/CatalogView.Trash.cs` (nút "Thùng rác" cuối cây, `SupportsTreeTrash`, Shift+Delete, menu Khôi phục / Xóa vĩnh viễn).
- Mẫu Khách hàng: `CustomerRepository.Recycle.cs` (đưa vào thùng rác, khôi phục chặn trùng tên/mã), `CatalogView.Customer.Trash.cs`; kiểm trùng bỏ qua bản STATUS -30.
- Xóa vĩnh viễn: tạm chỉ quản trị; vẫn kiểm tham chiếu như cũ.
- Chiến thử tay đạt 15/12.

- Nhóm 1 (agy 1 vòng, commit 87dfb9d): Mặt hàng, Phòng/bàn theo mẫu Khách hàng; kiểm trùng mã/mã vạch/tên bỏ qua bản -30 (DB không có unique index ngoài ID). Build đạt, chưa thử tay.
- ĐVT (Claude, patch `danh-muc-don-vi-tinh.patch`, chưa commit): hộp `RecycleBinDialog` dùng chung cho danh mục mở từ combo.

## Còn lại
- Nhóm 2 (nút cuối cây, Chiến chốt cho đồng bộ): Nhân viên (đảo `bo-thung-rac-nhan-vien.md`), Nhà cung cấp, Kho, Cửa hàng, Ca, Lý do thu chi, TK ngân hàng…
- Nhóm 3 (`RecycleBinDialog`): Mục đích, Phương thức đặt, Tỉnh thành, Loại phòng…
- Nút Xóa trong `ProductEditDialog`/`RoomEditDialog` vẫn xóa hẳn; `ProductQuickAddRepository.cs:45`, `SqlReportB7Sql.cs`, `ServicePrintRepository.cs:358` đọc DMATHANG không lọc STATUS (agy ghi chú).

## Chưa kiểm
- Quyền xóa vĩnh viễn của user không phải admin ở app gốc.
- Selftest chưa chạy sau thay đổi.
