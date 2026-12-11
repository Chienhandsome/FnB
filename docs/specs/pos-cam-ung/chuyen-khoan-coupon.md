# Chuyển khoản và coupon trong thanh toán cảm ứng

- Trạng thái: **ĐÃ DUYỆT** (Chiến bảo "làm luôn" phần POS còn thiếu, 11/12/2026)

## Bối cảnh
Màn xác nhận thanh toán cảm ứng gốc có ô **Chuyển khoản** + **Tài khoản** (`CoThanhToanChuyenKhoan`) và **Coupon**
(`CoThanhToanVoucher`). Bản cảm ứng mới chưa có cả hai (`Transfer` luôn 0). Desktop `PaymentDialog` đã có đủ.

## Quy tắc
Tiền, kiểm tra, ghi sổ **y như desktop** (`ExecutePayment`, `FundRules`, `PaymentAllocationRules`); không viết
công thức hay đường lưu riêng.

1. **Chuyển khoản** (chỉ hiện khi `CoThanhToanChuyenKhoan` bật): nhập bằng bàn phím số như ô Thẻ. Đổi số tiền thì
   gợi ý lại Khách đưa = phải trả trừ coupon, thẻ trả trước, điểm, thẻ, chuyển khoản (không âm).
2. **Tài khoản:** một nút chọn dùng chung cho Thẻ và Chuyển khoản, hiện khi một trong hai cấu hình bật. Thiếu tài
   khoản thì báo như desktop.
3. **Coupon** (chỉ hiện khi `CoThanhToanVoucher` bật), như màn gốc:
   - `LuaChonVoucherTuDanhSach` bật: ô là nút, chạm mở hộp **nhập mã coupon** (bàn phím trên màn hình); kiểm mã bằng
     `ValidateVoucherCode` như desktop, đúng thì lấy giá trị và ID, sai thì báo và không đổi gì.
   - Tắt: nhập thẳng số tiền bằng bàn phím số.
   - Có nút bỏ coupon (về 0, bỏ ID).
4. Lùi lại, đổi một ô thì các ô khác giữ nguyên; công nợ, trả lại, thanh toán gộp theo luật hiện có.
5. Màn hình phụ: `TransferAmount` và tài khoản lấy từ hai ô mới, để VietQR hiện như desktop
   ([man-hinh-phu-cam-ung.md](man-hinh-phu-cam-ung.md)).
6. Cấu hình tắt cả hai: hộp thanh toán giữ nguyên như trước.

## Không làm
Đổi luật voucher/chuyển khoản ở service; chọn coupon từ danh sách (màn gốc cảm ứng chỉ nhập mã); đổi desktop.

## Nghiệm thu
1. Tắt cấu hình: không thấy hai ô, bố cục không đổi.
2. Phải trả 100.000, chuyển khoản 100.000 có tài khoản: Khách đưa 0, Trả lại 0; đóng bill ghi `CHUYENKHOAN`,
   tài khoản, quỹ **giống hệt** hóa đơn tương tự đóng bằng desktop.
3. Chuyển khoản > 0 chưa chọn tài khoản: bị chặn, bill chưa đóng.
4. Coupon bằng mã hợp lệ: `VOUCHER`, `DVOUCHERID` giống desktop; mã sai, quá hạn, đã dùng: báo đúng câu, không đổi.
5. Coupon nhập tay khi tắt chọn từ danh sách: trừ đúng; coupon lớn hơn phải trả: Trả lại theo desktop.
6. Coupon + điểm + thẻ trả trước + chuyển khoản cùng lúc: gợi ý Khách đưa và số ghi đúng như desktop.
7. VietQR trên màn hình phụ đúng số chuyển khoản.
8. Không cắt chữ ở 1366×768 và 1024×768 với mọi ô cùng hiện. Build sạch, `Test-Rules.ps1` đạt, file mới ≤ 500 dòng.
9. Selftest: viết ca mới, chỉ chạy khi Chiến đồng ý.
