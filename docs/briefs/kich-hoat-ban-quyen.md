# Brief: Kích hoạt bản quyền

Ngày 11/12/2026, base `f8c2a50`. Spec `docs/specs/kich-hoat-ban-quyen/index.md` (đã duyệt). Đã commit trên `main`, chưa push.

## Đã làm
- `Services/Licensing/`: `LicenseCodec` (KZ1, ECDSA P-256), `LicenseGate`, `LicenseKeys` (khóa công khai đã dán 11/12).
- `Infrastructure`: `LicenseStore`; `InstallDate` ghi thêm registry và ngày dùng gần nhất.
- Chặn tạo mới ở các service; phiếu cọc và đặt bàn chặn ở hộp thoại (ghi thẳng xuống repository).
- Hai hộp đăng ký (desktop, cảm ứng), hộp thông tin, thanh trạng thái; `UI/LicenseUi.cs`.
- `tools/license/` (`kz-license.exe`): `tao-khoa`, `cap-ma`; không nằm trong slnx và bộ cài.

## Cần Chiến làm
- Đã chạy `tao-khoa` (khóa riêng ở `D:\KazukoKeys\kazuko.key`): sao lưu file và mật khẩu 2 nơi. Chạy `cap-ma` cấp mã cho máy dev để thử kích hoạt.

## Khác spec
- Khóa trống thì không chặn (spec không nói); hiện khóa đã có.
- `Build-Installer.ps1` chưa kiểm khóa trống.
- `BookingEditDialog.cs` đã quá 500 dòng, thêm 1 dòng, chưa tách.

## Đã kiểm
- MSBuild Debug, Release, tool: đạt. `Test-Rules.ps1`: đạt.
- Ký rồi kiểm bằng khóa tạm: mã đúng (kể cả bị xuống dòng) nhận; sửa 1 ký tự, khóa khác, chuỗi rác: từ chối. Mã dài khoảng 177 ký tự.

- Khóa công khai nạp được; logic `LicenseGate` (bản Release, ngày giả): 0 và 29 ngày không chặn, 30 và 400 ngày chặn.
- Dựng ảnh hộp Đăng ký và Thông tin ở bảng màu mặc định: không cắt chữ.

## Chưa kiểm
- Chưa F5, chưa bấm tay, chưa xem 125–150% DPI và hộp cảm ứng. Selftest không chạy.
- Chưa chạy `cap-ma`; chưa thử chặn trên app đang chạy.
- Chưa thử đơn từ điện thoại, AppFood khi bị chặn.
