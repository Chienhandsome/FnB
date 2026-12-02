# Brief: Style chung ST1 (nút cam 3D, nút Xóa đỏ đậm, viền cam)

- Spec: [`docs/specs/style-chung.md`](../specs/style-chung.md), đợt ST1 (S1, S2, S4).
- **Đã push `ec7bb05` lên main.** Claude viết trực tiếp (agy hết hạn mức 429 sau 491 s, chưa sửa file; Chiến cho phép Claude viết và duyệt push 02/12).
- Làm: `FlatButton` vẽ 3D (dải sáng trên/tối dưới, vệt sáng, bóng, lún khi nhấn hoặc `Selected`); `ThemeApplier.ApplyButton` mọi tag ra cam, `danger` đỏ chữ trắng đậm, `selected` cho nút bật/tắt (Lưới/Xem trước ở màn báo cáo, tab vai trò); gắn `danger` cho 6 nút Xóa còn thiếu; 5 nút trắng tự tô về kiểu chung; viền cam qua `Controls/ThemedBorder.cs` (tô lại viền non-client TreeView/ListView/ListBox, vẽ đè viền DataGridView; không đổi bố cục) và `ThemedTabControl` bỏ `SystemColors`.
- Ngoại lệ giữ màu riêng: nút chấm công (màu trạng thái), nút đóng "×" trên thanh tiêu đề khung mã vạch, màn đăng nhập.
- Kiểm: build 0 lỗi; selftest 1685/0 → 1689/0 (4 ca ST1); sửa kỳ vọng ca Nhân sự cây §5 #7 (nút Thùng rác giờ cam). Ảnh trước/sau Quản lý bán hàng, Phiếu xuất kho, Tồn kho ở Cam Nắng và Xanh Biển (không có theme tối trong bộ màu).
- Bộ canh hộp thoại Payroll lúc đầu đóng hộp "Cảnh báo" của mọi tiến trình Kazuko_FnB (kể cả app Chiến đang mở); đã đổi chỉ đóng tiến trình chạy từ `_tmp`.
- Còn: ST2 (ô chữ, ô số bỏ spinner, combo, sửa nhãn/ô ngày bị cắt ở Quản lý bán hàng), ST3 (MessageBox), ST4, áp từng màn.