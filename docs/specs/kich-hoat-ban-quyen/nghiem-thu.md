# Nghiệm thu, kế hoạch, rủi ro

## Tiêu chí
1. Mã do tool cấp cho đúng máy thì kích hoạt được; tắt mở lại app vẫn giữ.
2. Sửa 1 ký tự trong mã, dùng mã máy khác, hoặc ký bằng khóa khác: bị từ chối, đúng câu báo.
3. Sửa hoặc chép `license.key` từ máy khác: app coi là chưa đăng ký, không lỗi sập.
4. Hết hạn (bật `KAZUKO_LICENSE_ENFORCE=1`): mọi mục "Chặn" bị chặn ở desktop, cảm ứng, điện thoại, AppFood; không dữ liệu nào bị ghi dở.
5. Cùng trạng thái đó: bàn đang mở thanh toán được; xem, in, sao lưu được.
6. Xóa riêng `install-date.txt` hoặc lùi giờ máy: số ngày còn lại không tăng.
7. Hai hộp và thanh trạng thái khớp nhau; đổi bảng màu, 150% DPI không bị cắt.
8. Không có khóa riêng trong repo; bộ cài không chứa tool cấp mã.
9. Build Debug và Release đạt, `Test-Rules.ps1` đạt, file `.cs` ≤ 500 dòng.

## Kế hoạch
1. Liệt kê đủ điểm tạo mới trong `Services` (cả đường đi thẳng từ UI xuống repository), đưa vào spec.
2. `Domain`/`Services`: mô hình mã, kiểm chữ ký, `LicenseGate`; `Infrastructure`: lưu file, ngày cài.
3. `tools/license/`: tool cấp mã. Chiến tự chạy `tao-khoa`, giữ khóa riêng và mật khẩu, sao lưu ít nhất 2 nơi.
4. Gắn chặn vào các điểm ở bước 1.
5. Giao diện desktop và cảm ứng.
6. Build, thử tay. Selftest cho kiểm mã và dùng thử: viết, chỉ chạy khi Chiến đồng ý.

## Rủi ro
- Sửa exe để bỏ kiểm tra hoặc thay khóa công khai vẫn được; obfuscate sau chỉ làm khó hơn.
- Mất khóa riêng hoặc quên mật khẩu: không cấp mã được cho bản đã phát hành.
- Chặn thiếu hoặc chặn nhầm giữa giờ bán là lỗi nặng nhất; cần thử kỹ tiêu chí 4, 5.
- Máy khách đang dùng quá 30 ngày sẽ bị chặn ngay khi cập nhật bản này: phải cấp mã trước.
- Nhiều máy cài từ cùng một ảnh đĩa có thể trùng mã máy nếu BIOS không có serial.

## Câu hỏi mở (đề xuất in đậm)
- **C1.** Hết hạn mà còn bàn đang mở: **cho gọi thêm món và thanh toán**, hay chặn cả gọi thêm?
- **C2.** Tool cấp mã: **console**, hay cần cửa sổ cho người không rành máy?
- **C3.** Bảo hành mặc định **12 tháng**?
- **C4.** Thông tin liên hệ KAZUKO để hiện ở tab "Mua key" (chưa có).
