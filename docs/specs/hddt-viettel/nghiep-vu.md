# Nghiệp vụ — Viettel

Quay lại [`index.md`](index.md). Tiền theo [nghiep-vu §5 phần chung](../hoa-don-dien-tu/nghiep-vu.md); lớp này không tính lại tiền.

## 1. Gọi chung
- Đăng nhập: `POST auth/login` body `{username, password}` → `access_token` (và thời hạn). Lệnh sau gửi header `Cookie: access_token=<token>`. Giữ token theo §5.3 chung.
- `supplierTaxCode` = ô MST, có trong đường dẫn hoặc tham số mọi lệnh.
- Lỗi: HTTP 401/403 khi đăng nhập → "Sai tài khoản hoặc tài khoản chưa bật gọi API trên SInvoice" (Lỗi chắc chắn). Phản hồi có `errorCode` khác rỗng → Lỗi chắc chắn kèm `description`. 5xx, hết 90 giây → Không rõ.
- Ngày gửi dạng **mili giây Unix** (`invoiceIssuedDate`). Ngày lập phải theo quy định ngày của tài khoản SInvoice (không lùi ngày).

## 2. Ánh xạ hàm
| Hàm | API | Ghi chú |
|---|---|---|
| `TestConnection` | `auth/login` | Đạt khi có token |
| `GetSymbols` | — | Một dòng từ ô Mẫu số + Ký hiệu (§5.5 chung) |
| `Issue` | `POST InvoiceAPI/InvoiceWS/createInvoice/{supplierTaxCode}` | §3 |
| `SendPending` | `POST InvoiceAPI/InvoiceWS/sendInvoiceByTransactionUuid` (mục 7.36) | Cho hóa đơn đã tạo chưa gửi cơ quan thuế |
| `Lookup` | `POST InvoiceAPI/InvoiceWS/searchInvoiceByTransactionUuid`, **form-urlencoded** `supplierTaxCode`, `transactionUuid` | §4 |
| `DownloadPdf` | `POST InvoiceAPI/InvoiceUtilsWS/getInvoiceRepresentationFile` `{supplierTaxCode, invoiceNo, templateCode, transactionUuid, fileType: "PDF"}` | `fileToBytes` base64 |
| `Replace` | `createInvoice` như `Issue`, `adjustmentType = "3"` | §5 |

## 3. Dựng hóa đơn (`Issue`)
| Khối | Trường | Lấy từ |
|---|---|---|
| `generalInvoiceInfo` | `transactionUuid` | khóa chống trùng (10–36 ký tự; khóa ngắn hơn 10 thì đệm tiền tố `KZ` + MST cửa hàng) |
| | `invoiceType`, `templateCode`, `invoiceSeries` | `"1"`, ô Mẫu số, ô Ký hiệu |
| | `invoiceIssuedDate`, `currencyCode`, `exchangeRate` | ngày lập ms, `VND`, `1` |
| | `adjustmentType`, `paymentStatus`, `cusGetInvoiceRight` | `"1"` (gốc), `true`, `true` |
| `buyerInfo` | `buyerName`, `buyerLegalName`, `buyerTaxCode`, `buyerAddressLine`, `buyerEmail`, `buyerPhoneNumber`, `buyerIdNo`, `buyerBudgetCode` | §4.2 phần chung; khách lẻ: `buyerName` "Khách lẻ", `buyerNotGetInvoice` theo tài liệu |
| `payments[]` | `paymentMethodName` | `TM`, `CK`, `TM/CK` |
| `itemInfo[]` | `lineNumber`, `selection` (`1` hàng, `3` chiết khấu), `itemCode`, `itemName`, `unitName`, `quantity`, `unitPrice`, `itemTotalAmountWithoutTax`, `taxPercentage`, `taxAmount`, `isIncreaseItem` | dòng §5 phần chung; dòng chiết khấu số dương, `isIncreaseItem = false` |
| `taxBreakdowns[]` | `taxPercentage`, `taxableAmount`, `taxAmount` | một phần tử mỗi thuế suất |
| `summarizeInfo` | `totalAmountWithoutTax`, `totalTaxAmount`, `totalAmountWithTax`, `totalAmountWithTaxInWords`, `discountAmount` | tổng §5 phần chung |

- `taxPercentage`: 0, 5, 8, 10; KCT → `-2`; KKKNT → `-1` (đã đối chiếu bảng mã tài liệu mục 6.6: `-2` không thuế, `-1` không kê khai).
- `generalInvoiceInfo.validation = 0`: SInvoice giữ nguyên số tiền app gửi, không tính lại (tài liệu mục 7.2).
- Đăng nhập gọi `/auth/login` ở gốc máy chủ (tài liệu mục 5.5); ô "Địa chỉ API" để trống = địa chỉ mặc định.
- Khách lẻ: `buyerNotGetInvoice = 1`.
- Kết quả `result`: `supplierTaxCode`, `invoiceNo`, `transactionID`, `reservationCode` (mã tra cứu), `codeOfTax` (mã cơ quan thuế MTT).
  - Có `invoiceNo` và `codeOfTax` → `Thành công`.
  - `invoiceNo` rỗng (đang xử lý) → `Đã tạo`; app tự Kiểm tra lại một lần sau 30 giây (nền, không khóa màn hình); vẫn chưa có thì để người dùng bấm.
- Trùng `transactionUuid` (Viettel trả lỗi trùng hoặc trả lại hóa đơn cũ) → Lookup.

## 4. Tra cứu (`Lookup`)
- Có hóa đơn: lấy `invoiceNo`, `templateCode`, `invoiceSeries`, mã cơ quan thuế, trạng thái gửi thuế. Đã có mã/được chấp nhận → `Thành công`; đang gửi → `Đã tạo`; cơ quan thuế từ chối → `Bị từ chối` kèm lý do.
- Không có → `NotFound`.
- Tên trường trạng thái trong phản hồi chốt theo mẫu ở mục 7 tài liệu khi implement; lưu gốc nguyên chuỗi.

## 5. Thay thế (`Replace`)
`generalInvoiceInfo` thêm: `adjustmentType = "3"`, `originalInvoiceId` (ký hiệu + số hóa đơn gốc, ví dụ `C26MAA0000123`), `originalInvoiceIssueDate` (ms), `originalTemplateCode`, `originalInvoiceType = "1"`, `adjustedNote` = lý do, `additionalReferenceDesc` = "Thay thế", `additionalReferenceDate` = ngày lập. `transactionUuid` mới. Phần còn lại như §3.
