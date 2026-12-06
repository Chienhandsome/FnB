# Công thức nghiệp vụ POS TAP: tiền bill, thanh toán, trạng thái (đọc 06/12/2026)

Base `e0965c5`. Chỉ đọc mã, chưa chạy app gốc để so số. Trích đúng dòng nguồn để kiểm lại. Các file cùng bộ: [kho, giá vốn](cong-thuc-kho-gia-von.md), [công nợ, báo cáo](cong-thuc-cong-no.md), [đối chiếu với bản viết lại](doi-chieu-cong-thuc.md).

Viết tắt đường dẫn: `NH` = `POS_TAP_SRC_EXPORT/SFORM/Hóa đơn nhà hàng__f3f7bb77/code.cs`; `TT` = `.../Xác nhận thanh toán__96f6da47/code.cs`; `SH` = mã `SharedCode` (bản `SCONFIG` tên `SharedCode`, cột `BLOBVALUE`, xuất bằng `BLOBDUMP` từ bản chép DB; không nằm trong export, số dòng tính trên bản xuất).

## 1. Phạm vi form

- Đường bán thật của POS TAP là `Hóa đơn nhà hàng`. Form `Hóa đơn bán hàng` (bán lẻ) không có menu trỏ tới ([nghiệp vụ kho](../pos-tap-nghiep-vu-kho.md) mục 9). Phần bán lẻ ghi ở mục 6 chỉ để tham chiếu.
- `LamTronTien` đọc từ `SystemConfig.LamTronTien` (`NH:170`); DB mẫu = 1000 ([checklist](../checklist-test-app-goc.md) dòng 242).

## 2. Thành tiền dòng (`NH:1966-1979`)

```
UpdateThanhTien(row):
  row.SLXUAT = row.SLXUATCHUAQUYDOI
  if row.GIAMTHEOTIEN == 30:  THANHTIEN = DONGIA * SLXUATCHUAQUYDOI - TIENGIAMGIA
  else:  THANHTIEN = DONGIA * SLXUATCHUAQUYDOI * (1 - TILEGIAMGIA/100)
         TIENGIAMGIA = DONGIA * SLXUATCHUAQUYDOI - THANHTIEN
```

- Không làm tròn ở dòng. Ở nhánh giảm theo tiền, hàm này không tính lại `TILEGIAMGIA` (chỗ khác tính: bán lẻ `Round(tienGiam*100/(donGia*sl), 2)`, `SH` không có).
- Giá bán dòng có thể bị làm tròn khi sinh từ tiền giờ (`NH:1027`, bội 1000) — ngoài phạm vi (tiền giờ).

## 3. Tổng bill (`mapper_OnCalculation`, `NH:1984-2118`)

Thứ tự tính, `LamTron(x) = LamTronTien * Math.Round(x/LamTronTien, 0, AwayFromZero)`, bỏ qua khi `LamTronTien <= 0` (`NH:2120-2124`):

1. `tongThanhTien = Σ THANHTIEN`, `tongChuaGiam = Σ SL*DONGIA`; cả hai qua `LamTron` (`NH:1989-2002`).
2. `TIENHANG = tongThanhTien`; `TIENHANGCHUAGIAM = tongChuaGiam`; `GIAMGIAMATHANG = chuaGiam - tienHang` (`NH:2003-2005`).
3. Giảm giá tổng (bỏ tiền giờ, `TIENGIO = 0`):
   - Theo tiền (`GIAMTHEOTIEN = 30`, hoặc `GIAMTONGTHEOTIEN` khi gộp chung): `TILE = Round(tien*100/TIENHANG, 2, AwayFromZero)`, tiền giữ nguyên (`NH:2016`, `2054`).
   - Theo %: `TIEN = LamTron(TILE * TIENHANG / 100)` (`NH:2035`, `2058`).
   - `sauGiam = TIENHANG - tiền giảm` (`NH:2046`, `2072`).
4. Phí dịch vụ (`NH:2088-2097`): theo tiền (`PHIDICHVUTHEOTIEN = 30`) thì `TILE = Round(phi*100/sauGiam, 2, AwayFromZero)`; theo % thì `PHI = LamTron(TILE * sauGiam / 100)`. Rồi `sauGiam += PHI`.
5. Thuế (`NH:2100-2103`): `TIENTHUE = LamTron(sauGiam * TILETHUE / 100)`; `TONGCONG = LamTron(sauGiam + TIENTHUE)`. Thuế tính **trên cả phí dịch vụ**.
6. `TIENPHAITRA = TONGCONG + BILLKHAC` (`NH:2104`).
7. Mặc định bill mới: `TILEPHIDICHVU = MacDinhPhiDichVu` khi `CoPhiDichVu = 30`, `TILETHUE = MacDinhThueSuat` khi `CoThueSuat = 30`, ngược lại 0 (`NH:1277-1278`).
8. Cờ `GopChungGiamGiaTienGioVaTienHangLamMot` (`NH:622`): khi `TIENGIO = 0` hai nhánh gộp/riêng cho cùng kết quả.

## 4. Kiểm tính hợp lệ trước khi đóng/in (`SH` `DuLieuHoaDonOk`, dòng 201-295)

- Mỗi dòng: `Round(SL*DONGIA - TIENGIAMGIA, 0, AwayFromZero)` (giảm theo tiền) hoặc `Round(SL*DONGIA*(1-TILE/100), 0, AwayFromZero)`; lệch `THANHTIEN` quá **10 đ** thì "Tổng tiền hóa đơn bị sai…".
- Tiền hàng = `LamTron(Σ dòng đã làm tròn)`; giảm giá/phí/thuế tính lại; lệch quá 10 đ → báo "(1)".
- `TONGCONG` tính lại qua `LamTron`, lệch quá **1.000 đ** → báo "(2)".
- Gọi ở: bấm OK/đóng không in (`TT:123`, `TT:259`), `PrintInvoice` (`NH:3232`).

## 5. Đóng bill, tách tiền (`TT`, `NH:2740-2880`)

Hộp Xác nhận thanh toán (`TT:22-36`, `143-208`, `284-303`, `354`):

```
TONGTIEN  = tienPhaiTra + noCu - datTruoc          (tienPhaiTra = TONGCONG + BILLKHAC)
TienTra   = KhachDua + Voucher + TheTraTruoc + TruTichLuy + TienThe + ChuyenKhoan
TienThanhToan = datTruoc + Max(0, Min(TienTra, TONGTIEN))      (TONGTIEN < 0 thì = TONGTIEN)
TienNo    = TONGTIEN - (TienThanhToan - datTruoc) - noCu        (TONGTIEN < 0 thì 0)
TraLai    = Max(0, KhachDua + coupon + ATM + CK + theTT + tichLuy - TONGTIEN)  (coupon > TONGTIEN thì = KhachDua; noCu < 0 thì 0)
KhachDua mặc định = Max(0, TONGTIEN - tichLuy - theTT - ATM - CK - coupon)
TienMat   = Max(0, KhachDua - TraLai)
```

- Chặn bấm OK (`TT:218-249`): `TONGTIEN > TienTra` mà `ChoPhepKhachNo != 30` → chặn; thiếu khách hàng → chặn; hỏi Có/Không "cho khách nợ"; thẻ trả trước vượt số dư → chặn; có `ChuyenKhoan` mà chưa chọn tài khoản → chặn.
- Ghi bill đơn (`NH:2826-2877`): `TIENTHANHTOAN = Max(TienThanhToan, 0)`, `CONLAI = Max(0, TONGCONG - TienThanhToan)`, `CONGNO = TienNo`, `TIENMAT = TraLai < 0 ? TraLai : TienMat`, `CHUYENKHOAN`, `THE`, `THETRATRUOC`, `TRUTICHLUY`, `VOUCHER`, `DATTRUOC`, `NOCU`, `KHACHDUA`, `TRALAI = Max(TraLai, 0)`, `DIEM = (int)(TONGCONG / Max(DoanhSoTuongUngVoi1Diem, 1))`, `DIEMGIAM = TruTichLuy / QuyDoi1DiemSangTien` (nếu QuyDoi khác 0), `SOTT = GetSoTT(ngày)`, `DATHANHTOAN = 30`, **`CONNO = (KhachDua < TONGCONG) ? 30 : 0`** (chỉ so tiền mặt khách đưa, không tính thẻ/CK/voucher).
- Ghi bill nhóm `NHOMGUID` (`NH:2787-2816`): với từng bill của nhóm theo thứ tự truy vấn: `tienThanhToan += DATTRUOC` (cọc của chính bill); `TIENTHANHTOAN = Min(tienThanhToan, Max(0, TONGCONG - datTruoc))`; rồi `tienThanhToan -= TONGCONG`. Chỉ ghi `USERTHANHTOANID`, `DATHANHTOAN`, `GIOTHANHTOAN`, `NGAY`, `LOAITHANHTOAN`, `TRALAI`, `KHACHDUA`, `TIENTHANHTOAN`. **Không ghi** `TIENMAT`, `CHUYENKHOAN`, `THE`, `CONGNO`, `CONNO`, `DIEM`, `SOTT`; phần tiền dư (`tienThanhToan > 0`) không làm gì (`NH:2818-2822` để trống).
- Trước khi ghi: xóa dòng xuất vật tư cũ `XUATVATTU = 30`, sinh lại (`XuatVatTu`, `NH:2776-2784`). Sau khi ghi: xóa `TINCHEBIEN`; nâng hạng khách theo điểm nếu `TuDongNangCapThanhVienKhiDatHanMuc = 30` (`NH:2895-2922`).
- Điểm tích lũy khách: `DIEMTICHLUYBANDAU + (CachTinhDiem = 1 ? ΣDIEM : ΣTONGCONG/DoanhSoTuongUngVoi1Diem) + Σ(DIEMTANG - DIEMGIAM)`, chỉ bill `DATHANHTOAN = 30 AND LOAI = 0` (`NH:2899-2901`).

## 6. Bán lẻ (tham chiếu, không có menu)

`SFORM/Hóa đơn bán hàng__5f029a5b/code.cs:1627-1634`: giảm theo % `TIENGIAMGIA = 100 * Math.Round(thanhTien*TL/10000)` (về số chẵn, bội 100); `TIENTHUE = TL * (TIENHANG - TIENGIAMGIA)/100` không tròn; `TONGCONG = lamTronTien * Math.Round(tong / lamTronTien)` (về số chẵn, `MidpointRounding.ToEven` mặc định). Nợ mới in ra: `TongCong + NoCu - ThanhToan` (dòng 842). Cờ `CONNO` cùng công thức nhà hàng (dòng 676).

## 7. Trạng thái bill

| Trạng thái | Cột | Chuyển khi nào (nguồn) |
|---|---|---|
| Mới mở | `DATHANHTOAN = 0`, `LOAI = 0`, `TONGCONG = 0`, `SOLANINTAMTINH = 0` | Mở bàn (`NH:1253-1262`) |
| Đang dùng | `DATHANHTOAN = 0` | Thêm/sửa dòng: mỗi lần tính lại `mapper.Update()` luôn lưu (`NH:2107-2114`) |
| Đã in tạm tính | `SOLANINTAMTINH += 1`, `INTAMTINHLUC` | `PrintInvoice(preView = true)`; chặn khi `SOLANINTAMTINH >= SoLanInTamTinhToiDa` (`NH:3243-3253`); trước đó `DuLieuHoaDonOk` |
| Đã thanh toán | `DATHANHTOAN = 30`, `GIOTHANHTOAN`, `USERTHANHTOANID` | Hộp thanh toán OK/Retry (`NH:2754-2877`). Chặn "Hóa đơn này đã thanh toán" nếu đã 30 (`NH:2764`) |
| Hủy | Bill **bị xóa cứng** (`DELETE TDONHANG`, `TDONHANGCHITIET`, `TINCHEBIEN`), lưu bản sao vào `TDONHANGHUY` + `TDONHANGHUYCHITIET` | `QuanLyBanHang.HuyBill` (`Quản lý bán hàng__e91d6463/code.cs:530-551`); quyền `HuyHoaDon`, lý do bắt buộc khi `NhapLyDoKhiHuyHoaDon = 30` |

- Cột `STATUS` của `TDONHANG` không bị form nhà hàng đổi (không có phép gán `STATUS` trong `NH`); các báo cáo lọc `STATUS = 30`.
- Bản lưu hủy ghi `TIENGIAMGIA = dhRow.TILEGIAMGIA` (`code.cs:578`), tức ghi **tỉ lệ vào ô tiền** (lỗi gốc).
- Ngày giao dịch (`NGAY`) lúc thanh toán: theo `Shared.NgayGiaoDich` (`NH:2828`); `GetNgayGiaoDich` (`SH:323-340`): 4 chế độ, mặc định lùi về hôm trước nếu giờ < `TruocGioTinhVaoNgayHomTruoc`.
