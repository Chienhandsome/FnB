# Brief: Sử dụng dịch vụ, vẽ lại ô bàn

- Base `29574ac`. Patch, chưa commit. Chiến duyệt đề xuất 07/12 ("làm luôn").
- Lỗi cũ: chữ dồn lên trên, dòng "11:35 • Đang sử dụng" bị cắt, bàn đang dùng nhạt gần như bàn trống, ô cố định để thừa khoảng trống bên phải.
- Ô bàn tách ra `TableTileButton.cs`: tên bàn to (1,3 lần) canh giữa; nhãn góc trên trái như app gốc (thời gian đã ngồi "4h 15'" nền Danger; "Tạm tính", "Đặt", "Báo dọn", "Dọn dẹp", "Sửa chữa" nền màu trạng thái); dòng phụ ngắn ("vào 11:35", tên khách đặt, "Trống"); ghi chú bill khi bật `HienThiGhiChuTrenGiaoDienBan`. Ô thấp thì bỏ nhãn và dòng phụ, tên luôn còn.
- `ResolveTileColors`: nền pha 42% màu trạng thái (trước 24%), viền đúng màu trạng thái; bàn trống nền trắng, tên nhạt. Màu từ token: đang dùng Primary, tạm tính Info, đặt Accent, dọn Success, sửa Danger.
- Ô giãn đều theo bề rộng cột sơ đồ (`FitTiles`), cỡ tối thiểu vẫn theo `KichThuocHienThiOGiaoDienDichVu`.
- Dòng chú thích màu dưới sơ đồ (`TableMapView.Legend.cs`), tự xuống dòng.
- Đã kiểm: build, Test-Rules, chụp ngoài màn 1900×820 và 1366×640 ở 96 DPI.
- Chưa kiểm: 125% DPI; bàn tạm tính / đặt / dọn / sửa (dữ liệu thử chỉ có bàn đang dùng và trống); theme Matcha và Xanh Biển (Primary gần Success / Info nên hai trạng thái có thể khó phân biệt); selftest chưa chạy.
- Ở cột hẹp nhất (200px) dòng chú thích chiếm 3 dòng.
