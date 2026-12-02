# Ghi chú dòng món (nút Ghi chú, F2)

- Trạng thái: **ĐÃ DUYỆT** (Chiến, 02/12/2026; màn quản lý danh mục ghi chú để sau)

Nguồn: SFORM "Đặt ghi chú" (`DatGhiChu`, code.cs) và `docs/deep/hoat-dong-ban-hang.md` dòng 418, 578.

## Hiện trạng
Nút **Ghi chú** trên thanh thao tác dòng của `ServiceOrderView` và `SalesManageView` (phím F2) mới mở `PromptDialog` một ô chữ. Chưa có cây ghi chú sẵn. Chưa có màn nào dùng bảng `DGHICHUPHACHE`. Ô nhãn nút chưa ghi "(F2)" như các nút khác.

## Việc làm
1. Hộp thoại mới `LineNoteDialog` (thay `PromptDialog` ở 2 chỗ gọi): tiêu đề "GHI CHÚ DÒNG", dòng phụ là tên món, ô nhập (tối đa 255 ký tự, nạp sẵn ghi chú hiện có, chọn hết khi mở), cây ghi chú bên dưới, nút OK / Hủy.
2. Cây đọc `DGHICHUPHACHE` (`STATUS = 30`, sắp theo `SORTORDER`, `NAME`; cha-con theo `PARENTID`). Bấm một nút: chữ của nút điền vào ô nhập (thay hẳn nội dung cũ). Bấm đúp một nút: điền rồi OK luôn. Bảng rỗng thì ẩn cây, hộp thoại chỉ còn ô nhập.
3. OK trả chuỗi đã Trim; rỗng nghĩa là xóa ghi chú. Hủy giữ nguyên. Logic lưu giữ nguyên (`ChangeLineNote` ở Dịch vụ, bộ nhớ ở Quản lý bán hàng).
4. Nhãn nút đổi thành "Ghi chú (F2)", mở rộng nút cho vừa chữ (theo `LabelColumnWidth` đo chữ).
5. Repository đọc cây nằm ở Data, không để SQL trong View. Theme theo token, nút theo style chung.

## Ngoài phạm vi (hỏi Chiến)
- Màn quản lý danh mục Ghi chú pha chế (thêm/sửa/xóa nút cây). Bản gốc desktop quản lý qua danh mục, bản TS chỉ admin thấy nút. Đề xuất: làm sau, dùng cơ chế danh mục dạng cây có sẵn nếu có.
- Máy tính bảng TS: bỏ (tablet làm sau).

## Tiêu chí nghiệm thu
- GC-1: cây nạp đúng số nút và thứ tự từ DB (cả bảng rỗng: không lỗi, ẩn cây).
- GC-2: bấm nút điền ô nhập; bấm đúp trả về chuỗi đó.
- GC-3: ô nhập giới hạn 255; OK với chuỗi rỗng xóa ghi chú; Hủy không đổi.
- GC-4: cả 2 màn lưu ghi chú đúng (Dịch vụ ghi DB, Quản lý bán hàng giữ trong bộ nhớ đến khi Thanh toán).
- GC-5: nhãn "Ghi chú (F2)" không bị cắt ở 1366x768; F2 vẫn mở hộp thoại.
- GC-6: selftest không bị chặn bởi hộp thoại (selftest gọi trực tiếp, không mở modal).
