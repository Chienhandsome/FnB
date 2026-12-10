# POS cảm ứng (11/12/2026)

Spec: `docs/specs/pos-cam-ung/` — Chiến duyệt 11/12; tối 11/12 giao agy làm tự động tới 7 giờ sáng 12/12 (cho chạy selftest, push main). Base `a8b44a7`.

## Đã làm
- Chạy bản chép `ApplicationTs.exe` (ngoài repo, dữ liệu `DEMO.FDB` chép đè `DATA.fdb` của bản chép; DB gốc không đổi mã băm).
- Xem: đăng nhập, sơ đồ bàn, gọi món, sửa dòng, bàn phím số, tìm món, giảm giá nhóm, thanh toán, chọn bàn,
  đang mở, thống kê, hộp bánh răng của 5 lưới (thoát không lưu). Ảnh ở thư mục tạm của phiên (`scratchpad/goc-anh`), có thể mất.

## Đã code
- p1 `0deb48e` (issue #109): `--cam-ung`, đăng nhập, sơ đồ bàn, gọi món (xem + thêm món). Selftest 1945/0 -> 1969/0.

## Còn
- p2: sửa dòng (+ - Xóa Khác), bàn phím số, tìm món, giảm giá nhóm, hủy bill, chế biến. p3: chuyển/gộp bàn, thanh toán, in.
- Trước p2: xem nốt các hộp liệt kê cuối `giao-dien.md`.

## Chưa kiểm
- Chưa mở chạy tay trên máy; mới 1366x768 100%; chưa có màn cảm ứng thật.
