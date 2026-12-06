# Đối chiếu công thức app gốc với bản viết lại (06/12/2026)

Base `e0965c5`. Nguồn gốc: [tiền bill](cong-thuc-nghiep-vu.md), [kho, giá vốn](cong-thuc-kho-gia-von.md), [công nợ](cong-thuc-cong-no.md). Bản mới: `Kazuko_FnB.Services` (`OrderCalculator`, `MoneyRounding`, `PaymentAllocationRules`, `TableService.Payment.Execute`, `PurchaseRules`, `CostRecalcEngine`), `Kazuko_FnB.Data` (`DebtRepository`, `SqlReportB2Sql`, `SqlReportB4Sql`). Chỉ đọc mã; bản chép DB mẫu không có hóa đơn nào nên **chưa đo số trên dữ liệu**. Mỗi chỗ ghi: công thức gốc, code hiện tại, mức ảnh hưởng (Cao/TB/Thấp), trạng thái.

## 1. Đã khớp (đọc kỹ, không cần sửa)

- Thành tiền dòng, tổng bill, phí, thuế, làm tròn: `OrderCalculator.CalcLineAmount/CalcTotalsFromSubtotal` đúng thứ tự gốc (`NH:1966-2124`); `MoneyRounding` = `AwayFromZero` theo bội `LamTronTien`. Hai nhánh gộp/riêng giảm giá cho cùng kết quả khi bỏ tiền giờ.
- Kiểm tính hợp lệ: `OrderCalculator.ValidateInvoice` khớp `SH` `DuLieuHoaDonOk` (10 đ, 1.000 đ, làm tròn dòng `AwayFromZero`).
- Chia tiền một bill: `TienThanhToan`, `CongNo = TongCong - TienThanhToan` cho cùng kết quả với `TienNo` của hộp gốc, kể cả `-noCu` khi khách trả bớt nợ cũ (xét ví dụ bill 100.000, nợ cũ 50.000, trả 150.000: gốc `TienNo = -50.000`, mới `-50.000`).
- Phiếu nhập kho: dòng `Round(…,0)` ToEven, giảm % theo bội 100 ToEven, thuế và tổng không làm tròn (`PurchaseRules`).
- Lãi gộp, XNT, công nợ: SQL gốc chép nguyên văn (`SqlReportB2Sql.cs`, `SqlReportB4Sql.cs`), kể cả các điểm lạ ở mục 3.
- Tồn kho `GetStockBalance` cùng cấu trúc `SUM(SLNHAP - SLXUAT)` với `LOAI <> 0 hoặc đã thanh toán`.

## 2. Lệch hoặc khác có chủ ý, cần xác nhận

| # | Công thức gốc | Code hiện tại | Ảnh hưởng | Trạng thái |
|---|---|---|---|---|
| L1 | `CONNO = (KhachDua < TONGCONG) ? 30 : 0`, chỉ so tiền mặt khách đưa (`NH:2876`). Trả bằng thẻ/CK/voucher hết bill vẫn ra 30 | `ConNoFlag = CongNo > 0 ? 30 : 0` (`PaymentAllocationRules.cs:184`) | Thấp: trong export không có nơi nào đọc cờ này (báo cáo "Chi tiết hoạt động" chỉ dùng cột `CONGNO`) | Mới đúng ý nghĩa hơn. Câu hỏi C1 |
| L2 | Bill nhóm (`NHOMGUID`): chỉ ghi `TIENTHANHTOAN`, `KHACHDUA`, `TRALAI`…; không ghi `TIENMAT/CHUYENKHOAN/THE/CONGNO/CONNO/DIEM/SOTT`; thứ tự bill theo truy vấn không `ORDER BY`; tiền dư bỏ (`NH:2787-2823`) | Phân bổ theo thứ tự `BATDAU`, số phiếu; ghi đủ cột từng bill; chuyển khoản dư và tiền trả lại dồn vào bill cuối (`PaymentAllocationRules.cs:92-209`) | TB: báo cáo quỹ và công nợ theo bill của nhóm khác app gốc (gốc thiếu số liệu tiền mặt/CK của nhóm) | Cố ý theo spec (`quy-tien.md` §4.8, Q15–Q18). Cần Chiến xác nhận riêng cho `CONGNO` từng bill nhóm (C2) |
| L3 | Nhóm có cọc: `tienThanhToan += datTruoc` rồi `TIENTHANHTOAN = Min(tienThanhToan, Max(0, TONGCONG - datTruoc))` (`NH:2808-2811`): suy ra `TIENTHANHTOAN` của nhóm có cọc **không gồm cọc**, khác bill đơn (`datTruoc + …`) | `TienThanhToan = depUsed + applied` luôn gồm cọc | TB: công nợ khách = `TONGCONG - TIENTHANHTOAN` nên bill nhóm có cọc trong app gốc có thể hiện nợ ảo bằng đúng số cọc nếu gắn khách. Chưa đo | Chưa rõ, C4 |
| L4 | `HuyBill` lưu `TDONHANGHUY.TIENGIAMGIA = dhRow.TILEGIAMGIA` (ghi % vào ô tiền, `Quản lý bán hàng code.cs:578`) | Ghi tiền (`BillAdjustService.Cancel`, P4) | Thấp: chỉ bảng hủy | Đã chốt trong spec, sửa lỗi gốc |
| L5 | `GetTonKho` không lọc `STATUS`, loại `LOAI` NULL (`TK:272-276`); XNT có `STATUS = 30` và nhận `LOAI IS NULL` (`RP …cc7ff016/code.cs`). Hai nơi của gốc tự không khớp | Một công thức: `STATUS = 30` và `LOAI <> 0 hoặc LOAI = 0 đã thanh toán` | Thấp trên DB sạch; khác chỉ khi có chứng từ `STATUS <> 30` hoặc `LOAI` NULL | Đã chốt T4 (03/12). C5 |
| L6 | Giá vốn: `Round(…,2)` mặc định (ToEven); `ton == 0` thì giá 0; không nhánh `ton < 0`; không xóa `giaTri` khi `ton = 0`; mặt hàng không thuộc nhóm tính bị ghi về 0; lọc không `STATUS`/`DATHANHTOAN` (`GV:327`, `417-433`, `257-280`) | `AwayFromZero`; `ton <= 0` giữ giá tháng trước; `ton = 0` thì `giaTri = 0`; không ghi đè về 0; chỉ bill đã thanh toán, phiếu `STATUS = 30` (`CostRecalcEngine.cs:104-121`) | Thấp–TB: ToEven và AwayFromZero khác nhau chỉ khi đúng `…5` ở số lẻ thứ 3; còn lại chốt T1–T4 (03/12) | T1–T4 đã chốt. Riêng làm tròn và `giaTri = 0`: C6 |
| L7 | Phiếu nhập giảm theo tiền: `TILEGIAMGIA = 100*tien/TIENHANG` không làm tròn (`PN:77`) | `Round(…, 2, AwayFromZero)` (`PurchaseRules.cs:104`) | Thấp: chỉ cột tỉ lệ, `TIENGIAMGIA` không đổi | Chưa chốt |
| L8 | Công nợ khách/NCC: không lọc `TDONHANG.STATUS`; `TTHUCHI` không lọc `STATUS`, không loại `TDATHANGID` (`RP …2fec6d44`, `…14b4bc7d`) | Thêm `STATUS = 30`, `TTHUCHI.STATUS <> -30`, `TDATHANGID` rỗng (`DebtRepository.cs:11-15`) | Thấp–TB: khác khi có phiếu cọc không tick `KHONGTHAYDOICONGNO` hoặc bản ghi `STATUS` khác 30 | Theo `cong-no.md`. C5 |
| L9 | Bán lẻ làm tròn kiểu ToEven bội 100, tổng ToEven (`Hóa đơn bán hàng code.cs:1627-1634`) | Không có màn bán lẻ; báo giá/đặt bàn dùng `LamTron` | Không có | Đã ghi ở `doi-chieu-tien-kho.md` §5 |

## 3. Điểm lạ nguyên văn trong app gốc (bản mới đã chép theo)

- **Lãi gộp dùng `DMATHANG.GIAVON` hiện tại**, không phải `TDONHANGCHITIET.GIAVON` đã chốt lúc tính lại. Đổi giá vốn thì lãi của tháng cũ đổi theo. Ảnh hưởng TB.
- **Chỉ trừ `TILEGIAMGIA`**, không dùng `TIENGIAMGIA` dòng. Nếu dòng giảm theo tiền mà `TILEGIAMGIA` lưu 0 thì lợi nhuận bỏ qua giảm giá dòng. `UpdateThanhTien` (`NH:1970-1973`) không tính lại `TILEGIAMGIA` ở nhánh giảm theo tiền; bản mới `RecalcLine` có tính (làm tròn 2 số lẻ). Ảnh hưởng TB, C7.
- **"GIẢM GIÁ TỔNG BILL" ở bản chi tiết** chỉ lọc `NGAY` (gồm bill chưa thanh toán và phiếu kho). Bản tổng hợp lọc `LOAI = 0 AND DATHANHTOAN = 30`. Ảnh hưởng TB.
- **Lãi gộp giá nhập**: bản tổng hợp chia `QUYDOI`, bản chi tiết nhân `QUYDOI`: hai báo cáo cho hai con số khác nhau cùng một mặt hàng.
- **Công nợ NCC**: báo cáo tổng hợp cộng `CHI - THU` (phiếu chi làm tăng nợ), báo cáo theo kỳ trừ; màn danh sách đo thật theo hướng trừ.
- `LamTron(x)` của nhà hàng và `Round` của bán lẻ/phiếu nhập khác kiểu (AwayFromZero và ToEven): đúng như gốc, đừng gộp chung.
- `DuLieuHoaDonOk` ở gốc không tính `BILLKHAC`; bản mới cũng không.

## 4. Câu hỏi cho Chiến (mỗi câu một quyết định)

- **C1 (L1).** Cờ `CONNO`: giữ cách mới (có nợ thật thì cờ = 30) hay làm đúng gốc (chỉ so tiền mặt khách đưa)? Ví dụ bill 100.000, khách trả hết bằng chuyển khoản, tiền mặt 0: gốc ghi cờ nợ, mới ghi 0. Đề xuất: giữ mới, vì không tìm thấy chỗ nào đọc cờ.
- **C2 (L2).** Bill nhóm: ghi `CONGNO` và `TIENMAT/CHUYENKHOAN/THE` từng bill như hiện tại (gốc để trống) có đúng ý không? Ví dụ 2 bàn gộp trả chuyển khoản 300.000: gốc báo cáo quỹ không thấy khoản CK, mới thấy. Đề xuất: giữ mới.
- **C3 (công nợ NCC).** Báo cáo tổng hợp công nợ NCC của app gốc cộng phiếu chi vào nợ (ngược với màn danh sách và báo cáo theo kỳ). Bản mới đang trừ ở mọi nơi. Đề xuất: giữ trừ (phiếu chi trả NCC làm nợ giảm).
- **C4 (L3).** Bill nhóm có tiền cọc và có gắn khách: có cần công nợ khách bằng `TONGCONG - TIENTHANHTOAN` không tính cọc là nợ không? Cần đo bằng app gốc (tạo nhóm 2 bàn có cọc 30.000, bill 100.000, trả đủ, xem nợ khách) trước khi chốt; chưa đo.
- **C5 (L5, L8).** Chứng từ `STATUS <> 30` hoặc `LOAI` rỗng có tồn tại trong dữ liệu thật của quán không? Nếu có, gốc tính chúng vào tồn và công nợ, bản mới bỏ. Đề xuất: giữ bản mới nhưng đếm trên DB thật của khách trước khi bàn giao.
- **C6 (L6).** Giá vốn: giữ `AwayFromZero` hay đổi về ToEven như gốc? Ví dụ 0,125 làm tròn ra 0,13 (mới) hay 0,12 (gốc). Đề xuất: giữ mới (khác nhau ≤ 0,01 đ trên một đơn vị).
- **C7 (điểm lạ lãi gộp).** Giữ nguyên văn SQL gốc (lãi dùng giá vốn hiện tại, chỉ trừ % giảm dòng, "GIẢM GIÁ TỔNG BILL" bản chi tiết không lọc) hay sửa cho nhất quán? Hiện bản mới giữ nguyên để khớp số với app gốc. Đề xuất: giữ đến khi khớp xong toàn bộ, rồi hỏi lại từng điểm.

## 5. Chưa kiểm được

- Chưa chạy app gốc để so số (DB mẫu không có hóa đơn). Các ví dụ ở C1–C4 cần tạo dữ liệu thử trên bản chép ngoài repo.
- `Shared.TinhGia` (tiền giờ), `GetSoTT`, chọn kho `GetKhoHang`, `XuatVatTu` chi tiết: ngoài phạm vi lần này (tiền giờ bỏ; xuất vật tư đã có `doi-chieu-tien-kho.md`).
- `Phiếu xuất/chuyển kho/kiểm kê`, `Tồn quỹ`: chỉ dẫn chiếu ở các tài liệu cũ, không đọc lại.

## 6. Chiến chốt 06/12/2026

C1–C7 đồng ý theo đề xuất: C1 giữ cờ `CONNO` mới; C2 giữ ghi đủ cột bill nhóm; C3 phiếu chi NCC làm nợ giảm ở mọi nơi; C4 đã xét 06/12: bill nhóm `NHOMGUID` chỉ tạo bằng nút "Ngắt giờ" (`Sử dụng dịch vụ code.cs:226-260`), nút này chỉ hiện khi `CoNgatGio` (ứng dụng BIDA hoặc `ChoPhepDungNhieuBangGiaTrenBill = 30`); DB mẫu cả hai đều 0, màn chính app gốc không có nút. Không dựng được tình huống trên cấu hình này, nên coi là ngoài phạm vi (liên quan tiền giờ); không đo; C5 giữ lọc `STATUS = 30`, đếm trên DB thật trước bàn giao; C6 giữ làm tròn ra xa số 0; C7 giữ nguyên văn SQL lãi gộp đến khi khớp xong.
