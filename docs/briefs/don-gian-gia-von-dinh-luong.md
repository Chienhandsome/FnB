# Brief: Đơn giản hóa Tính lại giá vốn / Xuất lại định lượng (spec `docs/specs/don-gian-gia-von-dinh-luong.md`)

Cập nhật 30/11/2026. Code `786ea81` trên `main` (agy 1 vòng, base `5305558`). Issue #70.

## Đã làm
- Hai chức năng thành hộp modal mở bằng `ScreenFactory.TryOpen`: `CostRecalcDialog` (Thực hiện/Thoát, tiến độ, đồng hồ, báo "xong" rồi đóng; lỗi không báo xong) và `MaterialRegenDialog` (Từ/Đến bắt buộc, Mật khẩu của chính tài khoản đăng nhập, hộp Có/Không mặc định Không, dòng tồn âm trong thông báo "xong").
- `MaterialRegenService.CheckPassword` (so Ordinal với `UserAdminRepository.GetPassword`). Bỏ đuôi `6666`, ô Cửa hàng, Xem trước, XACNHAN.
- Xóa `CostRecalcView`, `MaterialRegenView`, `ConfirmMaterialRegenDialog`, `MaterialRegenPreviewForm`. Thuật toán giá vốn/định lượng không đổi.
- Selftest 1595 (sau khi bỏ 7 ca cũ theo spec) → 1608, 0 lỗi.

## Còn lại / chưa kiểm
- Chiến bấm thử trên bản sao DB (xem issue #70), kể cả tài khoản không phải admin có quyền Sửa.
- Chưa đo hiệu năng DB lớn; DB mẫu không có hóa đơn nên chưa đối chiếu số với app gốc; chưa kiểm 125% DPI; ảnh hộp một theme.
- Chưa mở app gốc để chụp hộp gốc (chỉ suy từ `layout.xml`).
