# POS cảm ứng — nghiệm thu và kế hoạch

## Tiêu chí mốc 1
- [ ] Mở bằng `--cam-ung`, đăng nhập, toàn màn hình; mở app thường vẫn như cũ.
- [ ] Các lưới đúng số cột × dòng mặc định ở G11; (mốc 2) đổi trong hộp bánh răng thì lưu và áp lại khi mở app.
- [ ] Sơ đồ bàn đúng màu trạng thái, đổi khu vực được, tự làm mới sau 20 giây.
- [ ] Chạm món thêm vào hóa đơn đúng giá theo bảng giá khu vực; khuyến mại tự động được tính.
- [ ] `+`, `-`, `Xóa`, `Khác` đúng quy tắc N2; thiếu quyền bị chặn.
- [ ] Chế biến in đúng máy in/trạm như desktop, chỉ in phần chưa in.
- [ ] Chuyển bàn, gộp bàn ra kết quả giống desktop.
- [ ] Cùng một đơn, tổng tiền, tiền giảm, trả lại và dữ liệu ghi CSDL giống màn desktop.
- [ ] Đóng bill (có in/không in), in tạm tính đúng mẫu.
- [ ] Dùng được ở 1366×768 và 1920×1080, DPI 100% và 125%, không cắt chữ.

## Kế hoạch
Ngày 1: soát luật còn nằm trong `ServiceOrderView`; khung chạy cảm ứng, đăng nhập, bảng màu, sơ đồ bàn,
màn gọi món (xem và thêm món).
Ngày 2: sửa dòng, bàn phím số, tìm món, giảm giá, chế biến, chuyển/gộp bàn.
Ngày 3: thanh toán, in bill, chỉnh cỡ, sửa lỗi Chiến test ra.
Ngày 4–6: mốc 2 trong [index.md](index.md).

Code ở `Kazuko_FnB.UI/Touch/`, mỗi file tối đa 500 dòng. Không đổi CSDL. Mỗi tối giao một patch để test tay.

## Rủi ro / câu hỏi mở
- 3 ngày là ước lượng khi chưa soát hết `ServiceOrderView`; trượt thì báo ngay cuối ngày 1.
- Chưa có máy cảm ứng thật: cần độ phân giải của máy sẽ dùng.
- Đã chốt 11/12: cách mở app (index), T1–T3 (nghiep-vu), mốc 1 chỉ đăng nhập bằng mật khẩu.
