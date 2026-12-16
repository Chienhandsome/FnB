# Giao diện

Màu, cỡ chữ lấy từ theme; chạy đúng ở DPI cao và bấm được bằng tay.

## 1. Panel trái

- Thêm dòng tiêu đề panel (vd "Nhóm mặt hàng") với nút bánh răng ở mép phải.
- Thứ tự từ trên xuống: tiêu đề → khung ô lọc → thanh nút của cây → cây (như app gốc).
- Chưa cấu hình cột nào: khung ô lọc ẩn, cây chiếm hết.
- Mỗi ô một dòng: nhãn bên trái, ô bên phải; ngày chiếm hai dòng Từ / Đến.
- Nhiều ô (Mặt hàng có 19): khung lọc tối đa khoảng 60% chiều cao panel rồi tự cuộn, cây luôn còn thấy. App gốc không giới hạn nên cây bị đẩy xuống đáy.

## 2. Hộp "Thiết lập bộ lọc"

Theo app gốc:

- Trái: "Cột không sử dụng", có ô Lọc để tìm nhanh.
- Phải: "Cột đang sử dụng", kèm cột "Giá trị ban đầu".
- Giữa: **Thêm >>**, **<< Xóa**. Phải: **Chuyển lên**, **Chuyển xuống**.
- Dưới: ô "Giá trị ban đầu" (chỉ bật với cột ngày), **Chấp nhận**, **Đóng**.
- Tên cột ghi dạng `Mã hàng (Mặt hàng)`; cột ô chọn tô màu nhấn.
- Bấm đúp một dòng = chuyển sang bên kia.
- Nút phụ ghi "Đóng" theo quy ước chung (gốc ghi "Hủy"): đóng là bỏ thay đổi.
- Hộp tự vẽ theo `ThemedDialog`, đủ cao để không phải cuộn cả hộp.
