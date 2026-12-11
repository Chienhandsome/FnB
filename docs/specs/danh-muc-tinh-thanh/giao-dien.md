# Giao diện

Dùng theme và control sẵn có, không hard-code màu, cỡ chữ.

## Ô Tỉnh thành (dialog Khách hàng)

- `LookupCombo` + `LookupCatalogLink` như các combo khác: **Thêm** mở dialog thêm, lưu xong tự chọn; **Tải** nạp lại; **Danh mục** mở màn danh mục, đóng thì nạp lại và giữ mục đang chọn.
- Danh sách phẳng theo `SORTORDER` (thứ tự thêm).

## Màn danh mục (mở trong `CatalogHostDialog`)

- Tiêu đề "DANH MỤC TỈNH THÀNH".
- Thanh nút: **Thêm**, **Sửa**, **Xóa**, **Tải lại**.
- Dòng "Giá trị mặc định": combo chọn tỉnh (Q3).
- Lưới (Tên tỉnh thành, Ghi chú) chiếm phần còn lại.
- Phím: Insert thêm, F4 sửa, Del xóa, F5 tải lại. Bấm đúp mở sửa. Menu chuột phải cùng các lệnh.
- Dòng nút đủ lớn để bấm cảm ứng.

## Dialog thêm/sửa

- Tiêu đề "TỈNH THÀNH - THÊM MỚI" / "TỈNH THÀNH - SỬA".
- Trường: **Tên tỉnh thành ***, **Ghi chú**.
- Nút **Lưu**, **Thoát**; Enter lưu, Esc thoát.
