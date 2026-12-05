# HĐĐT — kết nối MobiFone Invoice

- Trạng thái: **Đã duyệt** (05/12/2026, Chiến: "Duyệt, làm VNPT"); đã làm, chưa thử với tài khoản thật. Brief: `docs/briefs/hddt-4-ncc.md`
- Phần chung: [`hoa-don-dien-tu`](../hoa-don-dien-tu/index.md); quy ước lớp nhà cung cấp: [`nha-cung-cap.md` §5](../hoa-don-dien-tu/nha-cung-cap.md).

## Bối cảnh
Tài liệu: API MobiFone Invoice v4.7 (NĐ 70) + `note.txt`. REST JSON, mỗi đơn vị một địa chỉ riêng. **Không có trường khóa chống trùng rõ ràng** như các bên khác: spec dùng `sdhang` (số đơn hàng) làm khóa và tra theo ngày (câu hỏi mở 1). Vì vậy MobiFone làm **cuối cùng**.

## Mục tiêu
Có tài khoản MobiFone Invoice (địa chỉ riêng, user, mật khẩu, MST, chứng thư HSM) → nhập vào → xuất được hóa đơn máy tính tiền, tra lại, tải PDF, lập thay thế.

## Phạm vi
- Làm: 8 hàm của `IEInvoiceProvider`; tạo + ký + gửi một lệnh bằng `SaveAndSignHoadon78` (HSM MobiFone hoặc HSM khác).
- KHÔNG làm: file mềm/SIM PKI ký ở máy khách, kênh RabbitMQ báo kết quả, hủy, điều chỉnh, gửi email.

## Máy chủ
| | Địa chỉ gốc |
|---|---|
| Thật | ô "Địa chỉ API" của đơn vị, dạng `https://<MST>.mobifoneinvoice.vn/` (không qua gateway, theo `note.txt`) |
| Thử (`--hddt-may-thu`) | `http://mobiinvoice.vn:9000/` (theo tài liệu; xác nhận lại, câu hỏi mở 2) |

## Ô cấu hình (`Fields`)
| Key | Nhãn | Bắt buộc | Bí mật | Ghi chú |
|---|---|---|---|---|
| `url` | Địa chỉ API | có | | gợi ý `https://<MST>.mobifoneinvoice.vn` |
| `user` | Tên đăng nhập | có | | |
| `password` | Mật khẩu | có | có | |
| `taxCode` | Mã số thuế bên bán | có | | gửi trong mọi lệnh (`tax_code`) |
| `certSerial` | Serial chứng thư | | | trống = HSM MobiFone; `TestConnection` gợi ý danh sách |

## File phần
- [`nghiep-vu.md`](nghiep-vu.md): ánh xạ hàm, dựng hóa đơn, chống trùng, trạng thái, lỗi.
- [`nghiem-thu.md`](nghiem-thu.md): acceptance criteria, kế hoạch, câu hỏi mở.
