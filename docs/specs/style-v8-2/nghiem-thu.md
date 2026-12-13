# Nghiệm thu: Style V8 phần 2

Kiểm mặc định là build + `Test-Rules` + ảnh `--render-screen` / `--render-main` (theme Cam Nắng và Xanh Biển). Selftest chỉ viết, không chạy khi Chiến chưa cho.

## Tiêu chí

| # | Tiêu chí | Cách kiểm |
|---|---|---|
| P1-1 | Dải tab chi tiết ở danh mục khách hàng: tab bo góc, tab mở nền trắng chữ đậm có vạch màu chính | ảnh `catalog:DKHACHHANG` |
| P1-2 | Hết mũi tên ◂▸; 9 tab vừa cửa sổ 1366 px hoặc có nút "»" | ảnh khung 1366×768 |
| P1-3 | Đổi tab bằng chuột vẫn nạp đúng dữ liệu tab đó | bấm tay |
| P2-1 | Lưới không có dòng hiện icon + "Chưa có dữ liệu"; có dòng thì không hiện | ảnh danh mục trống / có dữ liệu |
| P2-2 | Lưới cho nhập dòng mới không hiện chữ | ảnh hộp Mặt hàng (lưới định lượng) |
| P3-1 | 3 khối tổng Thống kê doanh thu là thẻ bo góc, số căn phải đậm; số liệu y hệt trước | ảnh `--render-main` tab Thống kê doanh thu, so số với ảnh trước |
| P3-2 | Có danh sách các màn báo cáo khác có khối tổng | brief |
| P4-1 | Lưới dài: thanh cuộn mảnh theo theme, không còn thanh xám | ảnh danh mục mặt hàng |
| P4-2 | Bánh xe, kéo con trượt, PageUp/PageDown, kéo chọn nhiều dòng vẫn cuộn | bấm tay |
| Chung | Đổi theme lúc chạy: 4 phần đổi màu theo | ảnh 2 theme |

## File chạm tới (dự kiến)

- P1: `Controls/ThemedTabControl.cs` (có thể tách `ThemedTabControl.Paint.cs`).
- P2: `ThemeApplier.cs` hoặc file mới `Controls/GridEmptyState.cs`.
- P3: `RevenueReportView.cs` (đã 1162 dòng: phần mới đặt ở file partial `RevenueReportView.Cards.cs`).
- P4: file mới `Controls/GridScrollBars.cs`, gắn trong `ThemeApplier.ApplyGrid`.
- Selftest mới: `Diagnostics/SelfTest.StyleV8.P*.cs` (không chạy).

## Rủi ro

- P1 đổi cách vẽ cho 24 nơi; tab có icon hoặc ẩn/hiện động có thể lệch. Agy phải chụp ít nhất 3 màn dùng tab khác nhau.
- P2: lưới đang tải dữ liệu nền có thể chớp chữ "Chưa có dữ liệu" trong lúc chờ. Chấp nhận được; nếu thấy rõ thì thêm cờ đang tải.
- P4: che thanh cuộn gốc dễ lệch khi đổi DPI, khi lưới bị co; lỗi ở đây làm người dùng không cuộn được. Mỗi lưới có lối thoát `Tag="native-scroll"`.
