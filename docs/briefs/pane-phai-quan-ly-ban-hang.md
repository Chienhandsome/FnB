# Hiện khung phải khi chưa chọn hóa đơn — 16/12/2026

Chiến yêu cầu: Quản lý bán hàng và Điều chỉnh hóa đơn mở ra phải thấy đủ các pane bên phải.

## Đã làm (base `79d4e51`, chưa commit)
- Xóa `SalesManageView.NoBill.cs` (lớp phủ "Chọn một hóa đơn…"), bỏ khỏi `.csproj` và `SalesManageView.Render.cs`.
- Chưa chọn phiếu: khung phải hiện đủ, ô trống, nút mờ (quyền bật/tắt giữ nguyên ở `OrderModePolicy`).

## Đã kiểm
- Build MSBuild ra thư mục tạm, `Test-Rules.ps1` đạt. Không chạy selftest.
- `--render-screen preview.salesmanage` / `preview.billadjust` trên bản chép DB gốc: đủ khung.

## Còn lại (chờ Chiến trả lời, chưa làm)
- Trạm chế biến mặc định: món nhóm chưa gán trạm có in ra trạm này không; trạm này in ra máy nào.
- Hộp cảnh báo chưa có trạm: nút "Mở cấu hình" và "Đóng".
