# Nghiệm thu — Bkav

Quay lại [`index.md`](index.md).

## 1. Acceptance criteria
### Không cần mạng (selftest `hddt-bkav`, chạy khi Chiến đồng ý)
- [ ] Mã hóa rồi giải mã một JSON bằng Key/IV giả → ra đúng JSON ban đầu (tiếng Việt có dấu giữ nguyên).
- [ ] Bill mẫu r = 8%, 2 dòng 50.000: `ListInvoiceDetailsWS` 2 dòng `Amount` 46296, `TaxAmount` 3704, `TaxRateID` 9; tổng = 100000.
- [ ] Giảm giá tổng → dòng `IsDiscount = true`; phí dịch vụ → `ItemTypeID = 3`.
- [ ] `PartnerInvoiceStringID` = khóa chống trùng; `InvoiceNo = 0`; `InvoiceForm`/`InvoiceSerial` lấy từ ô cấu hình.
- [ ] Thay thế: `OriginalInvoiceIdentify` đúng dạng `[1]_[C26MAA]_[0000123]`, có `Reason`.
- [ ] Đọc kết quả mẫu `Status 0` → lưu `InvoiceGUID`, `MTC`; `MessLog` "Đã tồn tại…" → Lookup; `Status 1` khác → Lỗi chắc chắn kèm `MessLog`.
- [ ] Lookup: 11 → `Đã tạo`; 2 có mã cơ quan thuế → `Thành công`; không có → `NotFound`.
- [ ] Nhật ký không chứa PartnerGUID, PartnerToken, `CommandData`.

### Trên máy thử `wsdemo` (khi Bkav cấp tài khoản thử)
- [ ] Kiểm tra kết nối đúng → OK; PartnerToken sai → "PartnerToken không đúng".
- [ ] Xuất bill 100.000 → tạo, ký 205, Kiểm tra lại ra `Thành công`; PDF tổng 100.000.
- [ ] Gửi lại cùng khóa (giả lập Chưa rõ) → Lookup thấy hóa đơn, không tạo hóa đơn thứ hai.
- [ ] Thay thế → hóa đơn mới `Thành công`, cũ `Đã bị thay thế`.
- [ ] Đối chiếu nén/mã hóa với demo: cùng JSON, cùng Key/IV → cùng `CommandData` (hoặc máy chủ giải được).

## 2. Kế hoạch implement
1. (Dùng chung với VNPT) cờ `--hddt-may-thu`, ô "URL máy thử".
2. `Services/EInvoice/Bkav/`: `BkavCrypto.cs` (nén + AES + base64, hai chiều), `BkavClient.cs` (dựng/đọc SOAP envelope), `BkavRequest.cs`, `BkavResponse.cs`, `BkavProvider.cs`.
3. Đổi registry; xóa định nghĩa ô Bkav trong `UnsupportedEInvoiceProvider`.
4. Selftest `SelfTest.EInvoiceBkav.cs`.
5. Build x86.

## 3. Rủi ro / câu hỏi mở
1. **Kiểu nén và chế độ AES** nằm trong `RemoteCommand.dll` đóng của demo, tài liệu chỉ ghi "AES-256". Đề xuất: đoán GZip + AES-CBC-PKCS7 (thông dụng), thử trên máy thử; sai thì nhờ Bkav tắt nén/mã hóa. Chiến có muốn cho phép đọc tĩnh `RemoteCommand.dll` (không chạy) để chốt không?
2. Hằng `Mode` trong demo "Bkav cấp cho từng đối tác": chưa rõ có phải gửi kèm không. Hỏi Bkav khi xin tài khoản.
3. Bkav không có lệnh lấy dải ký hiệu: người dùng nhập Mẫu số/Ký hiệu tay, sai thì chỉ biết khi xuất.
4. Mã `PayMethodID` và bảng `TaxStatus` 32–39: kiểm lại trên máy thử.
5. Tài khoản không cấu hình HSM thì 205 lỗi → hóa đơn `Đã tạo`, ký trên trang Bkav rồi Kiểm tra lại (như phần chung).
