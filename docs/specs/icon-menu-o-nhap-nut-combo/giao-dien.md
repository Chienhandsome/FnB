# Giao diện

## 1. Icon menu chuột phải
- Sửa tại `Controls/ThemedContextMenu.cs`: bật lề icon; lúc menu mở thì gán chỗ giữ ảnh cho mọi mục, kể cả menu con và mục thêm sau bằng `new ToolStripMenuItem`. Không sửa từng màn.
- Bảng "nhãn → icon" riêng cho menu chuột phải (file mới `Shell/ContextMenuIcons.cs`), không dùng chung luật của menu chính.
- Nhãn khớp chính (các nhãn khác theo nghĩa gần nhất):

| Nhãn | Icon |
|---|---|
| Thêm…, Tạo… | `plus` |
| Chỉnh sửa, Sửa, Đổi tên | `view_details` |
| Xóa, Hủy…, Chuyển thùng rác | `delete_row`; riêng thùng rác `empty_trash` |
| Làm mới, Tải lại | `refresh` |
| Sao chép… | `document` |
| Xuất Excel / Nhập Excel | `export` / `import` |
| In… | `print` |
| Sắp xếp, Lọc, Tìm kiếm | đổi từ SVG `alphabetical_sorting_az`, `filled_filter`, `search` |
| Cột hiển thị, Khôi phục, Mở rộng, Thu gọn | đổi từ SVG `add_column`, `undo`, `expand`, `collapse` |
| Thuộc tính | `info` |

- Mục không khớp bảng: dùng ô glyph mặc định của bộ vẽ menu (không để trống).
- Mục đang tích chọn ("Số ngày xem", khoảng ngày) vẫn phải thấy dấu chọn.
- Icon mới: PNG 96px trong `Assets/icons/` (project đã chép `*.png`).

## 2. Ô nhập trên lưới (mọi lưới)
- Sửa tại `Controls/GridInputStyle.cs`: ô sửa được (theo `IsEditableCell` hiện có) vẽ **khung textfield** nằm trong ô: nền trắng (`GridEditingFill`), viền theo `ThemeTokens`, bo góc như ô nhập của hộp thoại. Ô đang gõ giữ viền nhấn 2px.
- Áp cả ô trống và hàng đang chọn (trong khung vẫn chữ màu thường).
- Ô chọn danh sách (combo): cùng khung, có mũi tên. Ô tích, nút, ảnh: giữ nguyên.
- Ô chỉ đọc, lưới chỉ xem: không có khung.
- Ô màn đã tự tô màu: giữ màu đó làm nền trong khung.
- Không đổi chiều cao hàng, độ rộng cột, cách vào chế độ sửa.

Lưới có ô nhập (khảo sát 16/12): Tồn kho ban đầu, Công nợ ban đầu, In mã vạch, hộp Khu vực (giá mặc định), Bàn (bảng giá), Đặt phòng, Báo giá, Phiếu nhập mua, Phiếu xuất/chuyển kho, Kiểm kê, Khuyến mại, Mặt hàng (định lượng), Thu nợ khách, Trả nợ NCC, Chi lương, Trả món, Đơn AppFood, Gán máy in theo khu vực, Ghép cột Excel, Tài khoản VietQR, Playlist TV.

## 3. Hộp Thêm nhanh bàn
- Bỏ lưới trong `Dialogs/QuickAddRoomDialog.cs`. Một hàng tiêu đề cố định: Khu vực, Bàn từ số, Bàn đến số, Bắt đầu bằng, Dữ liệu mẫu.
- Mỗi khu vực một hàng, 3 ô nhập là `InputBox` thật; "Dữ liệu mẫu" là chữ, cập nhật khi gõ.
- Nhiều khu vực: chỉ phần hàng cuộn; "Chiều dài vùng số" và nút ở đáy luôn thấy.
- Tab đi theo hàng: từ số → đến số → bắt đầu bằng → hàng sau. Ô cao đủ chạm, co theo DPI.
- Giữ nguyên luật kiểm, thông báo, ghi trong một transaction; lỗi ở hàng nào thì đưa con trỏ vào ô đó và cuộn tới.

## 4. Thanh chân combobox
- Thứ tự: **Thêm · Sửa · Tải · Danh mục**, bốn nút bằng nhau, cao ≥ 36px (96 DPI).
- Màu (`Tag`) và icon: Thêm `add`/`plus`; Sửa `edit`/`view_details`; Tải màu trung tính/`refresh`; Danh mục màu chủ đạo/`todo_list`. Theo đúng cách của thanh nút Danh mục mặt hàng.
- Popup rộng tối thiểu 400px (96 DPI), không tràn màn hình; chữ trên nút không bị cắt ở 100% và 125%.
- Đổi bảng màu lúc chạy thì popup đúng màu. Không hard-code màu, cỡ chữ.
