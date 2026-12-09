# Màn hình phụ — nghiệm thu, kế hoạch, rủi ro

Mục lục spec: [`index.md`](index.md).

## 1. Acceptance criteria

Kiểm mặc định bằng build; các mục dưới là kiểm tay (selftest chỉ khi Chiến đồng ý).

**Cửa sổ màn hình 2**
- [ ] A1. `CoManHinhPhu` = 30, máy có 2 màn hình: đăng nhập xong cửa sổ phủ kín màn 2, trạng thái Chờ (logo, tên, địa chỉ, điện thoại, câu chào). Phím tắt ở quầy (F10, F11…) vẫn chạy, không bị cửa sổ cướp focus.
- [ ] A2. Chỉ 1 màn hình, hoặc cờ = 0: không có cửa sổ nào, quầy y như trước.
- [ ] A3. Rút màn 2 khi đang chạy → cửa sổ đóng, không lỗi; cắm lại → mở lại ở trạng thái hiện tại.
- [ ] A4. Tắt cờ trong Cấu hình + Ghi dữ liệu → cửa sổ đóng ngay.

**Trạng thái**
- [ ] B1. Thêm/xóa món ở quầy: màn hình phụ **không** đổi (vẫn Chờ).
- [ ] B2. Bấm Thanh toán (F11): màn hình phụ hiện bàn, đủ món (ghi chú, combo `↳`, `[KM]`), Tiền hàng, Giảm giá, Tổng cộng khớp hộp thanh toán từng đồng.
- [ ] B3. Thanh toán thành công → lời cảm ơn + số đã trả trong đúng N giây → Chờ. N = 0 → về Chờ ngay.
- [ ] B4. Thoát hộp thanh toán không trả → Chờ.
- [ ] B5. Thanh toán chung 2 bàn: hiện tên 2 bàn, món mỗi bill có dòng tiêu đề bàn, Tổng cộng = tổng phải trả.
- [ ] B6. Bill 40 món: danh sách tự cuộn, Tổng cộng luôn thấy.
- [ ] B7. Bỏ tích "Hiện địa chỉ" → địa chỉ biến mất ở cả Chờ lẫn Bill, cả cửa sổ lẫn web.

**VietQR**
- [ ] C1. Nhập Chuyển khoản 225.000, tài khoản có VietQR: QR hiện trong ≤ 1 giây; quét bằng app ngân hàng ra đúng tài khoản, đúng 225.000, nội dung = số bill.
- [ ] C2. Đổi số chuyển khoản/tài khoản → QR đổi theo. Chuyển khoản = 0 hoặc tài khoản chưa cài VietQR → không có QR, không báo lỗi trên màn khách.

**Trang web**
- [ ] D1. Bật trang web, quét QR trên tablet → trang hiện Chờ; F11 ở quầy → tablet hiện bill trong ≤ 2 giây.
- [ ] D2. Thu hồi thiết bị → tablet về màn "Cần ghép lại" ở lần hỏi kế; Đổi khóa → mọi thiết bị cũ phải quét lại.
- [ ] D3. Rút mạng tablet → dải "Mất kết nối" sau ~5 giây, nội dung cũ giữ nguyên; nối lại tự hết.
- [ ] D4. Gõ sai token nhiều lần → IP bị khóa tạm như KDS. Khóa của màn hình phụ không mở được `/kds/` hay Order từ xa và ngược lại.
- [ ] D5. Tắt trang web → `/cd/*` trả 404/403; KDS và Order từ xa vẫn chạy.

**Cây hiển thị giá** (cần thiết bị thật; không có thì kiểm bằng cổng COM ảo/terminal)
- [ ] E1. 2 dòng: thêm "Trà đào" SL 2 giá 35.000 → dòng 1 `TRA DAO`, dòng 2 `2x35.000=70.000`; F11 → `THANH TOAN` / tổng.
- [ ] E2. 1 dòng: mỗi lần thêm/xóa món, giảm giá → cây hiện tổng mới, căn phải 8 chữ số.
- [ ] E3. Sai cổng/không cắm thiết bị: bán hàng không chậm, không báo lỗi; nút Thử cây giá báo rõ lỗi cổng.
- [ ] E4. `CoCayHienThiGia` = 0 hoặc cổng trống: không mở cổng nào.

**Chung**
- [ ] F1. Lỗi bất kỳ trong màn hình phụ (logo hỏng, file `.dat` hỏng) không chặn thanh toán; file hỏng → dùng mặc định.
- [ ] F2. Build đạt, `tools/check/Test-Rules.ps1` ĐẠT, mọi file `.cs` mới ≤ 500 dòng, không SQL trong View, không hard-code màu.

## 2. Kế hoạch implement

Đề xuất giao `agy` **1 đợt** (`man-hinh-phu`), ước ~15–18 file mới:

1. **Services/CustomerDisplay/**: `CustomerDisplaySettings` + `CustomerDisplaySettingsStore` (file `.dat`, mặc định khi hỏng); `CustomerDisplayState` (Chờ/Bill/Cảm ơn, phiên bản tăng dần, snapshot bill + VietQR); `CustomerDisplayHub` (giữ trạng thái, hẹn giờ Cảm ơn → Chờ, sự kiện `Changed`); `CustomerDisplaySnapshotBuilder` (từ `PaymentDialogContext` + số đang nhập ở hộp thanh toán, không tính lại tiền).
2. **Services/CustomerDisplay/PoleDisplay**: `PoleDisplayWriter` (SerialPort, hàng đợi nền 1 luồng, nuốt lỗi; `TestWrite` trả lỗi), `PoleDisplayText` (bỏ dấu, định dạng 1 dòng/2 dòng — hàm thuần).
3. **Services/Remote**: `CustomerDisplayRouter` (`/cd/...`, token, 304 theo phiên bản, PNG QR qua `QrPngEncoder`), `CustomerDisplayDeviceStore` (theo mẫu `KdsDeviceStore`), `RemoteOrderServer.CustomerDisplay.cs` (khóa riêng + lockout riêng), `CustomerDisplayWebAssets`; `WebApp/cd/` (`cd.html`, `cd.css`, `cd.js`) nhúng `EmbeddedResource` như KDS.
4. **UI**: `CustomerDisplayForm` (+ `.Layout.cs`, `.Render.cs`) cửa sổ màn 2; `CustomerDisplayScreenManager` (mở/đóng theo cờ + số màn hình, `DisplaySettingsChanged`); `CustomerDisplayDialog` (+ `.Layout.cs`) hộp cài đặt; nút trong `ConfigDialog`.
5. **Móc vào luồng có sẵn** (sửa nhỏ): `ServiceOrderView.Payment.cs` (DoPay/DoGroupPay → Bill; đóng hộp → Cảm ơn/Chờ); `PaymentDialog.Actions.cs` (đổi Chuyển khoản/tài khoản → cập nhật VietQR); chỗ thêm món + tính lại tổng ở quầy → `PoleDisplayWriter`; khởi động/đăng xuất → `CustomerDisplayScreenManager`; `RemoteOrderHost` → đăng ký router.
6. Không đổi `DATA.FDB`, không thêm khóa `SCONFIG`.

## 3. Rủi ro

- **R1.** Cửa sổ không lấy focus nhưng vẫn phải vẽ lại khi đổi trạng thái: dùng `ShowWithoutActivation` + `WS_EX_NOACTIVATE`; kiểm A1 trên máy thật.
- **R2.** Cây giá thật khác chuẩn (mã xóa màn khác ESC/POS): giữ đúng byte như app gốc; thiết bị khác thì ghi nhận, không đoán.
- **R3.** `SerialPort` mở/đóng mỗi lần có thể chậm (~50–200 ms): chạy nền nên không chặn quầy; nhiều lần liên tiếp thì bỏ lần cũ chưa ghi.
- **R4.** `CoManHinhPhu` đang = 30 trên CSDL mẫu: quán có 2 màn hình sẽ thấy cửa sổ ngay sau khi cập nhật — đúng ý app gốc, nhưng cần báo trong ghi chú phát hành.
- **R5.** Trang web chỉ có trạng thái của máy chạy máy chủ LAN (Q1).

## 4. Câu hỏi mở

- **Q1.** FnB chạy Firebird embedded nên thường chỉ một máy quầy; nếu quán chạy hai máy quầy, màn hình phụ web chỉ theo máy chủ LAN. Đề xuất: chấp nhận ở đợt này. [mặc định Claude]
- **Q2.** Hủy hộp thanh toán thì về Chờ (đề xuất), hay giữ bill trên màn tới khi chọn bàn khác?
- **Q3.** Dòng phí dịch vụ/thuế/đặt cọc trên màn khách: đề xuất hiện khi ≠ 0 (app gốc không có các dòng này). [mặc định Claude]
- **Q4.** Có cần nút bật/tắt màn hình phụ nhanh ngay ở màn Sử dụng dịch vụ không? Đề xuất: không, dùng ô cấu hình có sẵn.
