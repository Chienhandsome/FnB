# Brief: Sửa lỗi chồng chữ và khối đen của ST4 (Cấu hình hệ thống)

- Lỗi do chính ST4 ([`style-st4.md`](style-st4.md)): Chiến báo 02/12 màn Cấu hình toàn hệ thống chữ chồng chữ, có khối đen (nhiều trang).
- **Đã push `6611be5` lên main** (base 329cda9). Claude viết trực tiếp, Chiến duyệt ảnh và cho push 02/12.
- Nguyên nhân: `ButtonBase` đặt cờ `ControlStyles.Opaque` nên .NET không bao giờ tô nền hộ. `ThemedCheckBox`/`ThemedRadioButton` (ST4) chỉ vẽ ô và chữ, không tô nền, nên chữ cũ còn lại khi đổi trang hay vẽ lại. Selftest ST4-1 chụp bằng `DrawToBitmap` (đường WM_PRINT khác với vẽ thật WM_PAINT) nên không bắt được.
- Sửa: `ToggleDrawing.Paint` tô nền đặc (`OpaqueBack`: nền của chính nó nếu đặc, không thì của cha gần nhất, không có thì nền theme) ngay đầu hàm vẽ; thêm `AllPaintingInWmPaint | OptimizedDoubleBuffer`. Ca mới ST4-5: vẽ lên nền hồng bẩn rồi kiểm nền bị tô sạch.
- Kiểm: build 0 lỗi, 0 cảnh báo mới; selftest 1697/0 → 1698/0. Chụp bằng cửa sổ thật (CopyFromScreen, không DrawToBitmap) cả 14 trang Cấu hình ở Cam Nắng và Xanh Biển: sạch. Bản trước ST4 sạch, bản ST4 tái hiện đúng lỗi.
- Chưa kiểm: đổi trang liên tục nhanh và cuộn trang dài bằng tay; các màn khác có `ThemedCheckBox` (khoảng 30 màn).
- Bài học: ca selftest cho control tự vẽ phải kiểm cả đường vẽ thật (vẽ lên nền bẩn), không chỉ DrawToBitmap.
