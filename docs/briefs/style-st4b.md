# ST4b: ô ngày giờ theo theme

- Base: `3e26945`. Đã commit, push `main` (Chiến duyệt 05/12).
- Spec: `specs/style-chung.md` ST4 (`TimeBox` thay `DateTimePicker`).

## Đã làm
- `Controls/TimeBox.cs` mới: giờ hoặc ngày giờ, có ô tích, ↑/↓ đổi phần đang đứng, F4 mở lịch; gõ "8", "830", "8:30".
- Thay hết `DateTimePicker` bằng `TimeBox`/`DateBox`: đặt bàn, lịch đặt phòng, khu vực, ca làm việc, sửa chữa, thưởng phạt, phiếu thu, form động.
- `FieldFrame`: ô bị khóa pha xám, chừa được chỗ bên trái. `DateBox`: ô hẹp thu nút lịch, nhận F4 / Alt+↓.
- `ThemeApplier` đổi màu cho `DateBox`/`TimeBox`; selftest ST4-3 cấm thêm `DateTimePicker`.

## Đã kiểm
- Build x86 đạt. Selftest 1819/0 (5,5 phút, bản copy CSDL mẫu).
- Script riêng cho `TimeBox`: 14/14 (lần đầu 13/14, "830" không nhận, đã sửa).
- Chụp ngoài màn hình: các hộp ở 96 DPI, phiếu thu ở 125%, lịch đặt phòng hai bảng màu.

## Chưa kiểm
- Chưa bấm tay (lịch xổ, F4, phím ↑/↓ thật).
- Ô giờ ở hộp Khu vực chỉ chụp rời đúng cỡ (nhóm giá theo giờ đang tắt trong CSDL mẫu).
- Hộp đặt bàn ở 125% chưa chụp.

## Thấy thêm (đã sửa ở `sua-hop-dat-ban.md`)
- Hộp đặt bàn: `SplitContainer` Fill thêm sau cùng không `BringToFront` nên chiếm cả thân hộp, phần trên bị thanh nút và khối thông tin đè lên (đo vị trí; có từ trước ST4b).
