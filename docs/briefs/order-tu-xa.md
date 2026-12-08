# Brief: Order từ xa qua điện thoại / iPad

- 08/12/2026: viết spec `docs/specs/order-tu-xa/` (index, nghiep-vu, ky-thuat-va-mang, giao-dien, nghiem-thu) trên base `0643683`.
  Chiến đã chốt C1–C8 (web app, order + chuyển/gộp + thanh toán TM/CK, tài khoản riêng, bấm Gửi bếp, khóa 120 s,
  server trong app, không bản quyền thiết bị, mạng chưa biết).
- Trạng thái: **Chiến duyệt 08/12/2026**, Q1–Q6 theo đề xuất (Q1 VietQR vào đợt 3). Chưa commit.
- Bước tiếp: làm đợt 1 (khung server + tab Từ xa + đăng nhập + sơ đồ bàn chỉ xem), rà R1/R2 trước.
- Hướng kỹ thuật: HttpListener trong app desktop, cổng 8686, mọi lệnh gọi `TableService` với phiên của người đăng nhập
  trên điện thoại; web app HTML/JS thuần nhúng resource; QR chứa IP + cổng + mã kết nối; cấu hình ở `remote-order.dat`.
- Chưa kiểm: Firebird Embedded nhiều kết nối đồng thời (R1); các hàm `TableService` có đọc `AppSession.Current` thay vì
  phiên truyền vào không (R2) — rà khi làm đợt 1.
- Chưa có code.
