# Giao diện

Quay lại [`index.md`](index.md). Luật dữ liệu ở [`nghiep-vu.md`](nghiep-vu.md).

## 1. Pane dưới (dùng chung)
- "Thông tin" luôn đứng đầu, sau đó là các tab liên quan.
- Mỗi tab một lưới chỉ xem, nạp khi bấm vào tab; đổi dòng chủ thì nạp lại tab đang mở.
- Rỗng hiện "Chưa có dữ liệu". Menu chuột phải như `DetailGridMenu` đang có.
- Nhiều tab không xuống dòng: một hàng, có nút cuộn trái, phải như app gốc; dùng được bằng cảm ứng.
- Chiều cao pane kéo được bằng thanh chia sẵn có.
- Màu, cỡ chữ theo `ThemeManager`; đổi bảng màu lúc chạy áp cho cả tab tạo sau.
- Nạp lỗi thì tab rỗng kèm dòng chữ báo lỗi, không bật hộp thoại.

## 2. Tab theo màn (không tính "Thông tin")
Chỉ màn dạng **lưới** của app gốc có tab. Danh mục mở bằng **hộp thoại cây** (Kho hàng, Nhân viên đã thấy ở P0; cùng loại: Cửa hàng, Đơn vị tính, Lý do thu chi, Tài khoản ngân hàng, Ca làm việc, Loại phòng, Phương thức đặt) **không có tab nào**: bản mới giữ nguyên chỉ "Thông tin".

| Màn | Tên tab theo thứ tự | Đã thấy ở app gốc |
|---|---|---|
| Nhà cung cấp | Hóa đơn nhà hàng, Phiếu nhập kho, Phiếu xuất kho, Phiếu chuyển kho, Phiếu kiểm kê, Phiếu thu, Phiếu chi, Phiếu thu công nợ | có |
| Khách hàng | Báo giá, Đặt hàng, Hóa đơn nhà hàng, Tăng giảm điểm, Phiếu thu, Phiếu chi, Phiếu thu công nợ, Voucher | có |
| Thẻ trả trước | như Nhà cung cấp, thêm Khách hàng (vị trí theo thứ tự tên bảng) | chưa |
| Voucher | Hóa đơn nhà hàng | chưa |
| Mặt hàng | Khu vực | có |
| Bàn | 13 tab đang có | có |
| Nhập, Xuất, Chuyển, Kiểm kê | Phiếu thu, Phiếu chi, Phiếu thu công nợ, <Nhập/Xuất/Chuyển kho, Kiểm kê> chi tiết, Đơn hàng chi tiết giờ, In chế biến, Phiếu thu, Phiếu chi, Phiếu thu công nợ | có |
| Danh mục phiếu thu, phiếu chi | Chi tiết thanh toán | có (phiếu chi) |

- Tab chi tiết viết tay sẵn có của bốn màn phiếu: thay bằng tab theo cơ chế chung **chỉ khi** cột hiện đủ như tab cũ; thiếu thì giữ tab cũ ở đúng vị trí. Implement 03/12: giữ tab viết tay ở cả bốn màn, đổi tên và vị trí theo tab gốc (Kiểm kê cần cột tính "Chênh lệch", tab cũ ẩn giá theo quyền).
- Tab "Khu vực" của Mặt hàng đang rỗng: nạp theo cơ chế chung.
- Bàn, Đặt hàng: đã có, chuyển sang cơ chế mới và kiểm không mất tab.
- Báo giá, Tạm ứng: không đổi tab.

## 3. Cây bên trái của màn phiếu
- Bố cục theo app gốc: cột trái trên là ô lọc, dưới là thanh `+`, bút chì, làm mới, rồi cây. Tiêu đề cột là tên bảng của cây ("Kho hàng", "Lý do thu chi").
- Rộng bằng cột lọc hiện tại; kéo được. Cây chiếm phần cao còn lại và tự cuộn.
- Ở 1366×768, 150% DPI: ô lọc nhiều nhất (Chuyển kho, 6 ô + Tìm kiếm) vẫn còn thấy ít nhất 5 nút cây.
- Dùng lại cách vẽ cây của danh mục (tô dòng chọn theo theme).

## 4. Ô lọc
Thứ tự như app gốc, "Tìm kiếm" ở cuối:

| Màn | Thứ tự |
|---|---|
| Nhập kho | Từ ngày, Đến ngày, Kho nhập, Nhân viên nhập, Nhà cung cấp, Tìm kiếm |
| Xuất kho | Từ ngày, Đến ngày, Nhân viên xuất, Kho xuất, Tìm kiếm |
| Chuyển kho | Từ ngày, Đến ngày, Kho nhập, Kho xuất, Nhân viên nhập, Nhân viên xuất, Tìm kiếm |
| Kiểm kê, Phiếu thu, Phiếu chi | không đổi |
