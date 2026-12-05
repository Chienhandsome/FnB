# Nghiệm thu — MobiFone

Quay lại [`index.md`](index.md).

## 1. Acceptance criteria
### Không cần mạng (selftest `hddt-mobifone`, chạy khi Chiến đồng ý)
- [ ] Header `Authorization` đúng dạng `Bear <token>;<ma_dvcs>`; body mọi POST có `tax_code`.
- [ ] Bill mẫu r = 8%, 2 dòng 50.000: 2 dòng `thtien` 46296, `tthue` 3704; `tgtttbso` 100000; `type_cmd` "206"; `is_hdcma` 1.
- [ ] `sdhang` = khóa chống trùng; `nlap` dạng `yyyy-MM-dd`; `cctbao_id` = ID dải đã chọn.
- [ ] Ô `certSerial` trống → không gửi `cer_serial`.
- [ ] Thay thế: có `tthdon 2`, `hdon_id_old`, `lhdclquan 1`, ký hiệu/số/ngày gốc.
- [ ] Đọc kết quả mẫu `ok: true` → lưu `hdon_id`; `{"error": …}` → Lỗi chắc chắn kèm nội dung; `Authorization has been denied` → đăng nhập lại 1 lần.
- [ ] Lookup theo ngày: danh sách có dòng `sdhang` khớp → lấy đúng dòng đó; không có → `NotFound`.
- [ ] Nhật ký không chứa mật khẩu, token.

### Trên máy thử / tài khoản thật (khi MobiFone cấp)
- [ ] Kiểm tra kết nối, Lấy ký hiệu đúng dải máy tính tiền.
- [ ] Xuất bill 100.000 → `Thành công` (hoặc `Đã tạo` rồi Kiểm tra lại); PDF tổng 100.000.
- [ ] Giả lập Chưa rõ → Kiểm tra lại tìm được theo `sdhang`, không có hóa đơn thứ hai.
- [ ] Thay thế → hóa đơn mới `Thành công`, cũ `Đã bị thay thế`.

## 2. Kế hoạch implement
1. (Dùng chung) cờ `--hddt-may-thu`, ô "URL máy thử".
2. `Services/EInvoice/MobiFone/`: `MobiFoneClient.cs`, `MobiFoneRequest.cs`, `MobiFoneResponse.cs`, `MobiFoneProvider.cs`.
3. Đổi registry; xóa định nghĩa ô MobiFone trong `UnsupportedEInvoiceProvider`.
4. Selftest `SelfTest.EInvoiceMobiFone.cs`. Build x86.

## 3. Rủi ro / câu hỏi mở
1. **Chống trùng:** MobiFone không chặn trùng `sdhang`. Nếu `Chưa rõ` mà người dùng không bấm Kiểm tra lại thì vẫn an toàn (phần chung cấm gửi lại), nhưng Lookup phụ thuộc `GetHoadonFkey` trả `sdhang`. Hỏi MobiFone: có trường khóa đối tác (FKEY) nào bị chặn trùng không?
2. Địa chỉ máy thử `mobiinvoice.vn:9000` còn dùng không; tài khoản thử xin ở đâu.
3. Bảng mã `tsuat` (KCT/KKKNT) và `kmai` cho dòng chiết khấu: đối chiếu mẫu khi làm.
4. `SaveAndSignHoadon78` với `type_cmd 206` có đúng cho ký hiệu máy tính tiền không (tài liệu ghi chung "có mã từ MTT: 206"); hay phải `SaveListHoadon78MTT` rồi ký riêng. Kiểm trên máy thử.
5. Hóa đơn bị thay thế qua ngày: Lookup theo ngày dùng ngày lập lưu trong `HDDT_HOADON`, không dùng ngày hiện tại.
