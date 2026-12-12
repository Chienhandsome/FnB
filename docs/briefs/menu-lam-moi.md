# Brief: đổi mục "Refresh" trong menu chuột phải thành "Làm mới" (12/12/2026)

Base `2096b98`. Chưa commit.

## Đã làm
- 30 mục `AddItem("Refresh")` → "Làm mới" ở 21 file: `DetailGridMenu` (mọi lưới chỉ-xem), các menu lưới/cây của Danh mục (`CatalogView*`), Khách đặt hàng, Ghi chú dòng, chọn món (`ServiceOrderView.PickerMenu`), sơ đồ bàn (`TableMapView.Menu`).
- Gốc ghi "Refresh"; đổi để đồng nhất tiếng Việt như nút "Làm mới" (Chiến yêu cầu 12/12).
- Selftest sửa theo: `SelfTest.Dem0412.D.cs:102`, `SelfTest.cs` dòng 772/774 (Khách đặt hàng), 3556 (menu Hóa đơn hủy), 3591 (nút Hóa đơn hủy: lẽ ra phải sửa từ nhóm 5 khi đổi nút thành "Làm mới").

## Đã kiểm
Build đạt; Test-Rules ĐẠT.

## Chưa kiểm
Bấm tay các menu; selftest chưa chạy (Chiến chạy tối 12/12).
