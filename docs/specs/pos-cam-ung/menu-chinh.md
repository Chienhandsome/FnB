# Menu chính cảm ứng

- Trạng thái: **ĐÃ DUYỆT** (Chiến, 11/12/2026: y hệt gốc; kiểm bằng build, không chạy selftest).
- Nguồn: chạy bản chép app cảm ứng gốc 11/12 (ảnh ở `D:\Working\fnb-agy-work\_tmp\pos-cam-ung-goc-menu\`).

## 1. Điều hướng
- "Đóng" ở sơ đồ bàn về menu chính (không thoát). Đăng nhập xong vẫn vào sơ đồ bàn trước.
- "Sử dụng dịch vụ" ở menu quay lại sơ đồ bàn (dữ liệu bàn nạp lại).
- "Đăng xuất" về màn đăng nhập. "Thoát khỏi hệ thống" hỏi xác nhận rồi thoát chương trình.

## 2. Bố cục (toàn màn hình, nút nổi 3D)
- Thanh tiêu đề trên: tên cửa hàng / thông tin phần mềm như tiêu đề app desktop.
- Cột trái: Hệ thống, Quản trị, Báo cáo, Trợ giúp. Nút đang chọn đổi sang màu cam đậm.
- Cột giữa (sát cột trái): mục con của nút đang chọn; ban đầu để trống.
- Cột phải: Sử dụng dịch vụ, Tồn kho, Ghi chú, Đăng xuất.
- Thanh dưới: tình trạng bản quyền | tên người dùng | tên CSDL.
- Nhiều mục hơn chỗ trống thì lật trang (không thanh cuộn).

## 3. Mục con
| Nhóm | Mục |
|---|---|
| Hệ thống | Cơ sở dữ liệu... (con: Tạo mới, Sao lưu, Phục hồi); Đổi mật khẩu đăng nhập; Đăng xuất khỏi hệ thống; Thoát khỏi hệ thống |
| Quản trị | Xóa dữ liệu; Người dùng và phân quyền; Cấu hình toàn hệ thống |
| Báo cáo | Cây menu "Báo cáo" như desktop (nhóm -> báo cáo), mục đầu "..." quay lại cấp trên |
| Trợ giúp | Đăng ký bản quyền; Thông tin phần mềm |

Gốc còn có "Công cụ nhà phát triển" (đã bỏ hẳn), "Hướng dẫn sử dụng", "Hỗ trợ từ xa" (bản mới chưa có): không hiện.

## 4. Quy tắc
- Mục con lấy từ `MainMenuBuilder.Build(session)` (đã lọc theo quyền, cấu hình). Mục không đủ quyền thì ẩn; nhóm rỗng thì
  vẫn hiện nút nhóm nhưng cột giữa trống. Không tự viết luật quyền mới.
- Chọn mục: mở đúng màn desktop đang có (hộp thoại `ScreenFactory.TryOpen`; màn tab `ScreenFactory.CreateView` đặt trong
  cửa sổ toàn màn hình có nút "Thoát"). Màn chưa có thì báo "Chức năng đang làm".
- Tồn kho: màn tồn kho tất cả kho của desktop, đúng quyền; thiếu quyền thì báo không có quyền.
- Ghi chú: hộp "Ghi chú nhanh" sẵn có ([ghi-chu-nhanh.md](../ghi-chu-nhanh.md)).
- Đóng một màn thì về menu, nạp lại cấu hình (`SystemConfig.Reload`) và menu (quyền, cấu hình có thể đã đổi).
- Phục hồi hoặc tạo mới CSDL xong thì xử lý như desktop; CSDL đổi thì về đăng nhập.
- Giới hạn hiện tại: trong hộp Cấu hình mở từ menu cảm ứng, "Sửa mẫu" (mẫu hóa đơn) không mở trình thiết kế; dùng bản
  desktop để sửa mẫu.