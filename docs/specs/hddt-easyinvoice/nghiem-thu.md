# Nghiệm thu — EasyInvoice

Quay lại [`index.md`](index.md).

## 1. Acceptance criteria
### Không cần mạng (selftest `hddt-easyinvoice`, chạy khi Chiến đồng ý)
- [ ] Chuỗi xác thực có đủ 6 phần; `signature` đúng với ví dụ tài liệu (cùng method, timestamp, nonce → cùng chữ ký).
- [ ] Bill mẫu r = 8%, 2 dòng 50.000: XML 2 `Product` `Total` 46296, `VATAmount` 3704, `VATRate` 8; hóa đơn `Amount` 100000.
- [ ] Giảm giá tổng → `Product` chiết khấu với `Total`, `VATAmount`, `Amount` âm; `Amount` hóa đơn vẫn = `TONGCONG`.
- [ ] KCT → `VATRate -1`; KKKNT → `-2`.
- [ ] `Ikey` = khóa chống trùng; `ArisingDate` dạng `dd/MM/yyyy`; ký tự `&`, `<` trong tên món được escape đúng XML.
- [ ] Đọc phản hồi mẫu `Status 2`, `InvoiceStatus 2`, có `TaxAuthorityCode` → `Thành công` đủ số, mã tra cứu.
- [ ] `getInvoicesByIkeys` rỗng → `NotFound`. Lỗi trùng Ikey → Lookup.
- [ ] Nhật ký không chứa header `Authentication`.

### Trên máy thử / tài khoản thật (khi EasyInvoice cấp)
- [ ] Kiểm tra kết nối đúng → OK; sai mật khẩu → báo rõ.
- [ ] Lấy ký hiệu ra đúng dải máy tính tiền.
- [ ] Xuất bill 100.000 → `Thành công`; PDF tổng 100.000.
- [ ] Giả lập Chưa rõ → Kiểm tra lại đúng, không có hóa đơn thứ hai.
- [ ] Thay thế → hóa đơn mới `Thành công`, cũ `Đã bị thay thế`.

## 2. Kế hoạch implement
1. (Dùng chung) cờ `--hddt-may-thu`, ô "URL máy thử".
2. `Services/EInvoice/EasyInvoice/`: `EasyAuth.cs` (chuỗi xác thực), `EasyClient.cs`, `EasyXml.cs` (dựng XML bằng `XmlWriter`), `EasyResponse.cs`, `EasyInvoiceProvider.cs`.
3. Đổi registry; xóa định nghĩa ô EasyInvoice trong `UnsupportedEInvoiceProvider`.
4. Selftest `SelfTest.EInvoiceEasy.cs`.
5. Build x86.

## 3. Rủi ro / câu hỏi mở
1. **Tên resource thay thế (ký server)** bị trống trong tài liệu ("api/business/"). Hỏi EasyInvoice; tạm đoán `api/business/replaceInvoice`, chưa có thì `Replace` báo "chưa hỗ trợ".
2. Hóa đơn máy tính tiền ký server qua `importAndIssueInvoice`: EasyInvoice có **tự gửi** thông điệp lên cơ quan thuế không, hay phải gọi `getHashCashInv`/`wrapAndSendCashInv` (hai lệnh này đòi chữ ký client)? Nếu phải ký client thì tài khoản EasyInvoice cần cấu hình HSM phía họ.
3. Không có địa chỉ máy thử trong tài liệu.
4. Tài liệu bản cũ không có MST trong chuỗi xác thực; tài khoản cũ có thể vẫn dùng dạng 5 phần. Nếu bị từ chối xác thực thì thử dạng cũ (chốt trên tài khoản thật).
