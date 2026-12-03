# Spec: quản lý ghi chú pha chế, nút chưa hỗ trợ, menu chuột phải tab dưới

- Trạng thái: **ĐÃ DUYỆT** (Claude tự duyệt 04/12/2026, chế độ vắng mặt theo yêu cầu của Chiến đêm 03/12)

## 1. Quản lý ghi chú pha chế (trong hộp ghi chú dòng)

Gốc: SFORM "Đặt ghi chú" có nhãn "Hoặc lựa chọn từ danh mục (nháy phải để thêm/xóa các ghi chú sẵn)", cây trên bảng `DGHICHUPHACHE`.

- `LineNoteDialog`: nhãn cây đổi như gốc khi người dùng được quản lý; menu chuột phải: Thêm mới (cùng cấp gốc), Thêm con, Đổi tên, Xóa, Refresh.
- Bảng rỗng: người được quản lý vẫn thấy cây (để thêm); người khác ẩn cây như hiện nay.
- Quyền (TẠM): chỉ admin được thêm/sửa/xóa.
- Ghi: theo đúng cách các danh mục dạng cây khác trong dự án đang ghi (sinh ID, `PARENTID`, `PARENTDIR`, `SORTORDER`, `ITEMTYPE`, `STATUS` 30, người và giờ tạo/sửa), SQL ở Data. Tên cắt khoảng trắng, không rỗng, giới hạn theo độ dài cột.
- Xóa: hỏi xác nhận; nút có con thì xóa cả nhánh sau khi nói rõ số mục; xóa kiểu mềm hay cứng làm giống danh mục dạng cây đang có trong dự án. Ghi chú đã lưu trên dòng bill là chữ, không bị ảnh hưởng.

## 2. Nút "chưa hỗ trợ" trong hộp Mặt hàng, Khu vực, Bàn

Đã mở app gốc: hộp mặt hàng gốc không có "In", Ctrl+P không làm gì, CSDL không có mẫu in cho các form này.

- Bỏ nút/mục "In (Ctrl+P)" chưa hỗ trợ ở `ProductEditDialog`, `AreaEditDialog`, `RoomEditDialog`. Phím Ctrl+P ở ba hộp không làm gì.
- Tab "Định lượng" của hộp mặt hàng: làm nút "Xuất excel" bằng `GridExcelExporter` trên lưới định lượng (đúng cột đang hiện; theo quyền xem giá như lưới).
- Công tắc bật/tắt của hộp Bàn (phần cứng IP, tính giờ): giữ chưa hỗ trợ.

## 3. Menu chuột phải lưới tab dưới (`DetailGridMenu`)

Đã bấm thật trên app gốc:

- "Tìm kiếm...": mã gốc không gắn việc gì, bấm không mở gì. Bản mới để mục này mờ (TẠM).
- "Thuộc tính": chỉ bật khi chuột phải trúng một ô. Mở hộp "Thuộc tính": biểu tượng thông tin, dòng "Thông tin <tên loại bản ghi> :" (ví dụ "Đơn hàng chi tiết"), "Khởi tạo: dd/MM/yyyy HH:mm tt", "Khởi tạo bởi: <tên người>", "Sửa đổi gần nhất: ...", "Sửa đổi bởi: ...", nút "Thoát". Giá trị rỗng thì để trống.
- Nút "Đối tượng tham chiếu" của gốc: chưa làm (TẠM), không hiện nút.
- Bảng và khóa bản ghi lấy theo từng tab (`TIMECREATED`, `USERCREATEDID`, `TIMEMODIFIED`, `USERMODIFIEDID`; tên người từ bảng người dùng). Tab mà dòng không tương ứng một bản ghi (số tổng hợp) hoặc bảng không có các cột đó: mục "Thuộc tính" mờ. Tên bảng chỉ lấy từ danh sách cố định trong mã, khóa truyền tham số. Chỉ đọc.
- Ba lưới đang gắn menu: `DetailTabsHost` (mọi tab) và hai lưới của `ItemSalesDetailDialog`.

## Nghiệm thu

- D1: admin thêm gốc, thêm con, đổi tên, xóa nhánh: CSDL đúng, cây nạp lại đúng thứ tự; người không phải admin không có menu.
- D2: ba hộp không còn mục "In"; không còn thông báo chưa hỗ trợ khi bấm Ctrl+P.
- D3: Xuất excel định lượng: tệp khớp lưới (số cột, số dòng, số lượng).
- D4: Thuộc tính trên ít nhất một tab mỗi loại bảng hiện đúng người và giờ của bản ghi trong CSDL; bấm vùng trống thì mục mờ.
