# Spec: Trạm chế biến, thuế suất theo nhóm, ảnh nhóm ở cây chọn món

- Trạng thái: **ĐÃ DUYỆT 08/12/2026** (Chiến duyệt kèm 6 mặc định [mặc định Claude]); giao agy, tách 2 đợt (xem dưới). Đợt 1 đã push 833d7f1. Bổ sung HĐĐT nhiều thuế suất: đã duyệt 08/12
- Base: `origin/main` @ `646f8b7`
- Loại: **nặng** (đụng tiền: thuế của bill và hóa đơn điện tử). Thêm file CSDL phụ, không đổi cấu trúc `DATA.FDB`.
- Nguồn: yêu cầu của sếp (ảnh hộp "Thêm nhóm dịch vụ" của sản phẩm khác), Chiến trả lời 14 câu ngày 08/12/2026.

## Bối cảnh

Nhà hàng có nhiều bếp/quầy chế biến (quầy trà sữa, bếp mì…). Order 1 trà sữa + 1 mì cay thì máy in ở quầy trà sữa
chỉ nhận dòng trà sữa, máy ở bếp mì chỉ nhận dòng mì cay. Món đi trạm nào là do **nhóm mặt hàng** của món.

Hiện app (theo app gốc) chỉ phân tuyến phiếu chế biến (F10) theo 4 "loại đồ" cố định (`DNHOMMATHANG.DLOAIDOID`:
Đồ ăn / Đồ uống / Đồ khác / Dịch vụ), máy in gán trên từng máy (`kitchen-printers.dat`), có thể tách theo khu vực bàn
(`KitchenPrintRules.BuildBatches`). Thuế chỉ có ở cấp bill (`TDONHANG.TILETHUE`, `TIENTHUE`). Nhóm đã có ô chọn ảnh
(`DNHOMMATHANG.SIMAGEID`) nhưng cây chọn món không hiện ảnh.

## Quyết định của Chiến (08/12/2026)

| # | Quyết định |
|---|---|
| Q1 | Danh sách trạm do người dùng tự tạo (tên, số lượng tùy ý). |
| Q2 | Trạm là bếp/quầy chế biến; không phụ thuộc bàn ngồi ở khu vực nào. |
| Q3 | Máy in của trạm lưu chung (mọi máy order in ra cùng máy). |
| Q4 | Vẫn in khi bấm "In chế biến (F10)" như hiện nay. |
| Q5 | Một nhóm gán 0 hoặc 1 trạm ("Không đưa vào trạm" = không in phiếu chế biến). |
| Q6 | Bỏ phân tuyến theo loại đồ; nhóm chưa gán trạm thì không in. Ô Loại đồ giữ cho báo cáo và nhóm nguyên liệu. |
| Q7 | In tem món: để đợt sau. |
| Q8 | Làm luôn thuế VAT theo nhóm và ảnh nhóm. |
| Q9 | Mỗi nhóm một thuế suất; tiền thuế của bill = tổng thuế từng món, điền vào ô thuế trên bill. |
| Q10 | Giảm giá bill và phí dịch vụ phân bổ cho từng món theo tỉ lệ tiền rồi nhân thuế suất nhóm. |
| Q11 | Nhóm chưa đặt thuế suất dùng ô Thuế % chung của bill (như hiện nay); ô đó vẫn sửa được. |
| Q12 | Ảnh nhóm: chỉ ảnh (cột `SIMAGEID` có sẵn), hiện ở cây chọn món. Không làm icon emoji. |
| Q13 | Danh sách trạm quản lý trong hộp Cấu hình hệ thống (trang mới "Trạm chế biến"). |
| Q14 | Dữ liệu mới lưu file riêng cạnh `DATA.FDB` (như AppFood, HĐĐT). |

## Mục tiêu

1. Mỗi trạm nhận đúng phiếu các món của mình khi bấm F10, cấu hình một lần dùng cho mọi máy.
2. Thuế tính đúng khi các nhóm có thuế suất khác nhau; quán không đặt gì thì số y như cũ.
3. Cây chọn món có ảnh nhóm cho dễ nhận.

## Phạm vi

Làm: danh mục trạm (Cấu hình), gán trạm + thuế suất trong hộp sửa nhóm, F10 in theo trạm, thuế theo nhóm cho bill bán
hàng (Sử dụng dịch vụ, Quản lý bán hàng / Điều chỉnh hóa đơn, thanh toán), HĐĐT lấy thuế suất từng dòng, ảnh nhóm ở cây
chọn món, sao lưu/phục hồi kèm file mới.

KHÔNG làm: in tem món, icon emoji; thuế theo nhóm cho phiếu đặt hàng, báo giá, nhập/xuất kho (giữ thuế chung);
in hóa đơn theo khu vực (`AreaInvoicePrinterDialog`, là in **hóa đơn**, không phải phiếu chế biến) giữ nguyên;
không đổi mẫu phiếu chế biến ngoài dòng tên trạm; không sửa bill cũ đã thanh toán.

## Chia đợt khi giao agy (Chiến chốt 08/12/2026)

- **Đợt 1 `tram-che-bien-d1`:** file `DATA_TRAM.FDB` (cả cột `THUESUAT`), sao lưu/phục hồi, trang Trạm chế biến, hộp sửa nhóm
  (trạm + thuế suất riêng, chỉ lưu), F10 theo trạm, ảnh nhóm ở cây chọn món. Chưa đổi cách tính thuế.
- **Đợt 2 `tram-che-bien-d2`:** thuế theo nhóm (nghiep-vu §5) trong tính tổng và kiểm hóa đơn, HĐĐT thuế theo dòng (§6).
- Không chạy selftest trong vòng agy (Chiến chốt 08/12/2026): kiểm bằng build, tiêu chí dựa vào selftest ghi Chưa kiểm.

## Các file

| File | Nội dung |
|---|---|
| [nghiep-vu.md](nghiep-vu.md) | Lưu trữ, trạm, gán nhóm, F10 theo trạm, công thức thuế, HĐĐT, ảnh nhóm |
| [hddt-nhieu-thue-suat.md](hddt-nhieu-thue-suat.md) | HĐĐT bill nhiều thuế suất: nhóm thuế, tách phí/chiết khấu, chia thuế (bổ sung, duyệt 08/12) |
| [giao-dien.md](giao-dien.md) | Trang Trạm chế biến trong Cấu hình, hộp sửa nhóm, hộp F10, cây chọn món |
| [nghiem-thu.md](nghiem-thu.md) | Acceptance criteria, kế hoạch implement, rủi ro / câu hỏi mở |
