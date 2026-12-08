# Brief: Order từ xa qua điện thoại / iPad

- Spec `docs/specs/order-tu-xa/`: Chiến duyệt 08/12/2026, Q1–Q6 theo đề xuất (Q1 VietQR vào đợt 3). Commit spec `39148c3`.
- **Đợt 1 đã push `ebe4622`** (agy, 1 vòng, issue #91): server HttpListener trong app (cổng 8686, `remote-order.dat`),
  phiên/mã kết nối/khóa IP/chống gửi trùng, bộ sinh QR tự viết (`QrEncoder`, v1–10 mức M), web app đăng nhập + sơ đồ bàn
  chỉ xem, tab "Từ xa" (bật/tắt, cổng, chọn IP, Cài đặt mạng qua UAC, Kiểm tra, Đổi mã, Hướng dẫn, lưới thiết bị + Ngắt).
  Thêm `BillTotal` vào `ServiceTableInfo` (cột `TONGCONG` trong `LoadTables`).
- Kiểm: đọc đủ diff, build đạt, Test-Rules đạt. Không chạy selftest. QR đối chiếu chuẩn, **chưa quét thử bằng điện thoại**.
- Chưa kiểm (cần Chiến bấm thử trên bản sao DB): Cài đặt mạng, quét QR thật, đăng nhập từ điện thoại, bố cục tab ở 125/150% DPI.
- Còn: đợt 2 (mở bàn, gọi món, Gửi bếp, chuyển/gộp/chuyển món, khóa bàn, làm tươi desktop, In QR, thu xuống khay),
  đợt 3 (thanh toán tiền mặt/chuyển khoản, VietQR).
- Điểm yếu ghi trong issue #91: CSS dự phòng màu cứng; làm tươi 5 s giữ phiên sống mãi; khóa sai mật khẩu theo IP chung NAT.
- R1 (Firebird nhiều kết nối đồng thời) chưa đo — đo khi đợt 2 có lệnh ghi.
