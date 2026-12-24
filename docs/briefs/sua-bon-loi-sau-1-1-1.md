# Brief: Sửa bốn lỗi sau bản cài 1.1.1

Base `3b18068`, 24/12/2026. Claude viết, trên nhánh `claude/sua-ban-cai-kivaro-5fc0da`. Đã commit trên nhánh, chưa đưa vào main; số phiên bản giữ nguyên 1.1.1.

## Đã làm
- **In tạm tính lỗi vẫn tính là đã in:** vẫn ghi số lần trước khi in (như app gốc, để không có giấy nào ra mà không tính), nhưng chắc chắn không ra giấy thì trả lại số lần và giờ in cũ, ghi lưu vết "không ra giấy, không tính lần N". Trả lại khi: không có máy in, máy in sai, mẫu in hỏng, người dùng hủy chọn mẫu. Vẫn tính khi: đứt giữa chừng, đã hiện bản xem trước, liên 1 ra mà liên 2 hỏng. Hai nơi gọi: `ServiceOrderView.Print.cs`, `TouchPaymentDialog.Actions.cs`; điện thoại không có in tạm tính.
- **12,500 thành 13,000:** không phải lỗi, không sửa. `LamTronTien` = 1000 trong `TEMPLATE.FDB` và CSDL thử, công thức như app gốc, Chiến chốt Q1 ngày 23/11 (`docs/specs/su-dung-dich-vu.md`). Màn gọi món, màn thanh toán, dữ liệu in và số lưu đều là 13,000.
- **Trình cài, trình gỡ:** toàn bộ chữ nằm trong `installer/Vietnamese.isl`. Lời nhắc app đang chạy chỉ nhắc nút OK vì chữ nút theo ngôn ngữ Windows.
- **Màu cảm ứng:** đóng/hủy bỏ/thoát/Không dùng xám; đỏ chỉ ở xóa, hủy hóa đơn, xóa dữ liệu, số kho âm. Nền và viền trang báo cáo theo bảng màu.

## Đã kiểm
- Build Debug; `Test-Rules.ps1` ĐẠT.
- Chương trình thử trên bản chép CSDL: 7 ca in tạm tính (cảm ứng và desktop) đều đúng.
- Chụp 22 màn cảm ứng và màn báo cáo ở Kivaro, Tím Oải Hương.
- Bộ cài thật biên dịch được. Bản cài thử (mã khác, cùng tệp chữ) chạy hết cài, thoát, gỡ, báo app đang chạy: chữ đều tiếng Việt.

## Chưa kiểm
- Máy in thật: rút giấy, tắt máy in giữa chừng (Windows nhận lệnh in thì app coi là đã in).
- Hộp nhỏ cảm ứng ngoài 22 màn trên: chỉ sửa màu, chưa chụp. Màn báo cáo ở 125%/150%.
- Selftest (chưa xin chạy); bản Release đã làm rối; bộ cài mới trên Windows tiếng Việt.
