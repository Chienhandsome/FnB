# Brief: hai nút Lịch sử ở hộp Mặt hàng, sửa lưới bị ô lọc che

16/12/2026, base `385a712`, chưa commit. Claude sửa trực tiếp (việc nhỏ, không qua agy).

## Đã làm
- `ProductEditDialog`: link "Lịch sử nhập mua hàng" / "Lịch sử xuất bán hàng" thành 2 `FlatButton` (quyền và điều kiện ẩn như cũ).
- `ProductHistoryDialog`: thêm `_grid.BringToFront()`; trước đó lưới dock trước ô lọc nên tiêu đề cột và dòng đầu bị che.

## Đã kiểm
- MSBuild ra thư mục tạm, `Test-Rules.ps1` ĐẠT. Dựng ảnh 96 DPI hai hộp (dòng lịch sử giả): tiêu đề cột hiện, nút đủ chữ. Selftest: chưa chạy.

## Chưa kiểm
- Chưa bấm thử trong app, chưa xem 125% DPI, chưa mở lịch sử bằng dữ liệu thật.
