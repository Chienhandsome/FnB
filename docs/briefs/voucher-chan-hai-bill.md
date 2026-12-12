# Voucher: chặn hai bill chưa trả cùng một voucher (KM2)

- Quyết định: Chiến 12/12/2026, "chặn", y hệt gốc (`Nhập coupon`: `SELECT COUNT(*) FROM TDONHANG WHERE DVOUCHERID = ...`, không lọc đã thanh toán).
- Đã làm: `ServicePaymentRepository.BuildValidatedVoucherIn` bỏ điều kiện `DATHANHTOAN = 30`; vẫn loại bill đã xóa (`STATUS = -30`) và `excludeBillIds` (bill đang thanh toán). `LoadAvailableVouchers` dùng chung nên danh sách voucher chọn được cũng bỏ voucher đang gắn vào bill chưa trả.
- Không đổi: danh mục voucher (`GiftVoucherRepository`), vì là màn khác.
- Kiểm: MSBuild đạt, `Test-Rules.ps1` ĐẠT. Selftest có sẵn chỉ kiểm voucher ở bill đã trả nên không xung đột.
- Chưa kiểm: ca hai bill chưa trả cùng voucher (chưa có selftest; xin Chiến cho chạy hoặc bấm tay). Chưa commit.
