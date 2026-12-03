# Đối chiếu tiền, kho với mã app gốc (đợt 1, 03/12/2026)

Base `0099f5e`. Nguồn: `POS_TAP_SRC_EXPORT` và bản copy `POS TAP/Database/DATA.fdb`. Chưa chạy app gốc để đối chiếu số; chưa sửa code.

## 1. Công thức ẩn trong bố cục form
Lưới `GridMapper` lưu công thức cột ở `layout.xml`, thuộc tính `ViewConfig` (base64, bên trong là XML có `FORMULA`, `COLID`, `KHONGTAOCOT`). `GridMapper.CalculateRow` (`No1Lib.Sys`) đọc `FORMULA` của cột. Các vòng rà 19/11 chỉ xem `AELAYOUT`/`SCOLUMN` nên bỏ sót. Quét mọi `layout.xml`: 13 công thức.

| Form, lưới | Cột = công thức |
|---|---|
| Phiếu xuất kho, `detail` | `THANHTIEN = SLXUATCHUAQUYDOI*DONGIA*(1-TILEGIAMGIA/100)` |
| Phiếu chuyển kho, `detail` | `THANHTIEN = SLNHAPCHUAQUYDOI*DONGIA*(1-TILEGIAMGIA/100)` |
| Phiếu kiểm kê, `detail` | `SLNHAP = IIF(SLTHUCTE>SLHETHONG, SLTHUCTE-SLHETHONG, 0)`; `SLXUAT = IIF(SLTHUCTE>SLHETHONG, 0, SLHETHONG-SLTHUCTE)`; hai cột `CHUAQUYDOI` cùng công thức nhưng không tạo cột |
| Báo giá, Đặt hàng | `THANHTIEN = SOLUONG*DONGIA*(1-TILEGIAMGIA/100)` |
| Hóa đơn bán hàng, `grTraLai` | `THANHTIEN = -SLNHAP*DONGIA*(1-TILEGIAMGIA/100)` (không tạo cột); `THANHTIENDUONG = SLNHAPCHUAQUYDOI*DONGIA*(1-TILEGIAMGIA/100)` |
| Quản lý bán hàng, `grTraLai` | như trên, `THANHTIEN` dùng `SLNHAPCHUAQUYDOI` |
| Chi tiết bán hàng theo mặt hàng | `SLXUAT = SLXUAT-SLNHAP` |

## 2. Bản viết lại lệch app gốc (đã sửa ở `17d9cf8`)
1. **Phiếu xuất, chuyển kho thiếu chiết khấu dòng.** Gốc: cột `TILEGIAMGIA` được tạo, sửa được; `THANHTIEN` chỉ đọc, có trừ chiết khấu. Mới: không có cột, `THANHTIEN = SL × ĐƠN GIÁ`. Ví dụ 2 × 50.000, giảm 10%: gốc 90.000, mới không nhập được (100.000).
2. **Làm tròn thành tiền xuất, chuyển.** Công thức gốc không làm tròn, cột lưu 2 số lẻ. Mới làm tròn 0. Ví dụ 1,5 × 12.345: gốc 18.517,5, mới 18.518. (Suy từ mã và kiểu cột, chưa đo trên app gốc.)
3. **Kiểu làm tròn phiếu nhập.** Gốc `Math.Round(x, 0)` (về số chẵn); mới `AwayFromZero` (`PurchaseRules.CalcLineAmount`, giảm giá theo %). Ví dụ 0,5 × 25 = 12,5: gốc 12, mới 13. Tiền hàng 5.000 giảm 5%: gốc 200, mới 300.

## 3. Câu TẠM giải được bằng bằng chứng
- #42.3: có công thức (mục 1, 2). Bác giả định "SL × đơn giá" ở phần chiết khấu và làm tròn.
- #42.4: `SFORM.NOTEMPLATE`: `PN`, `PX`, `PCK`, `PKK` + `(yy)/(*****)`. Ảnh màn bản mới hiện `PCK26/00001`, `PKK26/00001`.
- #47.3 (một phần): nhận định "gốc thiếu `SLNHAP`/`SLXUAT` khi bật 2 đơn vị tính" không đứng vững, vì lưới kiểm kê có công thức cho hai cột này. Cách bản mới ghi đủ hai cặp không phải sửa lỗi gốc.
- #50.1: CSDL mẫu có 5 loại khuyến mại (Giảm giá tổng bill, theo nhóm hàng, % theo sản phẩm, tiền theo sản phẩm, Mua x tặng y).

## 4. Còn treo
- Cần chạy app gốc: #42.1 (thu nợ theo đơn), #42.2 (dấu công nợ nhà cung cấp, xuất trả), mục 2.2.
- Cần Chiến quyết (bản mới cố ý khác gốc): #47.1, #47.2, #50.3.
- Chưa đọc: #50.1 cột lưu số tiền của "Giảm giá tiền theo sản phẩm"; công thức bán hàng ngoài các lưới trên (làm tròn: xem mục 5).

## 5. Làm tròn ở bán hàng (rà 03/12, base `10c6713`; đọc mã, chưa đo trên app gốc)

| Chỗ | App gốc | Bản viết lại | Kết luận |
|---|---|---|---|
| Hóa đơn nhà hàng, thành tiền dòng (`UpdateThanhTien`) | `DONGIA × SL × (1 − %)` hoặc trừ tiền giảm, không làm tròn | `OrderCalculator.CalcLineAmount` như vậy | Khớp |
| `LamTron` tiền hàng, giảm giá, phí, thuế, tổng | bội `LamTronTien`, `AwayFromZero` | `MoneyRounding.RoundToStep` như vậy | Khớp |
| % giảm / phí suy từ tiền | 2 số lẻ, `AwayFromZero` | như vậy | Khớp |
| Báo giá, đặt bàn | khác (bội 100, thuế/tổng không tròn) | dùng `LamTron` | Cố ý khác, đã chốt 21/11 (`specs/bao-gia-ban-hang.md` Q1/P1) |
| Form `Hóa đơn bán hàng` (bán lẻ) | giảm theo %: bội 100 về số chẵn; tổng: bội `LamTronTien` về số chẵn; % dòng 2 số lẻ về số chẵn | không thấy màn riêng | Không có gì để sửa; khi làm bán lẻ phải theo kiểu về số chẵn, không dùng `MoneyRounding` |

- Form `Hóa đơn bán hàng` không có menu trong POS TAP (`huong-dan-kien-truc-va-ui-cho-claude.md`). `Quản lý bán hàng` gốc có đoạn tính cùng kiểu bán lẻ (`mapper_OnCalculation`); chưa xác minh POS TAP có chạy tới đoạn đó không.
- Chưa đọc: `Shared.DuLieuHoaDonOk` gốc (không có trong bản export); bản mới cho lệch 10đ nên kiểu làm tròn dòng ở bước kiểm không đổi tiền lưu.
- Tiền giờ bỏ qua (ngoài phạm vi).
