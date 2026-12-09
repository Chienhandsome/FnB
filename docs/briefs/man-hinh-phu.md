# Brief: Màn hình phụ cho khách + cây hiển thị giá (09/12/2026)

Spec: [`docs/specs/man-hinh-phu/`](../specs/man-hinh-phu/index.md) (duyệt 09/12, Q1–Q4 theo đề xuất). Code: commit `1f3aa28` (base `807b95a`), issue #104.

## Đã làm
- Spec: đọc app gốc (form Màn hình phụ bản cảm ứng; cây giá COM trong Hóa đơn nhà hàng: 2 dòng 9600 baud, 1 dòng 2400 baud); 5 khóa SCONFIG có sẵn; cài đặt mới ở `customer-display.dat`.
- agy 1 vòng (neon-high), 40 file +6967 −2:
  - Services `CustomerDisplay/`: hub trạng thái Chờ/Bill/Cảm ơn, dựng bill, cài đặt, chữ + ghi nền cây giá.
  - Services `Remote/`: trang web `/cd/` trên máy chủ LAN, ghép thiết bị bằng QR (token băm, lockout riêng, tách với KDS/Order).
  - UI `CustomerDisplay/`: cửa sổ màn 2 không lấy focus, theo dõi cắm/rút màn; hộp cấu hình mở từ Cấu hình toàn hệ thống.
  - Nối vào hộp thanh toán (F11 → Bill, VietQR khi có chuyển khoản, trả xong → Cảm ơn N giây, hủy → Chờ) và quầy (cây giá theo món/tổng).
- Kiểm: đọc hết diff, build đạt (0 cảnh báo mới), Test-AgyScope + Test-Rules ĐẠT. Không chạy selftest. Claude sửa 0.

## Chưa kiểm (cần kiểm tay)
- Máy 2 màn hình (A1–A4), luồng bill/cảm ơn/thanh toán chung (B), quét VietQR bằng app ngân hàng (C), tablet trang web (D), cây giá thật hoặc COM ảo (E), 125% DPI.

## Ghi nhận
- Có thêm dòng "Nợ cũ" khi ≠ 0 (ngoài spec, chỉ hiển thị). Cây giá 2 dòng: tiền = SL × giá như app gốc.
- `cd.js` 529 dòng; CSS dùng `var()` (TV Android rất cũ có thể sai màu). Xem trước trong hộp cấu hình chỉ có trạng thái Chờ.
- CSDL mẫu `CoManHinhPhu` = 30: quán có 2 màn sẽ thấy cửa sổ ngay sau cập nhật (ghi vào ghi chú phát hành).
