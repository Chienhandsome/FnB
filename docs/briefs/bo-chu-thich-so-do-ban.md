# Brief: bỏ thanh chú thích màu dưới sơ đồ bàn (16/12)

## Đã làm
- Xóa `Kazuko_FnB.UI/TableMapView.Legend.cs` và mục `Compile` trong csproj; bỏ `BuildLegend()` và `_legend.Invalidate()` trong `TableMapView.cs`.
- `TableMapView` dùng chung nên sơ đồ ở màn Sử dụng dịch vụ và hộp Chuyển/Gộp bàn đều hết chú thích.
- Màu và nhãn góc trên ô bàn giữ nguyên; không đổi cách tính trạng thái bàn.

## Trạng thái "Báo dọn / Dọn dẹp"
- Chiến chốt 16/12: cứ để nguyên (app chỉ đọc `DBAN.TRANGTHAI`, không thêm thao tác dọn bàn).

## Kiểm
- Build MSBuild project UI: 0 lỗi, 3 cảnh báo. `tools/check/Test-Rules.ps1`: ĐẠT.
- Không chạy selftest. Chưa mở app xem màn thật.

## Còn gì
- Chưa commit (base `385a712`, thư mục đang có sẵn thay đổi chưa commit của việc khác).
