# Brief: mật khẩu giảm đồ

05/12/2026, base `be1f65b`. Spec: `docs/specs/mat-khau-giam-do/` (Chiến duyệt cả H1–H3). Đã push lên `main`.

## Đã làm
- Services: `TableService.ReducePassword.cs`; `ReduceLineQty`, `SetLineQty`, `DeleteLine`, `TransferItem` nhận mật khẩu và kiểm lại. Bật mật khẩu thì Xóa không bị chặn bởi in tạm tính.
- UI: `Dialogs/ReducePasswordDialog.cs` (bàn phím số), nối vào Sử dụng dịch vụ và Quản lý bán hàng; màn Cấu hình che ô `PasswordGiamDo`; `--render-screen preview.reducepass`.
- Chuyển món sang bill khác nay cũng hỏi (trước không hỏi).
- Selftest: sửa ca cũ, thêm `SelfTest.ReducePassword.cs` (5 ca).

## Đã kiểm
- Build x86 (Rebuild): 0 lỗi.
- Script thử riêng trên bản chép DB: 29/29 (bấm nút ở hai màn, hộp thật, ô cấu hình, luật in tạm tính, in bếp, thiếu quyền).
- Chụp hộp ở 125%.
- Selftest: 1819 đạt, 0 lỗi (5,6 phút), gồm 5 ca MKGD mới.

## Còn / chưa kiểm
- Chưa thử: hộp ở 100%; nút Đặt số lượng trên màn (mới thử qua Services); hộp đăng nhập lại nối tiếp hộp mật khẩu.
- Chưa mở app gốc chạy thử. Chiến chưa bấm thử.
