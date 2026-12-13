# Icon cho cột nút màn Sử dụng dịch vụ (13/12/2026)

Chiến yêu cầu thêm icon cho các nút cột thao tác giữa (trừ "Khác").

Đã làm (base 2c8e683, chưa commit), `ServiceOrderView.ActionColumn.cs`:
- `SetActionIcons`: Chuyển bàn (synchronize), Gộp bàn (link), << Thêm (plus), Giảm >> (minus), Xóa (delete_row), % theo nhóm (pie_chart), In chế biến (print), Thanh toán (money_transfer), Thống kê (statistics); icon 16px trước chữ.
- `ArrangeActions` cộng chỗ cho icon khi đo bề ngang nút; trần bề ngang 128 → 156 (gọn 108 → 132) để chữ không bị cắt.

Đã kiểm: build (thư mục tạm, app đang chạy trong VS), Test-Rules ĐẠT, chụp preview.service.
Chưa kiểm: màn hẹp chế độ gọn / hai cột nút, icon khi nút bật (ảnh chụp lúc chưa chọn bàn nên nút mờ). Selftest không chạy.
