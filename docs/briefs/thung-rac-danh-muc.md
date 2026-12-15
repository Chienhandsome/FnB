# Thùng rác danh mục

Spec: `docs/specs/thung-rac-danh-muc.md` (đã duyệt 15/12, bằng chứng app gốc §6).

## Đã làm (15/12, Claude)
- Nền chung: `Data/RecycleBin.cs` (STATUS 30 ↔ -30, ghi USERMODIFIEDID/TIMEMODIFIED), `Domain/RecycleText.cs` (chữ hỏi đúng gốc), `UI/CatalogView.Trash.cs` (nút "Thùng rác" cuối cây, `SupportsTreeTrash`, Shift+Delete, menu Khôi phục / Xóa vĩnh viễn).
- Mẫu Khách hàng: `CustomerRepository.Recycle.cs` (đưa vào thùng rác, khôi phục chặn trùng tên/mã), `CatalogView.Customer.Trash.cs`; kiểm trùng bỏ qua bản STATUS -30.
- Xóa vĩnh viễn: tạm chỉ quản trị; vẫn kiểm tham chiếu như cũ.
- Chiến thử tay đạt 15/12.

## Còn lại (giao agy theo nhóm)
- Danh mục có cây: Mặt hàng, Nhân viên (đảo `bo-thung-rac-nhan-vien.md`), Nhà cung cấp, Phòng/bàn…
- Danh mục hộp nhỏ (Kho, Lý do thu chi, ĐVT, Mục đích…): hộp "Thùng rác" riêng (Khôi phục / Xem chi tiết / Xóa vĩnh viễn / Thuộc tính / Thoát).

## Chưa kiểm
- Quyền xóa vĩnh viễn của user không phải admin ở app gốc.
- Selftest chưa chạy sau thay đổi.
