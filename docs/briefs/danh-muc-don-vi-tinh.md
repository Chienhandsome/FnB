# Danh mục đơn vị tính

Spec: `docs/specs/danh-muc-don-vi-tinh.md` (đã duyệt, bằng chứng app gốc 15/12).

## Đã làm (15/12, Claude)
- Như gốc, không có menu riêng: ô ĐVT bán và ĐVT nhập trong hộp mặt hàng có Thêm / Tải / Danh mục (`CatalogLinks.Unit.cs`).
- `UnitCatalogView`: Thêm, Sửa, Xóa (đưa vào thùng rác), Tải lại, Thùng rác, combo "Giá trị mặc định" (lưu STABLEDESC.DEFAULTID); mặt hàng mới điền sẵn ĐVT mặc định.
- `UnitEditDialog`: Tên *, Ảnh (thư viện icon), Ghi chú; chặn trùng tên với câu báo của gốc.
- `RecycleBinDialog` dùng chung cho danh mục mở từ combo: Khôi phục (chặn trùng tên), Xóa vĩnh viễn (chỉ quản trị, chặn khi còn mặt hàng/chứng từ dùng).
- `UnitRepository` (SQL), `UnitModels`, `AuditText.Unit`.

## Khác gốc
- Không làm thư mục và phân cách (danh sách phẳng); ghi ở `docs/khac-app-goc.md`.

## Chưa kiểm
- Chiến chưa thử tay; selftest không chạy.
- Mặt hàng có ĐVT đang nằm trong thùng rác: ô ĐVT khi mở sửa sẽ để trống.
- Chưa thử xóa vĩnh viễn ĐVT đang dùng ở app gốc.
