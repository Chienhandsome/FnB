# Màn hình phụ và cây giá trên POS cảm ứng

- Trạng thái: **ĐÃ DUYỆT** (Chiến bảo "làm luôn" phần POS còn thiếu, 11/12/2026)

## Bối cảnh
Bản desktop đã có màn hình phụ và cây hiển thị giá ([spec](../man-hinh-phu/index.md)). Chế độ `--cam-ung` chưa nối:
không mở cửa sổ màn 2, không đẩy hóa đơn, không gửi cây giá.

## Làm
Quy tắc giữ nguyên spec man-hinh-phu ([nghiep-vu.md](../man-hinh-phu/nghiep-vu.md)), dùng lại đúng code desktop:

1. **Mở/đóng:** sau khi đăng nhập cảm ứng, khởi động `CustomerDisplayScreenManager` như `MainForm` (cùng cờ
   `CoManHinhPhu`, cùng điều kiện từ 2 màn hình). Cửa sổ màn 2 giữ nguyên khi chuyển giữa menu, sơ đồ bàn, gọi món.
   Đăng xuất hoặc thoát thì đóng và dừng luồng cây giá.
2. **Gọi món:** thêm món, đổi tổng bill (sửa số lượng, xóa, giảm giá) gửi cây giá như `ServiceOrderView`.
   Không đẩy hóa đơn lên màn hình phụ lúc này.
3. **Thanh toán:** hộp thanh toán cảm ứng gắn `CustomerDisplayPaymentBinder` như `PaymentDialog`: mở thì đẩy hóa
   đơn; đổi tiền chuyển khoản hoặc tài khoản thì cập nhật VietQR; thu xong hiện Cảm ơn; đóng không thu thì về Chờ.
4. Một binder dùng chung cho hai hộp thanh toán (tách giao diện nhỏ cho nguồn trạng thái), không viết bản sao.
   Lỗi màn hình phụ hoặc cây giá không được chặn bán hàng.

## Không làm
Máy chủ web cho màn hình phụ trong chế độ cảm ứng; đổi giao diện cửa sổ màn 2; đổi cấu hình.

## Nghiệm thu
1. Mở hộp thanh toán cảm ứng: hub có đúng hóa đơn (món, tiền hàng, giảm giá, tổng phải trả).
2. Chuyển khoản có tài khoản đã cấu hình VietQR: có VietQR đúng số tiền; bỏ chuyển khoản thì mất.
3. Đóng không thu: hub về Chờ. Thu xong: hub ở trạng thái Cảm ơn với số đã trả.
4. Tắt `CoManHinhPhu` hoặc chỉ 1 màn hình: không mở cửa sổ, bán hàng bình thường.
5. Thêm, sửa, xóa món ở màn cảm ứng: cây giá nhận đúng như desktop (kiểm bằng lớp giả, không mở cổng COM thật).
6. Desktop không đổi hành vi. Build sạch, `Test-Rules.ps1` đạt, file mới không quá 500 dòng.
7. Selftest: viết ca mới, chỉ chạy khi Chiến đồng ý.
