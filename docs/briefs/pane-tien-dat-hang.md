# Brief: Pane "Tiền" trong Đặt hàng - Thêm mới

Yêu cầu: [yeu-cau-14-12-toi.md](../work/yeu-cau-14-12-toi.md) mục "Pane Tiền" (14/12).

## Đã làm (Claude, chưa commit)
- Patch `D:\fnb-claude\patches\pane-tien-dat-hang.patch` (base `f124920`).
- File mới `BookingEditDialog.MoneyPane.cs` (chuyển `BuildMoneyPanel`, `SetupMoneyBox`, `SetupPercentBox` ra khỏi file chính, file chính ngắn đi ~63 dòng).
- Thẻ `CardPanel` + `PaneHeaderStrip` "Tiền", đặt sát cột trái (x = 742), khung co theo nội dung; nhãn đậm canh phải; ô số cùng cỡ, ô % rộng hơn, dấu "%" sát ô; ô tính sẵn (Tiền hàng, Thuế, Tổng cộng) nền nhạt theo token thay vì xám khóa; Tổng cộng chữ 12 đậm màu chính.
- Nút Xóa chuyển về cạnh "Tạo mới" (cách 18px), không còn lơ lửng dưới khung.
- Sự kiện `ValueChanged` và công thức tiền giữ nguyên.

## Kiểm
- Build đạt; Test-Rules ĐẠT. Ảnh trước/sau.

## Còn lại / chưa kiểm
- Chưa bấm tay nhập giảm giá %/tiền, thuế, phí vận chuyển; chưa xem 1366×768 và theme tối.
