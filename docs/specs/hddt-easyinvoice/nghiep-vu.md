# Nghiệp vụ — EasyInvoice

Quay lại [`index.md`](index.md). Tiền theo [nghiep-vu §5 phần chung](../hoa-don-dien-tu/nghiep-vu.md); lớp này không tính lại tiền.

## 1. Gọi chung
- Mọi lệnh `POST`, `Content-Type: application/json`, header `Authentication: signature:nonce:timestamp:username:password:taxCode`.
  - `timestamp`: số giây UTC từ 01/01/1970; `nonce`: `Guid.NewGuid().ToString("N")`.
  - `signature` = base64( MD5( `POST` + timestamp + nonce ) ).
  - Header chứa mật khẩu: tuyệt đối không ghi nhật ký (§5.3 chung).
- Phản hồi `{Status, Message, ErrorCode, Data}`. `Status = 2` là đạt. `Data.KeyInvoiceMsg` (theo Ikey) có lỗi riêng từng hóa đơn.
- Sai tài khoản (thông báo xác thực) → Lỗi chắc chắn "Sai tên đăng nhập hoặc mật khẩu EasyInvoice".

## 2. Ánh xạ hàm
| Hàm | Resource | Ghi chú |
|---|---|---|
| `TestConnection` | `api/business/getInvoiceStrip` | Đạt khi `Status = 2` |
| `GetSymbols` | ô Mẫu số + Ký hiệu nhập tay, hỏi `api/business/getInvoiceStrip` xem dải có trên tài khoản | Tài liệu không có lệnh liệt kê dải (`getInvoiceStrip` đòi sẵn `Pattern`) |
| `Issue` | `api/publish/importAndIssueInvoice` body `{XmlData, Pattern, Serial}` | §3. Hóa đơn TT78: `Pattern` = Mẫu số + Ký hiệu (`1C26MAA`), `Serial` = `""` (tài liệu mục VII.1) |
| `SendPending` | `api/publish/issueInvoices` (phát hành hóa đơn nháp theo Ikey) | Chỉ khi Lookup thấy `InvoiceStatus = 0` |
| `Lookup` | `api/publish/getInvoicesByIkeys` body `{Ikeys:[khóa], Pattern}` | §4 |
| `DownloadPdf` | `api/publish/getInvoicePdf` body `{Ikey, Pattern, Option: 0}` | `Data` PDF base64 |
| `Replace` | `api/business/<chưa rõ tên>` body `{XmlData, Ikey: <Ikey hóa đơn gốc>, Pattern, Serial}` | §5, câu hỏi mở 1 |

## 3. XML hóa đơn (`Issue`)
`XmlData` = `<Invoices><Inv><Invoice>…</Invoice></Inv></Invoices>` (dạng đúng theo mẫu tài liệu mục 1 "Phát hành hóa đơn").

| Thẻ | Lấy từ |
|---|---|
| `Ikey` | khóa chống trùng (≤ 50 ký tự) |
| `StoreCode`/`LocationCode` | ô `storeCode` (nếu có) |
| `CusCode`, `Buyer`, `CusName`, `CusAddress`, `CusTaxCode`, `CusIdentification`, `CusPhone`, `Email` | §4.2 phần chung; khách lẻ: `Buyer` "Khách lẻ" |
| `PaymentMethod` | chữ: "Tiền mặt", "Chuyển khoản", "Tiền mặt/Chuyển khoản" |
| `ArisingDate` | `dd/MM/yyyy` |
| `CurrencyUnit`, `ExchangeRate` | `VND`, `1` |
| `Total`, `VATRate`, `VATAmount`, `Amount` | tổng trước thuế, thuế suất, tổng thuế, tổng thanh toán |
| `AmountInWords` | tiền bằng chữ (§5.6 chung) |
| `GrossValue…`, `VatAmount…` theo thuế suất | tổng theo từng thuế suất nếu tài liệu đòi (chốt khi làm theo mẫu XML) |

Mỗi `Product`: `Code`, `No` (STT), `Feature` (`1` hàng; dòng chiết khấu `3`), `ProdName`, `ProdUnit`, `ProdQuantity`, `ProdPrice` (trước thuế), `Total` (trước thuế), `VATRate`, `VATAmount`, `Amount` (sau thuế).
- Dòng chiết khấu: ngay sau dòng hàng liên quan (giảm giá tổng thì để cuối), `Feature 3`, `Total`, `VATAmount`, `Amount` **dương** (đã đối chiếu tài liệu phụ lục chiết khấu thương mại: dòng Feature 3 ghi số dương, tổng = hàng − chiết khấu).
- `VATRate`: 0, 5, 8, 10; KCT → `-1`; KKKNT → `-2`.
- Kết quả `Data.Invoices[]` theo Ikey: `InvoiceStatus`, `No`, `LookupCode`, `TaxAuthorityCode`, `TCTCheckStatus`, `TCTErrorMessage`; `Data.Pattern`, `Data.Serial`.

## 4. Trạng thái
| EasyInvoice | Trạng thái chung |
|---|---|
| `InvoiceStatus = 1` (đã ký) hoặc `2` (đã kê khai) + có `TaxAuthorityCode` | `Thành công` |
| `1`/`2` chưa có mã, `TCTCheckStatus` đang chờ | `Đã tạo` |
| `TCTErrorMessage` khác rỗng và cơ quan thuế từ chối | `Bị từ chối`, `Message = TCTErrorMessage` |
| `0` (chưa ký) | `Đã tạo` (Gửi tiếp được) |
| `3` (bị thay thế) | giữ trạng thái do phần chung quyết, chỉ lưu gốc |
| `5` (đã hủy), `-1` | lưu gốc; hiện `Message` "Hóa đơn đã hủy/không hợp lệ trên EasyInvoice" |
- `getInvoicesByIkeys` không có Ikey → `NotFound`.
- Gửi trùng Ikey: EasyInvoice chỉ cập nhật khi hóa đơn còn nháp; đã phát hành thì báo lỗi trùng → Lookup (§5.4 chung).
- Trạng thái gốc lưu `INV=<InvoiceStatus>;TCT=<TCTCheckStatus>`.

## 5. Thay thế (`Replace`)
- `XmlData` như §3 với `Ikey` mới; JSON ngoài có `Ikey` = Ikey hóa đơn gốc, `Pattern`, `Serial`. Lý do đưa vào thẻ lý do của XML thay thế (tên thẻ chốt theo mẫu tài liệu mục 5).
- Không dùng `RelatedInvoice` (chỉ khi hóa đơn gốc không ở EasyInvoice; mọi hóa đơn của app đều xuất qua EasyInvoice).
- Kết quả đọc như `Issue`.
