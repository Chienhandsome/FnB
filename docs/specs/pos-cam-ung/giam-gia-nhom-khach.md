# Giảm giá theo nhóm khách khi chọn khách (màn gọi món, desktop và cảm ứng)

- Trạng thái: **ĐÃ DUYỆT** (Chiến chọn "Y hệt gốc, cả hai", 11/12/2026)

## Gốc
`Hóa đơn nhà hàng/ts_code.cs`: `CapNhatGiamGia`, `SetGiamGiaTheoNhom`, chạy khi ô khách đổi giá trị.

## Quy tắc
Làm trong `TableService.UpdateBillMeta`, cùng transaction, **chỉ khi khách thực sự đổi** (gắn, đổi, bỏ). Sửa số khách,
ghi chú, hay lưu lại đúng khách cũ thì không đụng giảm giá.

1. **Từng dòng:** tỉ lệ = tỉ lệ nhóm theo loại đồ (đồ ăn `TILEGIAMDOAN`, đồ uống `TILEGIAMDOUONG`, khác
   `TILEGIAMDOKHAC`, dịch vụ `TILEGIAMDICHVU`), giảm theo %. **Ghi đè cả giảm tay**. Khuyến mại tự động lớn hơn thì
   lấy khuyến mại. Dòng bỏ qua giống `ApplyGroupDiscount` (món con combo, nguyên liệu, hàng tặng).
2. **Giảm tổng:** theo %, = lớn hơn giữa khuyến mại tự động và nhóm. Tỉ lệ nhóm là `TILEGIAMGIA` khi
   `GopChungGiamGiaTienGioVaTienHangLamMot` bật, `TILEGIAMGIATIENHANG` khi tắt (**không** lấy cột kia dự phòng).
   Giảm tổng tay trước đó (kể cả theo tiền) bị thay. Tiền giờ đã bỏ khỏi phạm vi.
3. Bỏ khách, hoặc khách không có nhóm: tỉ lệ nhóm = 0 (còn lại khuyến mại tự động).
4. Không đòi quyền giảm giá hay mật khẩu (gốc tự áp). Không đổi hạng khách.
5. Màn cảm ứng và desktop vẽ lại bill sau khi chọn khách; cây giá nhận tổng mới.

## Không làm
Món thêm **sau** khi đã chọn khách không tự giảm theo nhóm (đúng gốc). Màn Điều chỉnh hóa đơn giữ nguyên.

## Nghiệm thu
1. Nhóm: ăn 10, uống 20, tổng 5, hàng 8. Bill 2 loại món, 1 dòng đã giảm tay 50%: chọn khách → dòng 10% và 20%,
   giảm tổng 5% (gộp bật) hoặc 8% (gộp tắt), tiền đúng.
2. Bỏ khách → mọi dòng và giảm tổng về 0 (không có khuyến mại).
3. Đang có giảm tổng theo tiền: chọn khách → thành % của nhóm, số tiền giảm tính lại đúng.
4. Khuyến mại tự động lớn hơn tỉ lệ nhóm thì giữ khuyến mại; nhỏ hơn thì lấy nhóm.
5. Đổi số khách hoặc ghi chú (khách giữ nguyên): giảm giá không đổi.
6. Desktop và cảm ứng ghi DB giống nhau; thanh toán và trừ điểm tính trên tổng mới.
7. Build sạch, `Test-Rules.ps1` đạt, file mới ≤ 500 dòng. Selftest: viết ca mới, chỉ chạy khi Chiến đồng ý.
