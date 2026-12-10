# POS cảm ứng (11/12/2026)

Spec: `docs/specs/pos-cam-ung/` — Chiến duyệt 11/12; tối 11/12 giao agy làm tự động tới 7 giờ sáng 12/12 (cho chạy selftest, push main). Base `a8b44a7`.

## Đã làm
- Chạy bản chép `ApplicationTs.exe` (ngoài repo, dữ liệu `DEMO.FDB` chép đè `DATA.fdb` của bản chép; DB gốc không đổi mã băm).
- Xem: đăng nhập, sơ đồ bàn, gọi món, sửa dòng, bàn phím số, tìm món, giảm giá nhóm, thanh toán, chọn bàn,
  đang mở, thống kê, hộp bánh răng của 5 lưới (thoát không lưu). Ảnh ở thư mục tạm của phiên (`scratchpad/goc-anh`), có thể mất.

## Còn
Xem nốt các hộp liệt kê cuối `giao-dien.md`; soát luật trong `ServiceOrderView`.
