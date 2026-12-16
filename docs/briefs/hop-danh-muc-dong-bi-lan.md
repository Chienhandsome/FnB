# Brief: đóng hộp danh mục thì app lặn xuống dưới

Chiến báo trong chat 16/12.

## Lỗi (tái hiện được)
- Hộp lớn (`CatalogHostDialog`) đã mở rồi đóng một hộp con bên trong; đóng hộp lớn thì app khác nhảy lên trên.
- Mở rồi đóng thẳng, không có hộp con: không bị.
- Lúc hộp ẩn, cửa sổ chính đã mở khóa; chưa rõ vì sao Windows chọn app khác.

## Đã sửa (chưa commit)
- `Dialogs/ThemedDialog.Chrome.cs`: `OnVisibleChanged`, hộp ẩn thì `Owner.Activate()`. Áp cho mọi `ThemedDialog`.

## Kiểm
- Build đạt; Test-Rules ĐẠT.
- Chương trình thử tạm (đã xóa) nạp app thật: 3 ca lỗi (catalog>Form, catalog>ThemedDialog, hộp lớn>Form) trước hỏng, sau đạt;
  danh mục TK ngân hàng mở hộp Thêm mới rồi đóng: cửa sổ chính ở trên cùng.

## Chưa kiểm
- Chưa bấm tay; chưa thử hộp chạm (Form không phải `ThemedDialog`), chưa thử nhiều màn hình.
- Không chạy selftest.
