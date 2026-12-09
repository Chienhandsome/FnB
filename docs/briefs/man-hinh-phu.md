# Brief: Màn hình phụ cho khách + cây hiển thị giá (09/12/2026)

Spec: [`docs/specs/man-hinh-phu/`](../specs/man-hinh-phu/index.md). Base `50f1ae7`. Chỉ viết spec, chưa code, chưa commit.

## Đã làm
- Đọc app gốc: form `Màn hình phụ` (bản cảm ứng, đẩy bill khi bấm Thanh toán, xóa khi Thoát; logo/tên/địa chỉ/điện thoại) và cây hiển thị giá COM trong `Hóa đơn nhà hàng` (2 dòng 9600 baud theo từng món + THANH TOAN; 1 dòng 2400 baud tổng tiền).
- Tra bản copy `DATA.fdb`: 5 khóa `CoManHinhPhu` (=30), `LogoManHinhPhu`, `CoCayHienThiGia`, `CongSuDung`, `CayHienThiGia1Dong` đã có trong `SCONFIG` và đã hiện ở Cấu hình toàn hệ thống; chưa có code đọc.
- Chiến chốt trước khi viết: cả cửa sổ màn 2 lẫn trang web LAN; cập nhật như app gốc; thêm VietQR + câu chào/cảm ơn; làm luôn cây giá.
- Viết 4 file spec: cài đặt mới để ở `customer-display.dat` (không thêm khóa SCONFIG), trang web `/cd/` ghép thiết bị như KDS, VietQR dùng lại cấu hình Order từ xa.

## Việc tiếp
- Chiến duyệt 09/12 (Q1–Q4 theo đề xuất), dặn **chưa code**. Khi Chiến bảo làm: giao agy 1 đợt `man-hinh-phu`.

## Chưa kiểm
- Chưa có cây hiển thị giá thật để đối chiếu byte; chưa chạy app gốc bản cảm ứng xem bố cục thật.
