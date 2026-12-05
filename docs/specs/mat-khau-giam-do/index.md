# Mật khẩu giảm đồ

- Trạng thái: **ĐÃ DUYỆT, ĐÃ CODE** (05/12/2026, Chiến duyệt cả H1–H3 theo đề xuất). Chờ Chiến thử.

## Bối cảnh

App gốc có cấu hình "Giảm đồ, xóa đồ nhập mật khẩu" (`NhapMatKhauGiamDo`). Bật lên thì mỗi lần giảm, xóa, chuyển món phải nhập mật khẩu `PasswordGiamDo`.

App viết lại chưa có hộp nhập (P9 trong [su-dung-dich-vu.md](../su-dung-dich-vu.md) để sau):
- Bật cấu hình thì **không giảm, không xóa món được** ở Sử dụng dịch vụ và Quản lý bán hàng.
- **Chuyển món sang bill khác lại không hỏi gì** (app gốc có hỏi).

Dữ liệu mẫu: `NhapMatKhauGiamDo` = 0, `PasswordGiamDo` rỗng, `ChoPhepThayDoiHoaDonSauKhiInTamTinh` = 30, `KhongDuocGiamDoSauKhiInPhaChe` = 30.

## Mục tiêu

Bật cấu hình thì dùng được như app gốc: nhập đúng mật khẩu mới giảm, xóa, chuyển món. Tắt cấu hình thì không đổi gì.

## Phạm vi

Làm: hộp nhập mật khẩu; hỏi mật khẩu ở Sử dụng dịch vụ và Quản lý bán hàng; che ô "Mật khẩu" trong màn Cấu hình.

Không làm: đổi cấu trúc DB; băm mật khẩu; màn bán hàng cảm ứng riêng; tablet; Trả đồ (app gốc không hỏi); nhập lý do, lưu vết, quyền (giữ nguyên).

## File phần

- [nghiep-vu.md](nghiep-vu.md): thao tác nào hỏi, thứ tự kiểm, cách so mật khẩu. Căn cứ mã gốc.
- [giao-dien.md](giao-dien.md): hộp nhập mật khẩu, ô cấu hình.
- [nghiem-thu.md](nghiem-thu.md): tiêu chí nghiệm thu, kế hoạch, câu hỏi mở.
