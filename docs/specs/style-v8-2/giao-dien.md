# Giao diện: Style V8 phần 2

Màu, chữ, bo góc dùng token và helper đã có (`ThemeTokens`, `Draw.Mix`, `Draw.Rounded`, `AppFonts`, `IconCatalog`); không hard-code màu, cỡ chữ (quy tắc `Test-Rules`).

## 1. Dải tab chi tiết (P1)

Áp cho `Controls/ThemedTabControl.cs`, nên mọi nơi dùng nó (24 chỗ, có dải "Thông tin / Báo giá / Đặt hàng…" dưới danh mục) đổi theo.

- Tab là ô bo góc trên 6px × DPI, cách nhau 4px, giống [dải tab màn chính](../style-v8/giao-dien-them.md) nhưng thấp hơn (cao 30px × DPI).
- Tab đang mở: nền `Surface`, chữ `AppFonts.Bold`, vạch `Primary` 3px trên đỉnh, che đường kẻ dưới.
- Tab khác: nền `Draw.Mix(Surface, Primary, 0.12f)`, chữ `TextMuted`; rê chuột pha thêm về `Surface`.
- Đường kẻ dưới dải: màu `Border`.
- Tràn: không dùng mũi tên ◂▸ của Windows. Tab co đều tới mức tối thiểu đọc được (64px × DPI, cắt chữ "…", tooltip đủ tên); vẫn không đủ thì hiện nút "»" cuối dải mở danh sách tab ẩn.
- Giữ nguyên: thứ tự tab, phím tắt, sự kiện `SelectedIndexChanged`, tab ẩn/hiện theo quyền.

## 2. Lưới trống (P2)

Trong `ThemeApplier.ApplyGrid` (một chỗ, mọi lưới có):

- Khi lưới không có dòng nào (`Rows.Count == 0`, kể cả khi đã lọc), vẽ giữa vùng dữ liệu: icon `IconCatalog.Named("document")` 48px × DPI mờ 40%, dưới là "Chưa có dữ liệu" chữ `TextMuted`.
- Lưới đang cho nhập dòng mới (`AllowUserToAddRows`) không vẽ.
- Lưới nhỏ (vùng dữ liệu cao dưới 90px × DPI): chỉ vẽ chữ, không icon.
- Chữ có thể đổi theo lưới qua thuộc tính gắn (vd. "Không tìm thấy kết quả" khi ô Lọc có chữ); mặc định như trên.

## 3. Khối tổng màn thống kê (P3)

Màn `RevenueReportView` (Thống kê doanh thu), 3 khối DOANH THU / HÌNH THỨC THANH TOÁN / THU CHI và dải TỔNG THỰC THU:

- Mỗi khối là `CardPanel` (bo 8px, nền `Surface`, viền `Border`), cách nhau 8px × DPI.
- Tiêu đề khối: chữ `Primary` đậm, có icon 16px bên trái (`statistics`, `money`/`safe`, `debt` hoặc icon gần nhất có sẵn).
- Giá trị: căn phải, `AppFonts.Bold`, cỡ chữ +1 so với nhãn. Dòng tổng (TỔNG DOANH THU) cỡ +2, màu `Primary`.
- Dải TỔNG THỰC THU: thẻ nền `Draw.Mix(Surface, Primary, 0.10f)`, số tiền cỡ +4 đậm.
- Không đổi công thức, nhãn, thứ tự dòng.
- Các màn báo cáo khác có khối tổng giống vậy: agy chỉ **liệt kê** (tên file, tên khối), không sửa.

## 4. Thanh cuộn mảnh cho lưới (P4)

- Áp cho `DataGridView` đi qua `ThemeApplier.ApplyGrid`, trừ lưới đánh dấu bỏ qua (`Tag` chứa "native-scroll").
- Thanh dọc/ngang rộng 10px × DPI, nền trong suốt, con trượt bo tròn màu `Draw.Mix(Surface, TextMuted, 0.35f)`, rê chuột/kéo đậm lên `TextMuted`.
- Cách làm gợi ý: giữ thanh cuộn gốc của lưới nhưng che bằng control tự vẽ đặt đè, đồng bộ qua `FirstDisplayedScrollingRowIndex` / `HorizontalScrollingOffset` và sự kiện `Scroll`. agy được chọn cách khác nếu nêu lý do.
- Phải giữ: cuộn bằng bánh xe, kéo con trượt, bấm vùng trống để nhảy trang, phím PageUp/PageDown, cuộn khi kéo chọn nhiều dòng, cột cố định (`Frozen`).
