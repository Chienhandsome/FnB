# Thẻ Truy cập nhanh theo ảnh mẫu (13/12/2026)

Chiến gửi ảnh mẫu, chọn lấy 3 điểm: đầu thẻ nền cam, ô icon lớn bên trái, mục chữ đậm icon phải. Giữ băng rôn và hàng ô số liệu; không chia lại nhóm.

Đã làm (base d75f68a, chưa commit):
- `Controls/QuickAccessCard.cs`: dải tiêu đề nền màu chính (t.Primary), icon tròn trắng + tên chữ OnPrimary canh trái; ô nền nhạt bên trái với icon nhóm lớn (PNG 96px); hàng chữ Semibold 10pt, icon nhỏ ở mép phải. Thẻ hẹp dưới 320px bỏ ô icon; có ô icon thì xếp một cột (HĐĐT trước 2 cột bị cắt chữ).
- `QuickAccessView.cs`: HeaderColor = Primary, HeaderTextColor = OnPrimary.

Đã kiểm: build đạt, Test-Rules ĐẠT, chụp 1920x1040 và 1366x768 (theme Cam Nắng).
Chưa kiểm: theme khác (tối), bấm tay hover. Selftest không chạy.

Vòng 2 (Chiến 13/12, base acdb86b, chưa commit):
- Icon mục đưa lên trước chữ (icon trần, không ô trắng).
- 5 ô số liệu bấm được, mở chức năng cùng tên trong menu (chỉ khi có quyền): Doanh thu hôm nay → Thống kê doanh thu; Số đơn hôm nay → Quản lý bán hàng; Bàn đang phục vụ → Sử dụng dịch vụ; Tồn kho sắp hết → Tồn kho; Công nợ phải thu → Công nợ khách hàng. Rê chuột: viền đậm màu nhấn, con trỏ bàn tay. Menu truyền qua constructor QuickAccessView (MainForm.cs giữ 500 dòng).
- Kiểm: build ra thư mục tạm (app đang chạy trong VS khóa bin\Debug), Test-Rules ĐẠT, chụp 1920x1040. Chưa bấm thử 5 ô.

Vòng 3 — Chỉnh style theo ảnh mẫu V9 (15/12/2026, base 530392b, chưa commit):
- Giữ nguyên toàn bộ component (ảnh `banner.png`, các nhóm thẻ, icon nhỏ bên trái trước chữ, 5 ô số liệu).
- `QuickAccessCard.cs`: viền ngoài mảnh nhẹ (1.1px), bo góc 10px, dải tiêu đề thu gọn (38px) chữ đậm; bỏ viền ô icon lớn bên trái; các dòng chức năng nền xám trắng phẳng, viền mảnh, tự co chữ nhẹ khi hẹp.
- `StatTile.cs`, `QuickAccessView.cs`: ô thống kê nền trắng phẳng viền mảnh, hộp vuông bo góc màu pastel riêng cho từng icon, nhãn và số căn giữa (số màu Primary, đơn vị chữ thường); riêng ô "Tồn kho sắp hết" nền hồng nhạt + viền/số màu Danger; thu gọn khoảng cách theo Mẫu 1 Chiến duyệt (`pad = top0 = 2*s` cộng lề `8*s` của `_content`, `gap = tileGap = 7*s`, căn thẳng mép phải banner/thẻ/ô số liệu).
- Đã kiểm: MSBuild ĐẠT, Test-Rules ĐẠT, chụp kiểm 1920x1040 và 1366x768 (Cam Nắng, Xanh Biển). Chưa kiểm: chạy F5 bấm hover trực tiếp, selftest không chạy.
