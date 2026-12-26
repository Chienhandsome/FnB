# Trả món đã gửi bếp thì báo hủy cho bếp

- Trạng thái: **ĐÃ DUYỆT** 25/12/2026 (Chiến: "Duyệt cả 5"). Đã lên `main` (`52d7153`, sửa `c54b61c`), selftest đạt, chưa thử máy in thật. Loại: vừa (bếp; không đổi tiền, kho, cấu trúc CSDL).
- Nguồn: [`ban-theo-goi/phan-b-dung-nganh.md`](ban-theo-goi/phan-b-dung-nganh.md) B4, N5. Luật hủy trên màn hình bếp: [`kds/nghiep-vu.md`](kds/nghiep-vu.md) §5.
- Base: `main` `f69a7af`, đã có bán theo gói đợt 3 (rà 25/12/2026: đợt 3 không đổi luồng Kiểm đồ, gửi bếp lúc thanh toán, hay cách màn hình bếp khớp ghi chú).

## 1. Kết quả dựng lại (25/12/2026, `main` `ac4ee8a`)

Bản chép `TEMPLATE.FDB`, chạy màn cảm ứng thật, máy in giả. Mỗi ca: gọi 2, gửi bếp, trả 1 bằng nút **Kiểm đồ**, thanh toán 1. Đúng ra bếp phải biết chỉ còn 1.

| Ca | Trạm giấy | Trạm màn hình |
|---|---|---|
| A. Tắt tự in, trả rồi thanh toán ngay | **Không có phiếu hủy** | **Vẫn hiện 2** |
| B. Tắt tự in, trả, bấm Gửi bếp lại, thanh toán | Có phiếu "Hủy món -1" | **Vẫn hiện 2** |
| C. Bật tự in, trả rồi thanh toán ngay | Có phiếu hủy, in lúc bấm thanh toán | **Vẫn hiện 2** |
| D. Như B, bếp đã bấm Chuẩn bị | Có phiếu hủy | **Vẫn hiện 2**, không báo đỏ |
| E. Đối chứng: giảm số lượng thay vì Kiểm đồ, gửi bếp lại | Có phiếu hủy | Đúng, còn 1 |
| F. Giảm số lượng, tắt tự in, thanh toán ngay | **Không có phiếu hủy** | **Vẫn hiện 2** |
| G. Trả khi chưa gửi bếp, rồi gửi | Một phiếu ghi cả "2" và "Hủy 1" | **Hiện 2** |

Trạm "giấy + màn hình": phần giấy như cột giấy, phần màn hình như cột màn hình. Thanh toán xong thì không gửi bếp được nữa ("Hóa đơn đã thanh toán, không thể in").

## 2. Nguyên nhân: hai lỗi riêng

1. **Không ai gửi (A, F).** Kiểm đồ chỉ ghi hóa đơn (`TouchOrderForm.TransferPay.cs:67`). Lúc thanh toán ở bàn, app chỉ gửi bếp khi bật tự in. App gốc cũng vậy (đọc mã).
2. **Có gửi mà màn hình bếp không nhận ra món (B, C, D, G).** App mới ghi chú "Trả đồ" vào dòng trả (`ReturnItemRules.cs:186`), còn màn hình bếp chỉ trừ khi ghi chú giống hệt (`KdsRules.Cancel.cs`, `MatchesItem`). Phần hủy bị bỏ qua, không báo lỗi. App gốc để trống ghi chú. Chỉ thêm việc tự gửi thì **không** sửa được lỗi này.

## 3. Năm điểm đã chốt (theo cột Đề xuất)

| # | Câu hỏi | Đề xuất, đã chốt |
|---|---|---|
| 1 | Báo bếp lúc nào? | **Ngay khi Kiểm đồ xong**, kể cả tắt tự in. Đổi lại: khách trả 3 lon bia cuối bữa thì bếp cũng nhận phiếu hủy 3 lon (bật tự in thì hiện nay đã vậy) |
| 2 | Tắt tự in, bàn còn món mới gọi chưa gửi. Trả 1 Phở thì có gửi luôn món mới không? | **Không**, chỉ gửi phần hủy |
| 3 | Máy in bếp hỏng lúc báo hủy? | Vẫn trả món, hiện cảnh báo. Khi thanh toán gửi lại; vẫn lỗi thì hỏi "Chưa báo hủy được cho bếp. Vẫn thanh toán?", mặc định **Không** (giống đơn tại quầy) |
| 4 | Sửa cả ca F: giảm hoặc xóa món rồi thanh toán ngay, ở máy bàn, cảm ứng, điện thoại? | **Có**, gửi phần hủy còn sót lúc thanh toán. Điện thoại gửi lỗi thì vẫn thanh toán và hiện cảnh báo. Đây là chỗ khác app gốc |
| 5 | Bàn có 1 Trà thường và 1 Trà "ít đá", khách trả 1 Trà (hộp Kiểm đồ gộp chung): hủy ly nào? | **Ly không ghi chú trước**, hết thì ly gửi sau cùng; phiếu ghi rõ ghi chú của ly bị hủy |

## 4. Cách làm

- Món trả trừ vào phần chưa gửi trước; phần còn lại mới là hủy. Ca G: bếp chỉ nhận "1".
- Chọn ghi chú của món bị hủy (điểm 5) lúc lập phiếu, dùng cho cả giấy và màn hình. `TINCHEBIEN` vẫn ghi nguyên dòng "Trả đồ" để lần gửi sau không lệch.
- Giữ chữ "Trả đồ" trên hóa đơn. Tiền, kho, lưu vết trả đồ không đổi.
- Thanh toán nhiều bàn: xét mọi hóa đơn trong nhóm. Tắt chức năng in bếp, hoặc nhóm món tắt "Trạm in": không gửi, không hỏi.
- Gói không có màn hình bếp: phiếu hủy đi qua `FeatureRules.StationForPlan` như phiếu gọi món, nên trạm màn hình in ra giấy.

Không làm: "Trả đồ" ở hóa đơn đã thanh toán; tính nguyên liệu khi trả món đã pha; hủy cả bàn (làm sau, xem §6).

## 5. Nghiệm thu

Trên bản chép, máy in giả, đủ ba loại trạm:

- [x] N1. Ca A: phiếu hủy -1 ra ngay sau Kiểm đồ; màn hình còn 1; thanh toán không in lại.
- [x] N2. Ca B, C: đúng một phiếu hủy, màn hình còn 1.
- [x] N3. Ca D: thẻ báo "HỦY 1" chờ bếp xác nhận.
- [x] N4. Ca G: bếp nhận 1, không có dòng hủy.
- [x] N5. Còn món mới chưa gửi, tắt tự in: chỉ phần hủy đi, món mới vẫn chờ gửi.
- [x] N6. Máy in lỗi: món vẫn được trả, có cảnh báo; thanh toán thì hỏi, chọn Không thì hóa đơn còn mở.
- [x] N7. Ca F ở máy bàn, cảm ứng, điện thoại; thanh toán gộp hai bàn.
- [x] N8. Ca Trà thường và Trà "ít đá": hủy đúng ly theo điểm 5, giấy và màn hình giống nhau.
- [x] N9. Combo, ly có topping (bản Trà Sữa), đơn tại quầy: trả 1 thì bếp bớt đúng 1.
- [x] N10. Tiền, kho, lưu vết trả đồ giống trước khi sửa. Build đạt, `Test-Rules.ps1` ĐẠT.
- [x] N11. Gói không có màn hình bếp, trạm đặt "Màn hình": trả 1 thì phiếu hủy in ra giấy.

## 6. Hủy cả bàn (bổ sung 26/12/2026, Chiến: "Sửa luôn vụ hủy cả bàn không có phiếu hủy")

- Trước đó: hủy hóa đơn thì màn hình bếp xóa món, trạm giấy không có phiếu hủy.
- Nay: hủy xong thì in phiếu hủy cho trạm "Giấy" và "Giấy + màn hình", kể cả tắt tự in. Số hủy là số bếp còn giữ: đã trừ phần trả báo trước đó; món chưa gửi thì không in.
- In **sau** khi hủy thành công, để hóa đơn bị chặn hủy thì bếp không nhận phiếu sai.
- [Claude chọn, Chiến chưa chốt] Máy in lỗi: hóa đơn vẫn hủy, hiện cảnh báo nêu tên món và số lượng để nhân viên báo bếp. Hóa đơn đã xóa nên không gửi lại được.
- Phiếu giấy ghi cả món bếp đã làm xong, vì trạm giấy không biết món nào đã xong.
- Không đổi: tiền, kho, hủy hóa đơn đã thanh toán ở Quản lý bán hàng, màn hình bếp.
