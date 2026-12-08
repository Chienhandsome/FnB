# HĐĐT cho bill có thuế suất theo nhóm (bổ sung §6 nghiep-vu.md)

- Trạng thái: **ĐÃ DUYỆT 08/12/2026** (Chiến chọn "làm đủ luôn", duyệt bản chi tiết Claude viết)
- Phạm vi: bộ tính `EInvoiceCalculator` và nạp dòng bill HĐĐT. Các adapter nhà cung cấp đã gửi thuế suất theo
  từng dòng và tổng theo thuế suất (VNPT, Easy, Bkav, Mobifone, Viettel): chỉ đổi chỗ đọc mã thuế chung (mục 6).

## 1. Thuế suất và cách tính thuế của từng dòng hàng

Dòng hàng `i` (đã bỏ dòng con combo và dòng xuất vật tư như hiện nay):
- `r_i` = thuế suất nhóm của mặt hàng (kế thừa nhóm cha, nghiep-vu.md §3); nhóm chưa đặt thì `r_i = TILETHUE` của bill.
- Dòng **cộng thuế** nếu nhóm có thuế suất riêng hoặc `TILETHUE > 0`: giá trên bill là giá chưa thuế.
- Dòng **gồm thuế** nếu nhóm chưa đặt và `TILETHUE = 0`: giá đã gồm thuế, mã thuế = thuế suất mặc định của kết nối,
  tách thuế như hiện nay (hdđt §5.2).
- Thuế suất của dòng cộng thuế chỉ nhận 0, 5, 8, 10; khác thì chặn xuất, báo tên nhóm và thuế suất sai.

## 2. Khi nào giữ nguyên cách cũ

Không dòng nào thuộc nhóm có thuế suất riêng ⇒ HĐĐT **y hệt hiện nay** (cả hai chế độ). Các mục dưới chỉ áp dụng khi
có ít nhất một dòng thuộc nhóm có thuế suất riêng.

## 3. Nhóm thuế

Gom dòng hàng theo (mã thuế, cộng thuế / gồm thuế) thành nhóm thuế `g`. `A_g` = Σ tiền dòng của nhóm, `A = Σ A_g`.
Thứ tự nhóm: theo `A_g` giảm dần; nhóm lớn nhất là `g*`.

## 4. Phí dịch vụ và chiết khấu tách theo nhóm thuế

- Phí dịch vụ `PHIDICHVU ≠ 0`: mỗi nhóm thuế một dòng "Phí dịch vụ" mang mã thuế của nhóm,
  `Phí_g = Làm tròn(PHIDICHVU × A_g / A)`, nhóm `g*` nhận phần lệch để Σ `Phí_g` = `PHIDICHVU`.
- Chiết khấu: `D` = (−`TIENGIAMGIA`) + chênh lệch làm tròn của bill, tính như hiện nay với
  `expected = TONGCONG − TIENTHUE`. `D ≠ 0`: mỗi nhóm thuế một dòng "Chiết khấu thương mại",
  `D_g = Làm tròn(D × A_g / A)`, nhóm `g*` nhận phần lệch. Dòng có tiền 0 thì bỏ.
- `A = 0`: không tách, phí và chiết khấu vào nhóm `g*` (nếu không có nhóm nào thì chặn xuất như hiện nay).

## 5. Chia tiền thuế

- Nhóm gồm thuế: từng dòng (hàng, phí, chiết khấu) tách thuế theo mã thuế mặc định như hiện nay.
- Nhóm cộng thuế: `b_g = A_g + Phí_g + D_g`. Tổng thuế `T = TIENTHUE` của bill chia cho các nhóm cộng thuế theo
  trọng số `b_g × r_g`: `T_g = Làm tròn(T × b_g r_g / Σ b r)`, nhóm cộng thuế có thuế suất > 0 và `b_g` lớn nhất nhận phần lệch (Chiến chốt 08/12/2026)
  (Σ `b r` = 0 thì toàn bộ `T` vào nhóm đó). Trong nhóm, chia `T_g` cho các dòng theo tiền dòng, phần lẻ vào dòng
  có tiền lớn nhất (như `AllocateBillTax` hiện nay).
- Bất biến giữ nguyên: tổng thanh toán HĐĐT = `TONGCONG`; lệch thì chặn xuất như hiện nay.
- Ví dụ: trà sữa 100.000 (8%) + mì 100.000 (10%), giảm 20.000, không phí, `TIENTHUE` 16.200, `TONGCONG` 196.200.
  Nhóm 8%: hàng 100.000, chiết khấu −10.000, `b` = 90.000. Nhóm 10%: tương tự `b` = 90.000.
  `T_8% = Làm tròn(16.200 × 720.000 / 1.620.000) = 7.200`, `T_10% = 9.000`. Tổng 180.000 + 16.200 = 196.200.

## 6. Mã thuế chung của hóa đơn

- `EInvoiceDocument.TaxCode` = mã thuế của nhóm `g*` (chỉ dùng cho ô tóm tắt mà nhà cung cấp đòi một giá trị và cột
  thuế suất của `HDDT_HOADON`). Thêm cờ cho biết hóa đơn có nhiều thuế suất.
- Ô tóm tắt thuế suất chung ở VNPT (`TSuat` phần tổng) và Easy (`VATRate`): hóa đơn nhiều thuế suất gửi mã của `g*`
  như trên; bảng tổng theo thuế suất (đã có) mang số liệu đúng. **Rủi ro:** chưa đối chiếu tài liệu từng nhà cung cấp
  về ô này; kiểm ở môi trường thử (nghiem-thu.md mục 15).

## 7. Nạp dữ liệu

`EInvoiceBillLine` thêm nhóm mặt hàng (`DMATHANG.DNHOMMATHANGID`). Thuế suất nhóm tra qua bộ phân giải đã có
(`KitchenStationCache`, kế thừa cha); file phụ lỗi thì chặn xuất HĐĐT, báo lỗi (không đoán thuế suất).
