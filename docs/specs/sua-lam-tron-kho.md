# Spec: phiếu kho tính tiền đúng app gốc

- Trạng thái: **ĐÃ IMPLEMENT** (`17d9cf8`), chờ selftest cuối. **ĐÃ DUYỆT** (Chiến, 03/12/2026: "Ừ, sửa cả ba"). Base `6cc46f0`. Bằng chứng: [đối chiếu tiền kho](../doi-chieu-tien-kho.md).
- Loại: nặng (tiền, kho). Không đổi cấu trúc CSDL, không sửa dữ liệu đã lưu.

## Quy tắc
1. Phiếu xuất khác và chuyển kho có cột "% giảm" (`TILEGIAMGIA` của dòng, 0–100, sửa được). `THANHTIEN = SL chưa quy đổi × DONGIA × (1 − TILEGIAMGIA/100)`. Chuyển kho: dòng xuất đối ứng chép cả % giảm.
2. `THANHTIEN` phiếu xuất, chuyển giữ 2 số lẻ (về số chẵn), không làm tròn đến đồng; lưới hiện số lẻ khi có.
3. Làm tròn đến đồng về số chẵn (như `Math.Round(x, 0)` của gốc) ở: `THANHTIEN` phiếu nhập, đơn giá suy ngược từ thành tiền, `TIENGIAMGIA` theo % của phiếu nhập, xuất, chuyển.

Thành tiền ở phiếu xuất, chuyển: khóa như app gốc (Chiến 03/12: "Khóa như app gốc", `0df131c`); phiếu nhập vẫn sửa được. Không đổi: bán hàng chưa rà.

## Tiêu chí nghiệm thu
- [x] Xuất 2 × 50.000 giảm 10%: thành tiền 90.000; mở lại phiếu còn đủ % giảm. (lưu, đọc lại trên bản copy)
- [x] Chuyển kho tương tự; cả dòng nhập và dòng đối ứng lưu % giảm và thành tiền.
- [x] Xuất 1,5 × 12.345: thành tiền 18.517,5.
- [ ] Nhập 0,5 × 25: thành tiền 12. Tiền hàng 5.000 giảm 5%: tiền giảm 200. (mới đọc mã và build; chờ selftest)
- [x] Build không lỗi, không thêm cảnh báo; mỗi file `.cs` mới không quá 500 dòng.
- [ ] Có ca selftest cho các số trên (đã viết `SelfTest.StockRounding.cs`, chưa chạy).
