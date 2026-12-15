# Brief: Nút theo chuẩn ở các màn kho

Spec `docs/specs/nut-chuan-man-kho.md` (Claude tự duyệt §10.1 loại nhẹ, push `065775c`). Làm qua agy, `gemini-4-neon-high`, không chạy selftest.

## Đã làm
- Nhóm 1 `nut-chuan-kho-phieu` (Nhập kho, Xuất khác, Chuyển kho, Kiểm kê): main `35f08fb`, 1 vòng agy. Thêm xanh lá, Sửa xanh dương, Xóa đỏ, In tím, Excel xanh rêu, icon theo `CatalogView.StyleV8`; Làm mới có icon. Sửa chung `Controls/ToolbarFit.cs` để chừa chỗ icon khi nén nút (màn không icon như cũ).
- Nhóm 2 `nut-chuan-kho-ton` (Tồn kho, Tồn nhiều kho, Tồn kho ban đầu): main `392cde1`, 1 vòng agy. In danh sách tím, Excel xanh rêu, Làm mới bỏ `primary` + icon; gắn thêm `ToolbarFit` (khung hẹp nén nút).
- Nhóm 3 `nut-chuan-hoat-dong` (Đặt hàng, Báo giá, Tạm ứng lương, Phiếu thu/chi, Công nợ KH/NCC): main `464e9c1`, 1 vòng agy + 1 lần Claude sửa vặt (thiếu `using Kazuko_FnB.Services` trong selftest). Công nợ chỉ đổi Xuất excel, Làm mới; nút thu/trả nợ giữ cam. Selftest `SelfTest.NutChuanHoatDong.cs`.
- Selftest mới `Diagnostics/SelfTest.NutChuanKho.cs` (470 dòng): màu thật, icon, đổi bảng màu, bề rộng nút.

## Sự cố
- Vòng 1 nhóm 1 bị chặn phạm vi: `POS TAP/Database/DATA.fdb` gốc bị ghi 07:01:25 trong lúc agy chạy; Chiến xác nhận do Chiến mở app. Đã tạo rồi Chiến xóa `agy.stop`.

## Chưa kiểm
- Icon trên nút (công cụ chụp ngoài app không thấy thư mục icon): xem trong app.
- 1366×768 / 125% DPI: hàng 8 nút nhóm 1 có thể chật (agy ghi chú). Selftest chưa chạy.
