# Giao diện — AppFood polling

Quay lại [`index.md`](index.md). Luật ở [`nghiep-vu.md`](nghiep-vu.md). Theo quy ước của [`../appfood/giao-dien.md`](../appfood/giao-dien.md) (token màu, cảm ứng, không SQL trong View).

## 1. Tab "Cấu hình" (chỉ admin)

- Bảng 4 nền tảng giữ như P1; mỗi dòng thêm cột **Chế độ** (Thủ công / Tự động) và **Kết nối** (nhãn: Chờ cấu hình / Đang chạy / Mất kết nối / Lỗi tài khoản / Chưa hỗ trợ), như thẻ nền tảng của KZPOS.
- Chọn một dòng → khung bên phải (thay các ô khóa mờ "Sẽ có khi nối thật với hãng" của P1):
  - Tên tài khoản, Merchant ID, Client ID, Client Secret (`●●●`, để trống khi lưu = giữ cũ), các ô riêng theo `Fields`.
  - **Chu kỳ hỏi (giây)**; **Tự nhận đơn** (ô tích) + **sau (giây)**.
  - Nút **Kiểm tra kết nối** (kết quả hiện ngay dưới nút: tên cửa hàng hãng trả về, hoặc lỗi).
  - **Chế độ**: Thủ công / Tự động. Tự động mờ khi nền tảng chưa có lớp nối thật ("Chưa hỗ trợ — chờ tài liệu API của hãng") hoặc chưa kiểm tra kết nối thành công.
  - Nút **Lưu**, **Hủy thay đổi**.
- Không chia cửa hàng: một dòng mỗi nền tảng. Chia cửa hàng: chọn cửa hàng ở đầu tab (theo P1 Q6).

## 2. Tab "Đơn hàng"

- Thanh trên cùng thêm **dải trạng thái kết nối**: mỗi nền tảng Tự động một chip (tên + chấm xanh/vàng/đỏ + "hỏi lúc hh:mm:ss"). Rê chuột xem lỗi gần nhất. Nền tảng Thủ công không có chip.
- Lưới đơn thêm cột **Nguồn** (Thủ công / Hãng / Giả lập). Đơn có cờ "Chưa xác nhận với hãng" hiện biểu tượng cảnh báo cạnh trạng thái.
- Đơn Mới đang chờ tự nhận: cột Trạng thái hiện "Mới · tự nhận sau 25s" đếm lùi.
- Đơn bị hãng hủy sau khi đã nhận: dòng đỏ, chi tiết đơn ghi "Hãng hủy lúc …, lý do …".
- Nút "Làm mới" của P1: ngoài nạp lại lưới, **hỏi ngay** mọi nền tảng Tự động (không chờ chu kỳ).

## 3. Menu AppFood

- Số đơn Mới như P1. Có nền tảng Tự động mất kết nối quá 2 phút: thêm chấm đỏ trên mục menu, rê chuột "GrabFood mất kết nối từ hh:mm".

## 4. Chi tiết đơn

- Thêm dòng "Mã đơn hãng · trạng thái gốc của hãng" và nút **Xem dữ liệu gốc** (admin, hộp chỉ đọc JSON, đã bỏ thông tin xác thực).
