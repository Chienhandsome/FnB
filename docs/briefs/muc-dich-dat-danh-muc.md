# Brief: Thêm/Tải/Danh mục cho ô "Mục đích" (Đặt hàng)

Yêu cầu: [yeu-cau-14-12-toi.md](../work/yeu-cau-14-12-toi.md).

## Đã làm (Claude, chưa commit)
- Patch `D:\fnb-claude\patches\muc-dich-dat-danh-muc.patch` (base `f124920`, 12 file, +543/−1).
- `BookingPurposeRepository` (DMUCDICHDAT): đọc, thêm, sửa, xóa cứng; tên bắt buộc, không trùng; chặn xóa khi `TDATHANG.DMUCDICHDATID` còn dùng. Không có giá trị mặc định.
- `BookingPurposeCatalogView` + `BookingPurposeEditDialog`; `CatalogLinks.BookingPurposes` (quyền Đặt hàng như Phương thức đặt); gắn vào ô Mục đích của hộp Đặt hàng.

## Kiểm
- Build đạt; Test-Rules `-Root wt3` ĐẠT.
- Bản chép CSDL: thêm "  Họp lớp  " lưu "Họp lớp"; "HOP LOP" bị chặn trùng; tên trống bị chặn; xóa được. Ảnh danh mục và hộp thêm.

## Còn lại / chưa kiểm
- Chưa kiểm chặn xóa khi phiếu đặt đang dùng (bản chép không có phiếu gắn mục đích).
- Chưa bấm tay popup ở hộp Đặt hàng.
