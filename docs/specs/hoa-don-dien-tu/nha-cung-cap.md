# Nhà cung cấp — lớp giao tiếp chung và bảng so sánh

Quay lại [`index.md`](index.md). Quy tắc tiền, trạng thái, chống trùng ở [`nghiep-vu.md`](nghiep-vu.md).

## 1. Lớp giao tiếp `IEInvoiceProvider` (project Services)

| Hàm | Việc |
|---|---|
| `Code`, `DisplayName` | Mã cố định (`mobifone`, `vnpt`, `viettel`, `bkav`, `easyinvoice`, `misa`, `fpt`, `gialap`) và tên hiện |
| `Fields` | Danh sách ô cấu hình riêng (tên, nhãn, bắt buộc, có phải bí mật) để màn cấu hình tự dựng |
| `TestConnection(cfg)` | Đăng nhập thử; trả OK hoặc thông báo lỗi dễ hiểu |
| `GetSymbols(cfg)` | Lấy dải ký hiệu hóa đơn máy tính tiền (ID, chuỗi ký hiệu, mẫu số) |
| `Issue(cfg, invoice)` | Tạo hóa đơn từ `EInvoiceDocument` (đã tính tiền theo nghiep-vu §5), kèm khóa chống trùng; ký và gửi nếu tài khoản ký trên máy chủ |
| `SendPending(cfg, rec)` | Ký/gửi tiếp hóa đơn ở trạng thái `Đã tạo` |
| `Replace(cfg, original, invoice, reason)` (sửa đổi 1) | Lập hóa đơn thay thế cho `original` (nghiep-vu §6.1), cùng ba loại kết quả và khóa chống trùng như `Issue` |
| `Lookup(cfg, rec)` | Tra theo khóa chống trùng hoặc ID nhà cung cấp; trả trạng thái chung + trạng thái gốc + số, ký hiệu, mã cơ quan thuế; hoặc "không có" |
| `DownloadPdf(cfg, rec)` | Trả byte PDF |

- Kết quả mọi hàm có ba loại: **Thành công**, **Lỗi chắc chắn** (nhà cung cấp trả lỗi nghiệp vụ, chưa tạo), **Không rõ** (hết giờ, mất mạng, lỗi 5xx sau khi đã gửi).
- Tài khoản dùng USB Token/SmartCA ký ở máy khách: lớp trả lỗi "Tài khoản ký bằng USB Token, bản này chưa hỗ trợ" (hóa đơn ở trạng thái `Đã tạo`, ký trên trang nhà cung cấp rồi bấm Kiểm tra lại).
- `EInvoiceDocument` (Domain): người mua, dòng (tên, ĐVT, SL, đơn giá trước thuế, tiền trước thuế, thuế suất, tiền thuế, loại dòng: hàng / chiết khấu), tổng trước thuế, tổng thuế, tổng thanh toán, hình thức thanh toán, ngày lập, mã cửa hàng/tên cửa hàng.
- Gọi HTTP qua một lớp chung (timeout 90 giây, TLS 1.2, ghi `HDDT_NHATKY`). Bkav dùng SOAP nên lớp riêng của nó tự gọi, vẫn ghi nhật ký qua lớp chung.

## 2. Bộ giả lập (`gialap`)

- Chỉ hiện trong danh sách nhà cung cấp khi chạy app với tham số `--hddt-gia-lap`. Người dùng thường không thấy.
- Không gọi mạng. Theo **mã số thuế người mua** để tạo tình huống: `0000000001` → Lỗi chắc chắn; `0000000002` → Không rõ (lần Lookup sau trả "đã có"); `0000000003` → Không rõ (Lookup trả "không có"); `0000000004` → Đã tạo (chờ ký); khác → Thành công với số tăng dần.
- `DownloadPdf` trả một PDF mẫu nhỏ ghi số hóa đơn.
- `Replace` (sửa đổi 1): theo cùng mã số thuế người mua như `Issue`; thành công thì PDF ghi thêm "Thay thế cho số …".
- Dùng để nghiệm thu phần chung khi chưa có tài khoản thử của nhà cung cấp nào.

## 3. So sánh 5 nhà cung cấp (đọc lướt tài liệu, chi tiết chốt ở spec riêng từng bên)

| | MobiFone | VNPT | Viettel | Bkav | EasyInvoice |
|---|---|---|---|---|---|
| Tài liệu | API v4.7 (NĐ 70) | API SaaS + Postman + Google Docs | Webservice v2.50 | WS Interface + FAQ + demo | Tích hợp v8.0 |
| Kiểu gọi | REST JSON | REST JSON | REST JSON | **SOAP**, dữ liệu nén zip + mã hóa AES-256 | REST JSON, header ký MD5 |
| Ô người dùng nhập | URL riêng của đơn vị, user, mật khẩu, MST | user, mật khẩu, **Client-Id** | user, mật khẩu (Basic Auth) hoặc API Key | **PartnerGUID, PartnerToken** | user, mật khẩu, MST |
| Ai cấp | Người dùng | Chưa rõ ai cấp Client-Id | Người dùng phải **tự bật cho phép API** trên web Viettel; API Key cần công ty đăng ký ứng dụng | **Bkav cấp** qua hỗ trợ | Tài liệu ghi "EasyInvoice cung cấp khi phối hợp" |
| Hóa đơn máy tính tiền | `SaveListHoadon78MTT` | `pos-api` `posinvoice/create-and-publish` | Có (loại MTT) | Có (lệnh tạo + `MaCuaCQT`) | Có (`getHashCashInv`, `wrapAndSendCashInv`) |
| Khóa chống trùng | **Chưa thấy** (có `sdhang`, tra theo ngày) | `Fkey` (lỗi 5021 nếu trùng) | `transactionUuid`, chờ ≥ 90 giây | `PartnerInvoiceStringID` | `Ikey` |
| Ký trên máy chủ | HSM, file mềm (`SaveAndSignHoadon78`) | HSM, Eseal | HSM, CloudCA | HSM (lệnh 205/206) | Có, kèm luồng token |
| Tải PDF | `inHoadon?type=PDF` | `portal/download-pdf` | Có | Có | Có |
| Môi trường thử | Không rõ (URL trong `note.txt` chưa biết thử hay thật) | `api-hst-dev.vnpt-invoice.com.vn` | Không rõ | `wsdemo.ehoadon.vn` | Không rõ |

### Ghi chú theo bên
- **MobiFone:** base URL cũ `hcm.mobifone.vn/gateway/mbfinv`; `note.txt` dặn không qua gateway, dùng `https://<MST>.mobifoneinvoice.vn/`. Header `Authorization: Bear <token>;<ma_dvcs>`. Có kênh RabbitMQ báo kết quả cơ quan thuế (không dùng, tra bằng Lookup).
- **VNPT:** ba nhóm API riêng `admin-api`, `invoice-api`, `pos-api`. Token có `expires_in`.
- **Viettel:** có ba cách xác thực (Basic, Token `/auth/login`, API Key). Tài khoản mặc định bị chặn gọi API.
- **Bkav:** `ExecCommand(PartnerGUID, EncryptedCommandData)`; PartnerToken dạng `Key:IV` base64. Ký tự động chỉ khi tài khoản cấu hình HSM.
- **EasyInvoice:** từ 01/01/2026 domain chung `api.easyinvoice.vn`, chuỗi xác thực có thêm MST.
- **MISA, FPT** (sửa đổi 1): có trong danh sách nhà cung cấp, ghi "(chưa hỗ trợ)", chưa có ô riêng (chỉ Tên đăng nhập, Mật khẩu, Mã số thuế bên bán). Làm khi có tài liệu API.
- **Thay thế:** mỗi spec nhà cung cấp phải ghi rõ lệnh thay thế hóa đơn máy tính tiền và trường tham chiếu hóa đơn gốc.

## 4. Thứ tự làm các bên (đề xuất, mỗi bên một spec)

1. **VNPT**, **Bkav**: có môi trường thử.
2. **MobiFone**: khi có tài khoản thử và rõ cách chống trùng.
3. **Viettel**, **EasyInvoice**: khi có tài khoản thử.
