# HĐĐT — kết nối EasyInvoice

- Trạng thái: **Đã duyệt** (05/12/2026, Chiến: "Duyệt, làm VNPT"); đã làm, chưa thử với tài khoản thật. Brief: `docs/briefs/hddt-4-ncc.md`
- Phần chung: [`hoa-don-dien-tu`](../hoa-don-dien-tu/index.md); quy ước lớp nhà cung cấp: [`nha-cung-cap.md` §5](../hoa-don-dien-tu/nha-cung-cap.md).

## Bối cảnh
Tài liệu: `EasyInvoice_TaiLieuTichHop_v8.0`. REST, dữ liệu hóa đơn gửi dạng **chuỗi XML** trong JSON; xác thực bằng header ký MD5 mỗi lần gọi (không có token). Từ 01/01/2026 dùng domain chung và chuỗi xác thực có thêm MST.

## Mục tiêu
Có tài khoản EasyInvoice (user, mật khẩu, MST; tài khoản ký trên máy chủ) → nhập vào → xuất được hóa đơn máy tính tiền, tra lại, tải PDF, lập thay thế.

## Phạm vi
- Làm: 8 hàm của `IEInvoiceProvider` theo luồng **ký server** (`importAndIssueInvoice`).
- KHÔNG làm: luồng ký client/token (`getHashCashInv`, `wrapAndSendCashInv`, `externalWrap…`), điều chỉnh, hủy, thông báo sai sót, tạo dải ký hiệu.

## Máy chủ
| | Địa chỉ gốc |
|---|---|
| Thật | `https://api.easyinvoice.vn/` |
| Thử (`--hddt-may-thu`) | `http://api.softdreams.vn/` (tài liệu mục IV, domain demo); sửa ở ô "URL máy thử" |

## Ô cấu hình (`Fields`)
| Key | Nhãn | Bắt buộc | Bí mật | Ghi chú |
|---|---|---|---|---|
| `user` | Tên đăng nhập | có | | |
| `password` | Mật khẩu | có | có | |
| `taxCode` | Mã số thuế bên bán | có | | đưa vào chuỗi xác thực |
| `templateCode`, `symbol` | Mẫu số, Ký hiệu | có | | nhập tay (§2 nghiệp vụ) |
| `storeCode` | Mã cửa hàng (EasyInvoice) | | | `StoreCode`; hộ kinh doanh thì là `LocationCode` |

Ký hiệu/mẫu số lấy bằng `GetSymbols` (`getInvoiceStrip`).

## File phần
- [`nghiep-vu.md`](nghiep-vu.md): xác thực, ánh xạ hàm, XML hóa đơn, trạng thái, lỗi.
- [`nghiem-thu.md`](nghiem-thu.md): acceptance criteria, kế hoạch, câu hỏi mở.
