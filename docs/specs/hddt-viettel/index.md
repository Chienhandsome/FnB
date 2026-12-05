# HĐĐT — kết nối Viettel SInvoice

- Trạng thái: **Đã duyệt** (05/12/2026, Chiến: "Duyệt, làm VNPT"); đã làm, chưa thử với tài khoản thật. Brief: `docs/briefs/hddt-4-ncc.md`
- Phần chung: [`hoa-don-dien-tu`](../hoa-don-dien-tu/index.md); quy ước lớp nhà cung cấp: [`nha-cung-cap.md` §5](../hoa-don-dien-tu/nha-cung-cap.md).

## Bối cảnh
Tài liệu: `tailieu_mo_ta_webservice_hoadondientu_doitac_v2.50_public`. REST JSON. Tài khoản Viettel mặc định **bị chặn gọi API**: người dùng phải bật cho phép trên web SInvoice. Viettel xử lý bất đồng bộ: số hóa đơn có thể trả rỗng, tra lại sau 30–90 giây.

## Mục tiêu
Có tài khoản SInvoice đã bật API, ký HSM/CloudCA trên máy chủ Viettel → nhập vào → xuất được hóa đơn máy tính tiền, tra lại, tải PDF, lập thay thế.

## Phạm vi
- Làm: 8 hàm của `IEInvoiceProvider`, xác thực bằng token (`/auth/login`).
- KHÔNG làm: API Key (cần công ty đăng ký ứng dụng với Viettel), ký USB Token, điều chỉnh, hủy, hóa đơn nháp.

## Máy chủ
| | Địa chỉ gốc |
|---|---|
| Thật | chưa có trong tài liệu (câu hỏi mở 1) |
| Thử (`--hddt-may-thu`) | `https://api-vinvoice.viettel.vn/services/einvoiceapplication/api/` |

Vì chưa rõ địa chỉ thật, Viettel có thêm ô "Địa chỉ API" (mặc định điền địa chỉ trên, sửa được) cho tới khi Viettel xác nhận.

## Ô cấu hình (`Fields`)
| Key | Nhãn | Bắt buộc | Bí mật | Ghi chú |
|---|---|---|---|---|
| `url` | Địa chỉ API | có | | mặc định như bảng trên |
| `user` | Tên đăng nhập | có | | |
| `password` | Mật khẩu | có | có | |
| `taxCode` | Mã số thuế bên bán | có | | `supplierTaxCode` |
| `templateCode` | Mẫu số | có | | ví dụ `1/001` hoặc `1` (§5.5 chung) |
| `symbol` | Ký hiệu | có | | ví dụ `C26MAA` |

Hướng dẫn trong màn cấu hình: "Đăng nhập web SInvoice → Quản lý tài khoản → bật cho phép gọi API".

## File phần
- [`nghiep-vu.md`](nghiep-vu.md): ánh xạ hàm, dựng JSON, trạng thái, lỗi.
- [`nghiem-thu.md`](nghiem-thu.md): acceptance criteria, kế hoạch, câu hỏi mở.
