# Nghiệp vụ — Bkav

Quay lại [`index.md`](index.md). Tiền theo [nghiep-vu §5 phần chung](../hoa-don-dien-tu/nghiep-vu.md); lớp này không tính lại tiền.

## 1. Gói lệnh
- Gọi SOAP `ExecCommand(partnerGUID, CommandData)` (namespace `http://tempuri.org/`), `Content-Type: text/xml; charset=utf-8`, header `SOAPAction: "http://tempuri.org/ExecCommand"`. Dựng XML bằng tay qua `EInvoiceHttpClient` (không dùng Web Reference).
- `CommandData` = base64( AES-256( nén( UTF-8( JSON `{CmdType, CommandObject}` ) ) ) ), Key/IV lấy từ PartnerToken.
- Kết quả `ExecCommandResult` giải ngược cùng cách → JSON `{Status, Object, isOk, isError}`. `Status = 0` là đạt; `Object` là chuỗi JSON danh sách kết quả hoặc thông báo lỗi.
- Kiểu nén (GZip hay Zip) và chế độ AES (CBC/PKCS7) chưa ghi trong tài liệu: chốt bằng cách giải một phản hồi máy thử (câu hỏi mở 1). Nếu không giải được, nhờ Bkav tắt nén/mã hóa cho tài khoản và thêm ô `plain` (mặc định tắt).

## 2. Ánh xạ hàm
| Hàm | CmdType | Ghi chú |
|---|---|---|
| `TestConnection` | 904 (lấy thông tin công ty theo MST bên bán) | Đạt khi giải mã được và MST khớp. Lỗi giải mã → "PartnerToken không đúng" |
| `GetSymbols` | — | Trả một dòng từ ô Mẫu số + Ký hiệu (§5.5 chung) |
| `Issue` | 110 (app ghi InvoiceForm/Serial, `InvoiceNo = 0`), rồi 205 nếu không tự ký | §3 |
| `SendPending` | 205 ký theo `InvoiceGUID` | Lỗi HSM → Lỗi chắc chắn, giữ `Đã tạo` |
| `Lookup` | 850 theo `PartnerInvoiceStringID` | §4 |
| `DownloadPdf` | 808 theo `PartnerInvoiceStringID` | `Object` là PDF base64 |
| `Replace` | 120 (thay thế, app ghi Form/Serial), rồi 205 | §5 |

## 3. Dựng hóa đơn (`Issue`, CmdType 110)
`CommandObject` là mảng một phần tử `{Invoice, ListInvoiceDetailsWS, PartnerInvoiceID: 0, PartnerInvoiceStringID}`.

| Trường Bkav | Lấy từ |
|---|---|
| `PartnerInvoiceStringID` | khóa chống trùng |
| `Invoice.InvoiceTypeID` | `1` (GTGT); máy tính tiền theo mẫu số của ký hiệu |
| `Invoice.InvoiceDate` | ngày giờ lập ISO `yyyy-MM-ddTHH:mm:ss` |
| `BuyerName`, `BuyerTaxCode`, `BuyerUnitName`, `BuyerAddress`, `BuyerMobile`, `ReceiverEmail` | §4.2 phần chung; khách lẻ: `BuyerName` "Khách lẻ" |
| `CCCD` | căn cước người mua nếu có |
| `PayMethodID` | Tiền mặt `1`, Chuyển khoản `2`, trộn `3` (bảng mã chốt trên máy thử) |
| `ReceiveTypeID` | `1` (email), không gửi SMS |
| `InvoiceForm`, `InvoiceSerial`, `InvoiceNo` | ô Mẫu số, Ký hiệu, `0` |
| `MaCuaCQT` | để trống (Bkav tự lấy mã máy tính tiền) |
| `CurrencyID`, `ExchangeRate` | `VND`, `1` |

Mỗi dòng `ListInvoiceDetailsWS[]`: `ItemName`, `UnitName`, `Qty`, `Price` (trước thuế), `Amount` (trước thuế), `TaxRateID`, `TaxAmount`, `IsDiscount` (dòng chiết khấu = `true`, số dương), `ItemTypeID` (`0` hàng; phí dịch vụ `3`).

- `TaxRateID`: 0% → 1, 5% → 2, 10% → 3, KCT → 4, KKKNT → 5, 8% → 9.
- Kết quả `Object[0]`: `PartnerInvoiceStringID`, `InvoiceGUID`, `InvoiceForm`, `InvoiceSerial`, `InvoiceNo`, `MTC` (mã tra cứu), `Status`, `MessLog`.
  - `Status = 0` → tạo được: lưu `InvoiceGUID`; không tự ký thì gọi ngay 205; ký đạt → Lookup để lấy mã cơ quan thuế.
  - `MessLog` có "Đã tồn tại Hóa đơn có PartnerInvoiceStringID" → Lookup (§5.4 chung).
  - `Status ≠ 0` khác → Lỗi chắc chắn, `Message = MessLog`.

## 4. Tra cứu (`Lookup`, CmdType 850)
Trả `BkavStatus` (InvoiceStatusID) và `TaxStatus`, kèm mã cơ quan thuế.
| `InvoiceStatusID` | Trạng thái chung |
|---|---|
| 1 (mới tạo), 11 (đã cấp số chờ ký) | `Đã tạo` |
| 2 (đã phát hành) + có mã cơ quan thuế | `Thành công` |
| 2 + `TaxStatus = 0` (chưa gửi) hoặc đang chờ | `Đã tạo` |
| 6 (hóa đơn thay thế đã phát hành) | như 2 |
| 5 (chờ thay thế), 9 (bị thay thế) | giữ trạng thái chung do phần chung quyết, chỉ lưu gốc |
| `TaxStatus` báo cơ quan thuế từ chối (mã 32–39 theo bảng tài liệu) | `Bị từ chối` |
- Không tìm thấy `PartnerInvoiceStringID` → `NotFound`.
- Trạng thái gốc lưu `BK=<InvoiceStatusID>;TAX=<TaxStatus>`.

## 5. Thay thế (`Replace`, CmdType 120)
Như §3, thêm `Invoice.OriginalInvoiceIdentify = "[<Mẫu số>]_[<Ký hiệu>]_[<Số 7 chữ số>]"` của hóa đơn bị thay thế và `Invoice.Reason` = lý do. Khóa `PartnerInvoiceStringID` mới. Sau đó ký 205 như `Issue`.
