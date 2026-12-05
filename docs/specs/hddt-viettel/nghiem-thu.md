# Nghiệm thu — Viettel

Quay lại [`index.md`](index.md).

## 1. Acceptance criteria
### Không cần mạng (selftest `hddt-viettel`, chạy khi Chiến đồng ý)
- [ ] Bill mẫu r = 8%, 2 dòng 50.000: `itemInfo` 2 dòng `itemTotalAmountWithoutTax` 46296, `taxAmount` 3704; `summarizeInfo.totalAmountWithTax` 100000; `taxBreakdowns` một phần tử 8%.
- [ ] `transactionUuid` = khóa chống trùng, độ dài 10–36; `invoiceIssuedDate` là ms Unix đúng giờ Việt Nam.
- [ ] Giảm giá tổng → dòng `selection 3`; tổng vẫn = `TONGCONG`.
- [ ] Thay thế: có `adjustmentType "3"`, `originalInvoiceId`, `originalInvoiceIssueDate`, `adjustedNote`.
- [ ] `Lookup` gửi form-urlencoded (không phải JSON).
- [ ] Đọc kết quả mẫu: đủ `invoiceNo` + `codeOfTax` → `Thành công`; `invoiceNo` rỗng → `Đã tạo`; `errorCode` → Lỗi chắc chắn kèm `description`.
- [ ] Nhật ký không chứa mật khẩu, cookie token.

### Trên máy thử (khi Viettel cấp tài khoản thử)
- [ ] Tài khoản chưa bật API → thông báo hướng dẫn bật.
- [ ] Xuất bill 100.000 → `Thành công` (có thể qua `Đã tạo` rồi tự kiểm sau 30 giây); PDF tổng 100.000.
- [ ] Giả lập Chưa rõ → Kiểm tra lại đúng, không có hóa đơn thứ hai.
- [ ] Thay thế → hóa đơn mới `Thành công`, cũ `Đã bị thay thế`.

## 2. Kế hoạch implement
1. (Dùng chung) cờ `--hddt-may-thu`, ô "URL máy thử".
2. `Services/EInvoice/Viettel/`: `ViettelClient.cs`, `ViettelRequest.cs`, `ViettelResponse.cs`, `ViettelProvider.cs`.
3. Tự kiểm lại sau 30 giây khi `invoiceNo` rỗng: chạy nền trong `EInvoiceService`, chỉ cho dòng vừa xuất, không lặp.
4. Đổi registry; xóa định nghĩa ô Viettel trong `UnsupportedEInvoiceProvider`.
5. Selftest `SelfTest.EInvoiceViettel.cs`. Build x86.

## 3. Rủi ro / câu hỏi mở
1. **Địa chỉ API thật** không có trong tài liệu (chỉ có hệ thống thử). Hỏi Viettel; tạm cho người dùng sửa ô "Địa chỉ API".
2. Mã `taxPercentage` cho KCT/KKKNT và `paymentMethodName` chốt theo bảng mã tài liệu khi làm.
3. Ký hiệu nhập tay; sai chỉ biết khi xuất.
4. Tự kiểm sau 30 giây là bổ sung so với phần chung (phần chung chỉ kiểm khi bấm). Chiến đồng ý không?
5. Hóa đơn ngày lập: SInvoice có thể cấm lập ngày trước hóa đơn đã phát hành gần nhất; app luôn dùng giờ hiện tại nên không vướng, trừ khi đồng hồ máy sai.
