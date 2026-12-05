# HĐĐT — kết nối VNPT Invoice

- Trạng thái: **Đã duyệt** (05/12/2026, Chiến: "Duyệt, làm VNPT"); đã làm, chưa thử với tài khoản thật. Brief: `docs/briefs/hddt-vnpt.md`
- Phần chung: [`hoa-don-dien-tu`](../hoa-don-dien-tu/index.md); quy ước lớp nhà cung cấp: [`nha-cung-cap.md` §5](../hoa-don-dien-tu/nha-cung-cap.md).

## Bối cảnh
Phần chung HĐĐT đã xong với bộ giả lập; VNPT đang là lớp "(chưa hỗ trợ)". Tài liệu: API SaaS (5 file PDF) + Postman `pos-api` trong `D:\DownLoad\hoadondientu\`. VNPT có máy thử công khai.

## Mục tiêu
Có tài khoản VNPT (user, mật khẩu, Client-Id, chứng thư HSM/Eseal) → nhập vào màn cấu hình → xuất được hóa đơn máy tính tiền, tra lại, tải PDF, lập thay thế.

## Phạm vi
- Làm: đủ 8 hàm của `IEInvoiceProvider` cho **hóa đơn máy tính tiền** (`pos-api`), ký trên máy chủ (HSM hoặc Eseal).
- KHÔNG làm: ký USB Token/SmartCA ở máy khách (luồng `create-and-hash`), hóa đơn thường (`invoice-api`), điều chỉnh, hủy, gửi email.

## Máy chủ
| | Địa chỉ gốc |
|---|---|
| Thật | `https://api-hst.vnpt-invoice.com.vn` |
| Thử (`--hddt-may-thu`) | `https://api-hst-dev.vnpt-invoice.com.vn` |

Ba nhóm đường dẫn: `/admin-api`, `/pos-api` (dùng), `/invoice-api` (không dùng).

## Ô cấu hình (`Fields`)
| Key | Nhãn | Bắt buộc | Bí mật | Ghi chú |
|---|---|---|---|---|
| `user` | Tên đăng nhập | có | | |
| `password` | Mật khẩu | có | có | |
| `clientId` | Client-Id | có | có | VNPT cấp riêng từng đơn vị |
| `taxCode` | Mã số thuế bên bán | có | | |
| `certType` | Loại chữ ký (HSM/ESEAL) | có | | mặc định `HSM` |
| `certSerial` | Serial chứng thư | có | | `TestConnection` gợi ý danh sách |

## File phần
- [`nghiep-vu.md`](nghiep-vu.md): từng hàm gọi API nào, dựng nội dung, đọc kết quả, ánh xạ trạng thái, phân loại lỗi.
- [`nghiem-thu.md`](nghiem-thu.md): acceptance criteria, kế hoạch implement, câu hỏi mở.
