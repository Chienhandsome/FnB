# POS cảm ứng (11/12/2026)

Spec: `docs/specs/pos-cam-ung/` — Chiến duyệt 11/12; đêm 11/12 giao agy làm tự động tới 07:00 sáng 11/12 (cho chạy selftest, push main). Base `a8b44a7`.

## Đã làm
- Chạy bản chép `ApplicationTs.exe` (ngoài repo, dữ liệu `DEMO.FDB` chép đè `DATA.fdb` của bản chép; DB gốc không đổi mã băm).
- Xem: đăng nhập, sơ đồ bàn, gọi món, sửa dòng, bàn phím số, tìm món, giảm giá nhóm, thanh toán, chọn bàn,
  đang mở, thống kê, hộp bánh răng của 5 lưới (thoát không lưu). Ảnh ở thư mục tạm của phiên (`scratchpad/goc-anh`), có thể mất.

## Đã code
- p1 `0deb48e` (issue #109): `--cam-ung`, đăng nhập, sơ đồ bàn, gọi món (xem + thêm món). Selftest 1945/0 -> 1969/0.
- p2 `8de78a6` (issue #110): dải +/-/Xóa/Khác, sửa dòng, ghi chú, giảm giá dòng/nhóm, tìm món, chọn giá,
  mật khẩu giảm đồ, đăng nhập quyền, hủy hóa đơn, in chế biến. Selftest 1969/0 -> 1981/0.

## Còn
- p3: chuyển/gộp bàn, thanh toán, đóng bill, in tạm tính.
- Mốc 2: theo `index.md`.

## Chưa kiểm
- Chưa mở chạy tay trên máy; mới xem ảnh 1366x768 100%; chưa có màn cảm ứng thật; chưa in chế biến ra máy in thật.
- Chưa đối chiếu app gốc: hủy hóa đơn, ghi chú, đổi giá, giảm giá dòng, chế biến.
- Bàn phím trên màn hình chưa gõ được dấu tiếng Việt.
