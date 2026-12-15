# Spec: Thùng rác cho nhóm và khu vực (thùng rác nhóm 6)

- Trạng thái: **ĐÃ DUYỆT** (Chiến 15/12 "Làm nhóm 6", đảo chốt sáng 15/12 "nhóm và khu vực không có thùng rác").
- Liên quan: `docs/specs/thung-rac-danh-muc.md` (luật chung), brief `docs/briefs/thung-rac-danh-muc.md`.

## 1. App gốc (Claude xem 15/12, Danh mục bàn khu vực)
- Chuột phải trên cây nhóm có mục **"Thùng rác"** (sau "Đổi tên"), bật cả khi đang chọn nút Thùng rác cuối cây.
- Bấm mở hộp "Thùng rác", dòng mô tả "Dữ liệu Khu vực bị xóa hoặc không dùng tới.", nút Khôi phục / Xem chi tiết / Xóa vĩnh viễn / Thuộc tính, nút Thoát. Hộp do engine dùng chung vẽ nên mọi cây nhóm đều có.

## 2. Phạm vi (7 bảng nhóm)
| Màn | Bảng | Repository |
|---|---|---|
| Danh mục mặt hàng (+ cây nhóm ở menu chọn món SDDV) | DNHOMMATHANG | ProductGroupRepository |
| Danh mục bàn khu vực | DKHUVUC | AreaRepository(.Write) |
| Khách hàng | DNHOMKHACHHANG | CustomerGroupRepository |
| Nhà cung cấp | DNHOMNHACUNGCAP | SupplierGroupRepository |
| Voucher | DNHOMVOUCHER | GiftVoucherGroupRepository |
| Thẻ trả trước | DNHOMTHETRATRUOC | PrepaidCardGroupRepository |
| Mật khẩu wifi | DNHOMWIFI | WifiGroupRepository |
Không làm: thư mục nhân viên (giữ ẩn, Chiến 15/12), phương thức đặt (đã có ở nhóm 5).

## 3. Luật
- **Xóa nhóm** (menu cây "Xóa", nút Xóa thanh cây, phím Delete trên cây, cây nhóm ở menu chọn món SDDV): hỏi `RecycleText.MoveConfirm(1)` → `RecycleBin.MoveIn` (STATUS = -30). **Vẫn chặn như hiện nay** khi còn mục đang dùng (STATUS = 30) trong nhóm hoặc còn nhóm con đang dùng, cùng câu chặn cũ. Không "xóa kèm con".
- **Shift+Delete trên cây**: xóa vĩnh viễn = hàm Delete hiện có (giữ mọi luật chặn), **chỉ quản trị** (`RecycleText.PermanentDeleteAdminOnly`).
- **Menu cây thêm mục "Thùng rác"** ngay sau "Đổi tên" (hoặc sau "Xóa" nếu "Đổi tên" đứng trước): bật khi có quyền Xóa của màn; mở `RecycleBinDialog` (catalogName: "Nhóm mặt hàng", "Khu vực", "Nhóm khách hàng", "Nhóm nhà cung cấp", "Nhóm voucher", "Nhóm thẻ trả trước", "Nhóm wifi") liệt kê nhóm STATUS = -30; Khôi phục / Xóa vĩnh viễn (chỉ quản trị) như các hộp thùng rác khác. Đóng hộp mà có thay đổi thì nạp lại cây.
- **Khôi phục**: áp đủ luật chặn của Save (tên rỗng, trùng tên/mã với nhóm đang dùng → `RecycleText.RestoreDuplicate(...)`). Cha đã xóa/đang trong thùng rác thì về gốc cây (PARENTID/PARENTDIR rỗng) như `BookingMethodRepository.Restore`; cha còn thì giữ và tính lại PARENTDIR.
- **Lọc**: mọi chỗ nạp nhóm để chọn/hiện (cây, combo nhóm trong hộp sửa mặt hàng/khách/NCC/voucher/thẻ/wifi, combo khu vực ở hộp bàn và màn bán hàng, Thêm nhanh bàn, lọc báo cáo) chỉ lấy STATUS = 30; rà và sửa chỗ nào còn đọc toàn bảng. Kiểm trùng tên khi Save chỉ so với STATUS = 30.
- **Lưu vết**: chuyển vào thùng rác ghi "Chuyển <nhóm mặt hàng|khu vực|nhóm khách hàng|...> vào thùng rác: <tên>" (thêm hàm *RecycledEntries vào `AuditText.Recycle.cs`); xóa vĩnh viễn giữ *DeletedEntries.
- Không đổi cấu trúc DB. Không đổi bán hàng/tiền/kho.

## 4. Nghiệm thu
- [ ] Mỗi cây trong 7 màn: chuột phải có "Thùng rác", mở hộp đúng tên; xóa nhóm trống → -30, mất khỏi cây, có trong hộp; khôi phục về 30.
- [ ] Nhóm còn mục/nhóm con đang dùng: chuyển thùng rác bị chặn, STATUS giữ 30.
- [ ] Shift+Delete người không phải quản trị bị chặn; quản trị xóa hẳn.
- [ ] Khôi phục trùng tên với nhóm đang dùng bị chặn; cha trong thùng rác → con về gốc.
- [ ] Khu vực -30 không còn ở combo khu vực hộp bàn, sơ đồ bàn SDDV, Thêm nhanh bàn.
