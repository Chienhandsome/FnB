# POS cảm ứng

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 11/12/2026: cách chạy, T1 trừ `CHI`, mốc 1 chỉ mật khẩu, hộp bánh răng mốc 2)

## Bối cảnh
App gốc có chương trình riêng cho máy bán hàng cảm ứng (`ApplicationTs.exe`). Bản viết lại mới có màn desktop.
Nguồn: chạy bản chép app gốc 7.2 trên `DEMO.FDB` (11/12) và `ts_code.cs` trong `POS_TAP_SRC_EXPORT/SFORM`.

## Mục tiêu
Bán hàng tại quầy bằng ngón tay, **bố cục, nút, thứ tự thao tác và quy tắc y hệt bản gốc** (Chiến chốt 11/12).

## Phạm vi
- Nút bánh răng chỉnh lưới ([giao-dien.md](giao-dien.md) G11): mốc 1 lưới dựng theo số cột × dòng mặc định như gốc,
  hộp thiết lập làm ở mốc 2.
- Mốc 1 (3 ngày): sơ đồ bàn dạng lưới, gọi món, sửa/xóa món, chế biến, giảm giá, chuyển/gộp bàn, thanh toán cơ bản.
- Mốc 2 (ngày 4–6): tách bàn, coupon, thẻ trả trước, điểm tích lũy, trả đồ/kiểm đồ, chuyển hóa đơn,
  thống kê, danh sách đang mở, sơ đồ bàn theo giao diện thiết kế.
- KHÔNG làm: tính tiền giờ, karaoke (chốt 19/11); `ManCamUng` (đổi màu, ảnh nút) vì thuộc màn cài đặt;
  app Android; đổi cấu trúc CSDL.

## Cách chạy (Chiến chốt 11/12)
Cùng `Kazuko_FnB.exe`, không tách exe: mở bằng tham số `--cam-ung` (trình cài tạo thêm lối tắt), vào màn đăng
nhập cảm ứng, toàn màn hình. "Đóng" thoát chương trình, "Đăng xuất" về đăng nhập.

## Các phần
- [menu-chinh.md](menu-chinh.md): menu chính (đổi hành vi "Đóng" ở mục Cách chạy).
- [giao-dien.md](giao-dien.md): bố cục từng màn.
- [banh-rang.md](banh-rang.md): nút bánh răng thiết lập cột (đã làm).
- [banh-rang-2.md](banh-rang-2.md): bánh răng cho Đang mở, Thống kê, Tìm món.
- [khach-hang-tru-diem.md](khach-hang-tru-diem.md): chọn khách hàng và trừ tích lũy.
- [ghi-chu.md](ghi-chu.md): hộp ghi chú giống gốc và hai chỗ sửa câu chữ.
- [man-hinh-phu-cam-ung.md](man-hinh-phu-cam-ung.md): màn hình phụ và cây giá ở chế độ cảm ứng.
- [man-dot-1.md](man-dot-1.md): màn cảm ứng cho Ghi chú, Tồn kho, Báo cáo, hộp thông báo.
- [man-dot-2.md](man-dot-2.md): đổi mật khẩu, bản quyền, thông tin, sao lưu, phục hồi.
- [man-dot-3.md](man-dot-3.md): người dùng, phân quyền, cấu hình.
- [man-dot-4.md](man-dot-4.md): phần còn mở màn desktop (ĐÃ DUYỆT).
- [chuyen-khoan-coupon.md](chuyen-khoan-coupon.md): ô Chuyển khoản và Coupon trong thanh toán cảm ứng.
- [giam-gia-nhom-khach.md](giam-gia-nhom-khach.md): tự giảm giá theo nhóm khi chọn khách (desktop và cảm ứng).
- [nghiep-vu.md](nghiep-vu.md): quy tắc, phần dùng lại, chỗ bản gốc lệch cần chốt.
- [nghiem-thu.md](nghiem-thu.md): tiêu chí nghiệm thu, kế hoạch, rủi ro.
