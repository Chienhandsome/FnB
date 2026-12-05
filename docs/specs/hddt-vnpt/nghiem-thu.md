# Nghiệm thu — VNPT

Quay lại [`index.md`](index.md).

## 1. Acceptance criteria
### Không cần mạng (selftest `hddt-vnpt`, chạy khi Chiến đồng ý)
- [ ] Bill mẫu r = 8%, 2 dòng 50.000: body có `HHDVu` 2 dòng `ThTien` 46296, `TThue` 3704; `TToan.TgTTTBSo` = 100000; `THTTLTSuat` một phần tử `{"8", 92592, 7408}`.
- [ ] Bill có giảm giá tổng: có dòng `TChat = 3`, `TTCKTMai` bằng tiền dòng đó; `TgTTTBSo` vẫn = `TONGCONG`.
- [ ] Khách lẻ: `HVTNMHang` = "Khách lẻ", `MST` rỗng. Khách có MST: đủ `Ten`, `MST`, `DChi`.
- [ ] `Fkey` = khóa chống trùng; `NLap` dạng `dd/MM/yyyy`.
- [ ] Đọc phản hồi mẫu `status = 1` có `mccqt` → `Thành công`, đủ số, ký hiệu, mã cơ quan thuế.
- [ ] `status = 2` → `Đã tạo`. `err_code = 5021` → lớp gọi Lookup. `err_code = 999` → `Unknown`. `err_code = 401` → đăng nhập lại đúng 1 lần.
- [ ] Lookup: `tthaiCQT` 2/1/3 → `Thành công`/`Đã tạo`/`Bị từ chối` (kèm `mtloi`); danh sách rỗng → `NotFound`.
- [ ] Nhật ký không chứa mật khẩu, token, Client-Id.

### Trên máy thử (chạy app với `--hddt-may-thu`, khi có tài khoản)
- [ ] Kiểm tra kết nối: đúng tài khoản → OK; sai mật khẩu → "Sai tên đăng nhập hoặc mật khẩu VNPT"; sai serial → báo kèm danh sách serial.
- [ ] Lấy ký hiệu hiện đúng các ký hiệu máy tính tiền của tài khoản.
- [ ] Xuất bill 100.000 → `Thành công` (hoặc `Đã tạo` rồi Kiểm tra lại thành `Thành công`); tổng trên PDF = 100.000.
- [ ] Rút dây mạng lúc đang chờ → `Chưa rõ`; cắm lại, Kiểm tra lại → đúng trạng thái, không sinh hóa đơn thứ hai.
- [ ] Lập thay thế cho hóa đơn vừa xuất → hóa đơn mới `Thành công`, hóa đơn cũ `Đã bị thay thế`, trên trang VNPT hóa đơn cũ ghi "bị thay thế".
- [ ] Tải PDF mở được.

## 2. Kế hoạch implement
1. Thêm tham chiếu `Newtonsoft.Json` (từ `lib/`) cho `Kazuko_FnB.Services`.
2. Cờ `--hddt-may-thu` + ô "URL máy thử" + dòng cảnh báo hộp Xuất (§5.2 chung; làm một lần, dùng cho mọi bên).
3. `Services/EInvoice/Vnpt/`: `VnptClient.cs` (đăng nhập, token, header), `VnptRequest.cs`, `VnptResponse.cs`, `VnptProvider.cs`.
4. Đổi `EInvoiceProviderRegistry`: VNPT dùng `VnptProvider`; xóa định nghĩa ô VNPT trong `UnsupportedEInvoiceProvider`.
5. Selftest `SelfTest.EInvoiceVnpt.cs` với phản hồi mẫu (đã xóa dữ liệu thật).
6. Build x86. Không chạy selftest khi chưa được đồng ý.

## 3. Rủi ro / câu hỏi mở
1. **Client-Id** do ai cấp (VNPT cấp khi ký hợp đồng hay tự tạo trên trang quản trị)? Ảnh hưởng hướng dẫn trong màn cấu hình.
2. Sau `create-and-publish` có phải gọi `send-tax/send-by-fkeys` không, hay VNPT tự gửi cơ quan thuế? Kiểm trên máy thử.
3. Giá trị `TSuat` cho KCT/KKKNT và `HTTToan` (`TM`, `CK`, `TM/CK`) chưa thấy bảng mã trong tài liệu; kiểm trên máy thử.
4. Tên trường lý do thay thế trong `HDon` chưa rõ.
5. Rủi ro: token VNPT hết hạn sau 30 phút; quầy để lâu không xuất thì lần đầu sẽ đăng nhập lại (chậm thêm 1–2 giây).
