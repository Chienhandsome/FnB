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

- p6 `bf9839a` (mốc 2): Kiểm đồ / trả đồ trên màn gọi món. Selftest 1998/0 -> 2009/0.

## Còn (Chiến bảo tạm dừng sau p6, 11/12)
- Menu chính cảm ứng (Chiến đồng ý làm): "Đóng" ở sơ đồ bàn về menu, không thoát. Trái: Hệ thống, Quản trị, Báo cáo,
  Trợ giúp (mục con ở giữa); phải: Sử dụng dịch vụ, Tồn kho, Ghi chú, Đăng xuất. Mục mở màn desktop, quyền lấy từ
  `MainMenuBuilder`. Ảnh gốc: `D:\Working\fnb-agy-work\_tmp\pos-cam-ung-goc-menu\`. Spec chưa sửa theo. Chưa rõ app gốc lưu Ghi chú ở đâu.
- Nút bánh răng cột hiển thị (đã xem bản gốc, ảnh cùng thư mục), coupon, trừ điểm. Tách bàn bỏ: nút gốc để trống.
- Thẻ trả trước gắn hồ sơ khách: cảm ứng không tự trừ, giống bản cảm ứng gốc (chỉ trừ khi bấm chọn thẻ); desktop thì tự trừ.
- Nút mệnh giá (lần đầu thay số gợi ý, sau đó cộng dồn) chưa đối chiếu được mã app gốc.

## Chưa kiểm
- Chưa mở chạy tay trên máy; mới xem ảnh 1366x768 100%; chưa có màn cảm ứng thật; chưa in chế biến ra máy in thật.
- Chưa đối chiếu app gốc: hủy hóa đơn, ghi chú, đổi giá, giảm giá dòng, chế biến.
- Bàn phím trên màn hình chưa gõ được dấu tiếng Việt.
- Đang mở: bàn 0 đồng đang hiện `0`, ảnh gốc có bàn để trống số tiền (chưa rõ quy tắc); chưa có nút bánh răng.
- Chuyển món: desktop vẫn cho chuyển dòng combo, cảm ứng chặn theo bản cảm ứng gốc.
- Thống kê: TỔNG theo bản gốc không cộng voucher, thẻ trả trước, trừ tích lũy, công nợ; mẫu kết ca mới Prepare, chưa in ra giấy.
- Kiểm đồ: món chưa in bếp mà đã trả thì phiếu chế biến in cả dòng gọi lẫn dòng âm; trả món mua vẫn giữ món tặng khuyến mại.
- Style nút nổi 3D `2cb7cf4` (11/12, phương án A): Chiến bấm thử, báo ổn. Không chạy selftest, nên ca kiểm màu ô và cắt chữ
  chưa chạy lại sau khi đổi style.
- Menu chính cảm ứng `81aaeee` (11/12, spec menu-chinh.md): xong, thay cho mục "Menu chính" ở phần Còn. Mới xem ảnh bốn nhóm
  và màn Tồn kho trong khung bọc; chưa bấm thử, chưa chạy selftest, chưa thử với tài khoản thiếu quyền. "Sửa mẫu" trong
  Cấu hình không mở được từ cảm ứng.
- Nút bánh răng `3e5bc36` (11/12, spec banh-rang.md): xong cho 5 lưới. Mới xem ảnh và thử nạp một thiết lập lưới Bàn; chưa bấm
  thử hộp, chưa chạy selftest. Chưa có bánh răng ở Đang mở, Thống kê, Tìm món. Còn: gõ tiếng Việt có dấu, đối chiếu bản
  gốc (hủy hóa đơn, ghi chú, đổi giá, giảm giá dòng, chế biến); coupon, trừ điểm để sau.
- Hộp ghi chú `13a9054` (11/12, spec ghi-chu.md, issue #118): đã đối chiếu và làm màn chọn ghi chú, ghi chú khác, danh mục,
  bánh răng; tiêu đề đổi giá, câu chặn hủy theo gốc; giữ ô Tiền giảm. Thay cho mục "đối chiếu bản gốc" ở trên, còn mỗi chế biến.
  Bỏ việc gõ dấu (bàn phím gốc không ghép dấu). Chưa bấm thử, chưa chạy selftest; cỡ lưới 4x5 là tự chọn.
- Bánh răng đợt 2 `cf0a95d` (11/12, spec banh-rang-2.md, https://github.com/Chienhandsome/FnB/issues/120): Đang mở, Thống kê (hóa đơn, dòng hóa đơn), Tìm món. Thay cho dòng "chưa có bánh răng" ở trên. Tài khoản không xem giá nay không thấy tổng tiền ở danh sách hóa đơn Thống kê. Tab Mặt hàng giữ bảng. Mới xem ảnh ba màn (Thống kê không có dữ liệu); chưa bấm thử, selftest mới chưa chạy.
- Selftest 11/12 (Chiến yêu cầu, main `5052a49`, bản sao CSDL): 2031 đạt, 0 lỗi, gồm 5 ca bánh răng đợt 2. Thay cho ghi chú "selftest mới chưa chạy" ở dòng trên. Vẫn chưa bấm thử.
- Khách hàng + trừ điểm (11/12): đã xem app gốc, spec khach-hang-tru-diem.md đã duyệt. Giảm giá theo nhóm khách ở màn bán (desktop và cảm ứng) chưa có, để làm việc riêng.
- Khách hàng + trừ điểm `b15787f` (11/12, https://github.com/Chienhandsome/FnB/issues/121): xong. Build đạt, selftest mới chưa chạy lần nào, chưa bấm thử, chưa xem ảnh hộp thanh toán có dòng Trừ tích lũy.
- Selftest 11/12 sau khách hàng + trừ điểm (Chiến đồng ý, main `4d92331`, bản sao CSDL): 2039 đạt, 0 lỗi. Thay cho ghi chú "selftest mới chưa chạy". Vẫn chưa bấm thử, chưa xem ảnh hộp thanh toán có dòng Trừ tích lũy.
- Màn hình phụ + cây giá trên cảm ứng `c3121e1` (11/12, https://github.com/Chienhandsome/FnB/issues/122): xong, chưa chạy selftest, chưa thử thiết bị thật. Còn sót so với gốc: ô Chuyển khoản trong hộp thanh toán cảm ứng, coupon, giảm giá theo nhóm khách, sơ đồ bàn theo thiết kế (Chiến bảo làm hết).
- Chuyển khoản + coupon trên cảm ứng `3d07082` (11/12, https://github.com/Chienhandsome/FnB/issues/123): xong, chưa chạy selftest, chưa xem bố cục bằng mắt. Còn: giảm giá theo nhóm khách, sơ đồ bàn theo thiết kế.
- Giảm giá theo nhóm khách `5e39489` (11/12, https://github.com/Chienhandsome/FnB/issues/124): xong cả desktop và cảm ứng, chưa chạy selftest, chưa thử tay. Còn: sơ đồ bàn theo thiết kế.
- Sơ đồ bàn theo giao diện thiết kế: Chiến bảo bỏ (11/12), cả hiển thị lẫn trình thiết kế. Phần POS cảm ứng còn lại: selftest và bấm thử.
- Selftest main (11/12, Chiến bảo chạy): lần đầu 2046/1 do ca `GG Nhóm khách` tạo hai đợt KM cùng loại; sửa ca (gộp một đợt hai món) rồi đạt 2059/0.
- Đợt 1 gói a (11/12, spec man-dot-1.md): hộp thông báo cảm ứng và màn Ghi chú. agy hết hạn mức giữa chừng, Claude viết nốt. Build đạt; không viết ca selftest mới, chưa xem bằng mắt, chưa bấm thử. Còn gói Tồn kho, Báo cáo.
- Đợt 1 gói b (11/12): Tồn kho cảm ứng và Chi tiết tồn (Claude viết). Build đạt; sổ chi tiết khớp tồn trên bản sao DEMO.FDB (mới có 1 mặt hàng phát sinh). Chưa xem bằng mắt, chưa bấm thử. Lưới mặc định là bảng cột thẳng; đổi cột bằng bánh răng thì sang kiểu ô như các lưới cảm ứng khác. Còn gói Báo cáo.
- Đợt 1 gói c (11/12): khung Báo cáo cảm ứng nhúng màn báo cáo desktop (Claude viết). Mục không có mẫu in vẫn mở màn desktop. Build đạt; đã dựng ảnh ngoài màn hình 1366x768 cho các màn đợt 1; chưa bấm thử (đổi tham số tự tải, in, xuất, thu phóng, lật trang), chưa xem bảng màu thứ hai.
- Đợt 2 (11/12, Claude viết): đổi mật khẩu, bản quyền, thông tin, sao lưu, phục hồi bản cảm ứng. Đã thử sao lưu, phục hồi, chặn đè CSDL đang mở trên bản sao.
- Đợt 3 (11/12): người dùng và phân quyền (dùng chung bảng phân quyền desktop), cấu hình (hộp desktop ở chế độ cảm ứng). Đã thử ghi nhóm, tài khoản trên bản sao.
- Còn: Chiến bấm thử; chưa selftest. Hộp con của Cấu hình (mẫu số phiếu, máy in, màn hình phụ, chọn ảnh) và hộp chọn tệp vẫn là bản desktop. Form tài khoản cảm ứng không có Trước/Sau, Lưu & Mới. Bàn phím ảo không gõ dấu tiếng Việt.
- 11/12 selftest sau đợt 1-3 (Chiến duyệt): 2058/1 do danh sách, khung thô ở màn người dùng (ST4-3); đổi sang ThemedListBox, ThemedGroupBox, chạy lại 2059/0.
- Đợt 4 (11/12, spec man-dot-4.md, Claude viết): 17 báo cáo tự sinh, tạo mới CSDL, xóa dữ liệu, 3 hộp con Cấu hình, Trước/Sau/Lưu & Mới. Rà menu: không còn mục mở màn desktop, đủ 108 báo cáo. Đã chạy trên bản sao: tạo CSDL, xóa lưu vết có sao lưu, Lưu & Mới. Thay cho mục "Còn" ở trên về hộp con và form tài khoản.
- Còn: Chiến bấm thử; selftest sau đợt 4 chưa chạy. "Sửa mẫu" và hộp tệp của Windows giữ bản desktop. Chữ gợi ý ở hộp Màn hình phụ bị cắt (có sẵn từ desktop).
- 11/12: màn Hoàn cọc cảm ứng (TouchRefundDepositForm), cỡ cảm ứng cho hộp trạm in, màn KDS, "Mở cấu hình" mở từ Cấu hình máy in. Đã thử lưu phiếu hoàn cọc trên bản sao; ba hộp mở tiếp chưa xem ảnh.
- 11/12: ẩn nút "Sửa mẫu" khi chạy cảm ứng (trước đó bấm vào chỉ đóng màn Cấu hình).
