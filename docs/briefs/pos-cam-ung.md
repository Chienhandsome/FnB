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

- p3 `37c5174` (issue #111): chuyển/gộp bàn, xác nhận thanh toán, đóng bill có/không in, in tạm tính, cảnh báo
  hóa đơn ngày cũ; sửa bố cục sửa dòng, bàn phím số, giảm giá nhóm theo ảnh gốc. Selftest 1981/0 -> 1989/0.
  Mốc 1 đã code đủ.

- p4 `4d7d701` (mốc 2): hộp Đang mở, chuyển một món sang hóa đơn khác, trả bằng thẻ trả trước.
  Selftest 1988/1 -> 1993/0 (ca kiểm kê §6 #8 lúc đạt lúc lỗi trên cùng mã, không liên quan POS).
- p5 `fcbce53` (mốc 2): màn Thống kê cảm ứng, in Báo cáo kết ca, in lại bill. Selftest 1993/0 -> 1998/0.

## Còn
- Mốc 2 còn: theo `index.md` (bánh răng cột hiển thị, tách bàn, coupon, điểm, trả đồ...).
- Thẻ trả trước gắn hồ sơ khách: cảm ứng không tự trừ, giống bản cảm ứng gốc (chỉ trừ khi bấm chọn thẻ); desktop thì tự trừ.
- Nút mệnh giá (lần đầu thay số gợi ý, sau đó cộng dồn) chưa đối chiếu được mã app gốc.

## Chưa kiểm
- Chưa mở chạy tay trên máy; mới xem ảnh 1366x768 100%; chưa có màn cảm ứng thật; chưa in chế biến ra máy in thật.
- Chưa đối chiếu app gốc: hủy hóa đơn, ghi chú, đổi giá, giảm giá dòng, chế biến.
- Bàn phím trên màn hình chưa gõ được dấu tiếng Việt.
- Đang mở: bàn 0 đồng đang hiện `0`, ảnh gốc có bàn để trống số tiền (chưa rõ quy tắc); chưa có nút bánh răng.
- Chuyển món: desktop vẫn cho chuyển dòng combo, cảm ứng chặn theo bản cảm ứng gốc.
- Thống kê: TỔNG theo bản gốc không cộng voucher, thẻ trả trước, trừ tích lũy, công nợ; mẫu kết ca mới Prepare, chưa in ra giấy.
