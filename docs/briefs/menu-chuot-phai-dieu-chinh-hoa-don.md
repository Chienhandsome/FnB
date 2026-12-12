# Brief: menu chuột phải bảng Quản lý / Điều chỉnh hóa đơn (12/12/2026)

Base `6b594f3`. Chưa commit.

## Đã làm
- `SalesManageView.Actions.cs` (`WireEvents`): gắn `DetailGridMenu` cho lưới danh sách hóa đơn (trái) và lưới mặt hàng (phải).
  Menu: Sao chép ▸, Cột hiển thị ▸, Refresh, Tìm kiếm (mờ), In danh sách, Tự động dãn cột, Thuộc tính (mờ).
- Refresh gọi `OnReloadClicked` nên vẫn hỏi bỏ thay đổi chưa lưu như nút Làm mới.
- Dùng chung cho cả hai menu Quản lý bán hàng và Điều chỉnh hóa đơn (một form).

## Đã kiểm
Build đạt; Test-Rules ĐẠT.

## Chưa kiểm
Bấm tay (nháy phải hai lưới, Cột hiển thị, In danh sách); chưa có mục Thuộc tính cho hóa đơn; chưa đối chiếu menu gốc của form QuanLyBanHangNhaHang; selftest chưa chạy.
