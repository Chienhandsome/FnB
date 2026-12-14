# Brief: Thu gọn cột nút giữa Sử dụng dịch vụ (icon trên chữ)

Base `67bec37` (chưa commit). Đã gửi mẫu [de-xuat-cot-nut-sddv.png](../../temp/de-xuat-cot-nut-sddv.png), Chiến duyệt 14/12.

## Đã làm
- Mở rộng [FlatButton.cs](../../Kazuko_FnB/Kazuko_FnB.UI/Controls/FlatButton.cs) thêm thuộc tính `IconAboveText` (mặc định `false`, không ảnh hưởng nút khác): vẽ icon căn giữa phía trên chữ; nếu chữ có cụm phím tắt `(F10)/(F11)/(F9)` thì tự tách xuống dòng nhỏ ngay dưới tên nút (giữ nguyên thuộc tính `Text`), căn giữa khít theo chiều cao chữ thật để không tràn mép dưới.
- Cập nhật cột nút giữa trong [ServiceOrderView.ActionColumn.cs](../../Kazuko_FnB/Kazuko_FnB.UI/ServiceOrderView.ActionColumn.cs) và [ServiceOrderView.Compact.cs](../../Kazuko_FnB/Kazuko_FnB.UI/ServiceOrderView.Compact.cs):
  - Bật `IconAboveText = true` (`IconSize = 14`) cho 10 nút có icon (trừ `Khác ▾`), cỡ chữ gọn (`8.2pt` hẹp / `8.5pt` rộng), chiều cao `42px` nút 1 dòng và `54px` cho 3 nút có phím tắt 2 dòng (96 DPI), đo bề rộng theo dòng dài nhất không cộng chiều ngang icon.
  - Áp màu vai trò theo **Phương án B** (Chiến chốt 14/12, dùng token `ThemeTokens`): Chuyển/Gộp/Tách bàn, `% theo nhóm`, `Khác ▾` = `neutral` (xám xanh); `<< Thêm` = `add` (xanh lá); `Giảm >>`, `Thanh toán` = `primary` (cam chủ đạo); `Xóa` = `danger` (đỏ đậm); `In chế biến` = `print` (tím); `Thống kê` = `edit` (xanh dương).
  - Bề rộng cột nút giảm từ `~179px` xuống `~105px` (125% DPI; ~`84px` ở 96 DPI), vẫn gọn 1 cột dọc.
- Tăng chiều rộng mặc định ban đầu cho pane sơ đồ bàn bên trái trong [ServiceOrderView.cs](../../Kazuko_FnB/Kazuko_FnB.UI/ServiceOrderView.cs) (`PlaceMainSplit`): mức tối thiểu tăng từ `200/300` → `284/368` (96 DPI), giảm phần chừa phải từ `1110` → `1030`, tỷ lệ màn rộng `0.30` → `0.33`.

## Kiểm
- MSBuild (Debug, cấu hình mặc định): ĐẠT (0 lỗi).
- `tools/check/Test-Rules.ps1`: ĐẠT (0 vi phạm).
- Đã chụp và soát ảnh thực tế `preview.service` ở 125% DPI (`1360×760`) trên Cam Nắng và Xanh Biển: icon căn giữa trên chữ, `(F10)/(F11)/(F9)` hiển thị trọn vẹn không bị cắt, cột nút gọn 1 cột, pane bàn trái rộng hơn (hiện đủ các tab khu vực).

## Chưa kiểm / còn lại
- Chưa chạy selftest (theo quy định không tự chạy).
- Chưa test tay mở/chuyển/tách/thanh toán bàn trực tiếp trên máy sau khi đổi cột nút.
