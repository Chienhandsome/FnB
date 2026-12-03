# Spec: Phiếu kiểm kê, Nhập từ excel

- Trạng thái: **ĐÃ DUYỆT** (Claude tự duyệt 04/12/2026, chế độ vắng mặt theo yêu cầu của Chiến đêm 03/12)

Quyết định của Chiến 03/12: chỉ làm "Nhập từ excel"; "Nhập từ máy kiểm kho" giữ chưa hỗ trợ.

## Đối chiếu app gốc (`POS_TAP_SRC_EXPORT/SFORM/Phiếu kiểm kê__93d9d7d4/code.cs`, dòng 342-510)

- Cột gán: "Mã hàng" nếu `SuDungMaHang`, ngược lại "Tên hàng"; "ĐVT" nếu `SuDung2DonViTinh`; "Số lượng thực tế".
- Bắt buộc chọn cột mã/tên và "Số lượng thực tế": `Mời bạn chọn cột '...'`.
- Dòng trống mã/tên: bỏ qua.
- Lỗi: `Mã hàng 'x' không tồn tại trong hệ thống`; `Đơn vị tính 'x' ở mặt hàng 'y' không tồn tại trong hệ thống`; `Mặt hàng 'y' không có đơn vị tính 'x'`.
- ĐVT bỏ trống: đơn vị cơ sở (quy đổi 1). ĐVT chẵn: quy đổi của mặt hàng.
- Có bất kỳ lỗi nào: hiện toàn bộ lỗi và hủy cả lần nhập.
- Mỗi dòng Excel thêm một dòng mới (không gộp), tồn hệ thống = tồn hiện tại của mặt hàng ở kho đang chọn, không tính chính phiếu đang sửa; số thực tế đã quy đổi = số × quy đổi; tính lại chênh lệch.
- Chỉ đổ vào lưới; CSDL chỉ ghi khi bấm Lưu.

## Làm

1. Nút "Nhập từ excel" trên hàng nút dòng của `StockTakeEditDialog`; tắt khi phiếu chỉ đọc. Chưa chọn kho thì cảnh báo `StockTakeConstants.WarehouseRequired` như thêm dòng tay.
2. Hộp chọn tệp xls/xlsx và gán cột, dựng theo kiểu `QuoteExcelImportDialog`, đọc tệp bằng cùng bộ đọc đang có (`QuoteExcelReader`). Tự gán cột theo tên tiêu đề.
3. Phần kiểm và dựng dòng nằm ở `Services` (hàm thuần, nhận bảng dữ liệu + danh sách mặt hàng + đơn vị + hàm lấy tồn), dùng lại `StockTakeRules` để tính chênh lệch; số dùng `decimal`.
4. Các điểm gốc không nói, chọn hướng an toàn (TẠM): ô "Số lượng thực tế" trống hoặc không phải số, hoặc số âm, tính là lỗi của dòng đó (hủy cả lần nhập); lượng quá 2 số lẻ làm tròn như ô nhập tay trên lưới.
5. "Nhập từ máy kiểm kho" không đổi.

## Nghiệm thu

- B1: nhập theo mã và theo tên (hai trạng thái `SuDungMaHang`), có và không có cột ĐVT: đúng số dòng, đơn vị, số quy đổi, tồn hệ thống, chênh lệch.
- B2: hai dòng cùng mặt hàng thành hai dòng trên lưới.
- B3: một dòng lỗi (mã lạ, đơn vị lạ, đơn vị không thuộc mặt hàng, số sai): không thêm dòng nào, thông báo liệt kê đủ các lỗi.
- B4: trước khi bấm Lưu, CSDL không đổi; sau Lưu, chi tiết phiếu khớp lưới.
- B5: phiếu chỉ đọc bấm không làm gì; chưa chọn kho thì cảnh báo.
