# Nút chuông báo đơn AppFood (13/12/2026)

Chiến yêu cầu: thêm nút chuông trên thanh tiêu đề để nhận thông báo đơn AppFood, bỏ nhấp nháy mục menu.

Đã làm (base 056e309, chưa commit):
- `Controls/AppBar.Bell.cs` (mới): nút chuông giữa chip người dùng và Đăng xuất; huy hiệu số đơn Mới (trắng), đỏ khi có đơn quá hạn hoặc mất kết nối; chỉ mất kết nối thì chấm đỏ; rê chuột hiện gợi ý; bấm mở tab AppFood.
- `AppBar.cs` thành partial, nối Hit/Paint/MouseUp/Dispose.
- `MainForm.AppFood.cs`: bỏ nhấp nháy và số đếm trên mục menu; cập nhật chuông mỗi giây (quét đơn 10 giây như cũ). Chuông chỉ hiện khi có menu AppFood.
- Spec `docs/specs/appfood/giao-dien.md` §3 sửa theo.

Đã kiểm: build đạt, Test-Rules ĐẠT, vẽ thử AppBar 4 trạng thái (0 đơn, 3 đơn, 12 đơn quá hạn, mất kết nối).
Chưa kiểm: chạy app thật có đơn AppFood, bấm chuông mở tab, gợi ý khi rê chuột. Selftest không chạy.
