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
- #42.1, #42.2 đã đối chiếu trên app gốc (mục 6). Mục 2.2 (làm tròn phiếu xuất) đã đo, xem mục 7.
- #47.1, #47.2, #50.3: Chiến chốt 03/12 giữ như bản mới (#50.3 vốn giống app gốc). Mã phiếu nhập gốc chỉ thấy tính lại giá vốn sau khi lưu.
- #50.1 đã đọc xong, xem mục 8. Chưa đọc: công thức bán hàng ngoài các lưới trên (làm tròn: xem mục 5).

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

## 6. Đối chiếu công nợ trên app gốc đang chạy (03/12, bản chép ngoài repo, dữ liệu thử)

**Thu nợ khách (#42.1).** Khách có hai bill 200.000 và 150.000. Nút "Thanh toán" ở Công nợ khách hàng mở hộp **Phiếu thu** thường, điền sẵn tổng nợ; thu 250.000 thì còn nợ 100.000.
- Ghi đúng một dòng `TTHUCHI`: `LOAI = 0`, `THU = 250000`, `DKHACHHANGID`, `LAPHIEUTHUCONGNO = 0`, `KHONGTHAYDOICONGNO = 0`.
- Không ghi `TCHITIETTHANHTOAN`, không sửa `TIENTHANHTOAN` của bill. Không phân bổ theo đơn; chi tiết là một danh sách bill và phiếu thu có cột "Lũy kế".
- Bản mới (Chiến chốt 27/11 phân bổ theo đơn) ghi thêm `LAPHIEUTHUCONGNO = 30` và `TCHITIETTHANHTOAN`. Tổng nợ theo công thức vẫn khớp. Chưa kiểm app gốc đọc các dòng thêm này thế nào.

**Công nợ nhà cung cấp (#42.2).** Nhập 1.000.000 trả 300.000; xuất trả 200.000 trả lại 50.000; phiếu chi trả NCC 100.000.

| Chỗ ở app gốc | Có phiếu chi | Bỏ phiếu chi |
|---|---|---|
| Danh sách, cột "Còn nợ" và TỔNG | 350.000 | 450.000 |
| Chi tiết, "Lũy kế" dòng cuối | 450.000 | 550.000 |

- Phiếu chi trả NCC làm nợ giảm: khớp bản mới (T2).
- Xuất trả: chi tiết đảo dấu cả tổng và tiền thanh toán (550.000); danh sách chỉ đảo tổng, vẫn trừ 50.000 (450.000). App gốc tự lệch đúng 2 lần số tiền thanh toán của phiếu xuất trả. Bản mới theo cách của chi tiết (T3). **Chiến chốt 03/12: giữ 450.000**, cố ý khác danh sách của app gốc.

## 7. Làm tròn phiếu xuất, đo trên app gốc (04/12, bản chép ngoài repo)

| Nhập | `THANHTIEN` dòng đã lưu | `TIENHANG`, `TONGCONG` |
|---|---|---|
| 11,5 × 12.345 | 141.967,5 (không làm tròn tới đồng) | giảm 7%: hiện 132.029,78 |
| 0,5 × 1,01 = 0,505 | 0,50 | 0,51 |
| 0,5 × 1,03 = 0,515 | 0,51 | 0,52 |

- Suy ra: gốc cắt thành tiền dòng ở 2 số lẻ, còn tổng là tổng chưa cắt rồi làm tròn 2 số lẻ ra xa số 0.
- Bản mới (`StockDocumentRules`): dòng làm tròn 2 số lẻ về số chẵn, tổng là cộng các dòng đã làm tròn. Lệch tối đa 0,01 đ mỗi dòng.
- Phiếu chuyển chưa đo (cùng kiểu công thức). **Chưa sửa**, chờ Chiến chốt (issue #82).

## 8. "Giảm giá tiền theo sản phẩm" (#50.1)

- `STABLEDESC` của `DDOTKHUYENMAI` có loại `8be106e5-37b5-4523-8eec-a7c6ea0d40f9` nhưng form gốc chỉ có tab nhập và nhánh bán cho 8 loại khác. Loại này không có tab, không có nhánh áp dụng khi bán.
- Kết luận: app gốc không lưu số tiền của loại này vào cột nào. Việc bản mới lưu vào `GIABAN` (spec danh mục khuyến mại, T1) là phần thêm, giữ nguyên.
