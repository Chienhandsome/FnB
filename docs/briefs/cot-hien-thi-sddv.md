# "Cột hiển thị" ở Sử dụng dịch vụ mở hộp chọn cột (13/12/2026)

Chiến báo: màn Sử dụng dịch vụ (lưới chi tiết hóa đơn và lưới mặt hàng) vẫn là menu con ô tích, các màn khác đã đổi sang hộp "Chọn cột hiển thị" (xem bo-goc-cot-hien-thi.md).

Đã làm (base 2c8e683, chưa commit):
- `ServiceOrderView.GridMenu.cs`, `ServiceOrderView.PickerMenu.cs`: "Cột hiển thị" gọi `ColumnChooserDialog.Attach`. Thiếu quyền xem giá thì khóa cột giá (`SetLockedColumns`: colPrice/colDisc/colAmount; colProdPrice) như trước là ẩn khỏi menu. Bỏ hàm `IsPriceColumn` không còn dùng.
- Không còn chỗ nào dựng menu con ô tích cho cột (grep CheckOnClick).

Đã kiểm: build (ra thư mục tạm vì app đang chạy trong VS), Test-Rules ĐẠT.
Chưa kiểm: bấm thử trên màn, trường hợp tài khoản không có quyền xem giá. Selftest không chạy.
