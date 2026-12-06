# Công thức nghiệp vụ POS TAP: kho, giá vốn, lãi gộp (đọc 06/12/2026)

Base `e0965c5`. Đường dẫn viết tắt: `TK` = `SFORM/Tồn kho__f0cc94d9/code.cs`; `PN` = `SFORM/Phiếu nhập kho__24399cd6/code.cs`; `GV` = `SFORM/Tính lại giá vốn__12ab9341/code.cs`; `RP` = `SREPORT/`. Cùng bộ: [tiền bill](cong-thuc-nghiep-vu.md), [công nợ](cong-thuc-cong-no.md), [đối chiếu](doi-chieu-cong-thuc.md). Chi tiết thao tác phiếu xuất/chuyển/kiểm kê đã có ở [nghiệp vụ kho](../pos-tap-nghiep-vu-kho.md) và [đối chiếu tiền kho](../doi-chieu-tien-kho.md), không chép lại.

## 1. Loại chứng từ (`TDONHANG.LOAI`, enum `LoaiPhieu`, `GV:503-511`)

0 Bán hàng · 1 Nhập hàng · 2 Xuất khác · 3 Chuyển kho · 4 Kiểm kê · 97 Tồn đầu · 98 Công nợ đầu NCC · 99 Công nợ đầu khách (98, 99 từ [thu chi công nợ](../pos-tap-nghiep-vu-thu-chi-cong-no.md) mục 3).

## 2. Tồn kho

```
GetTonKho(mh, kho, trừPhiếu) = COALESCE(SUM(COALESCE(SLNHAP,0) - COALESCE(SLXUAT,0)), 0)
  FROM TDONHANGCHITIET JOIN TDONHANG
  WHERE DMATHANGID = mh AND DKHOHANGID = kho AND TDONHANG.ID <> trừPhiếu
    AND ((LOAI <> 0) OR (LOAI = 0 AND DATHANHTOAN = 30))          -- TK:272-276
```

- Không lọc `STATUS`. `LOAI` rỗng (NULL) bị loại (so sánh NULL ra sai). Bill bán chưa thanh toán không trừ tồn.
- `SLNHAP`/`SLXUAT` là đơn vị cơ sở = `SL…CHUAQUYDOI * QUYDOI` khi mặt hàng 2 đơn vị và dòng dùng đơn vị chẵn (`PN:260-271`). `SuDung2DonViTinh = 0` thì sau lưu chép `CHUAQUYDOI` sang (`PN:395-398`).
- Âm kho: kho `CHOPHEPAMKHO = 0` thì kiểm tồn khi xuất/chuyển/bán ([nghiệp vụ kho](../pos-tap-nghiep-vu-kho.md) mục 2, 4). Bản mới còn cờ `ChoPhepAmKho` ở thanh toán.
- Kiểm kê: `SLNHAP = IIF(SLTHUCTE > SLHETHONG, SLTHUCTE - SLHETHONG, 0)`, `SLXUAT = IIF(SLTHUCTE > SLHETHONG, 0, SLHETHONG - SLTHUCTE)` (công thức lưới, [đối chiếu tiền kho](../doi-chieu-tien-kho.md) mục 1).
- Báo cáo XNT (`RP/BÁO CÁO TỔNG HỢP XUẤT NHẬP TỒN__cc7ff016/code.cs`): tồn đầu = Σ`SLNHAP` - Σ`SLXUAT` trước `@TUNGAY`; nhập, xuất trong kỳ; lọc `TDONHANG.STATUS = 30` và `((LOAI = 0 AND DATHANHTOAN = 30) OR LOAI IS NULL OR LOAI <> 0)` (khác `GetTonKho`: có `STATUS`, có NULL). `GIAVON` = giá vốn dòng mới nhất `GIAVON > 0, NGAY <= @DENNGAY` (`ORDER BY TIMECREATED DESC`); giá trị = SL × giá đó (một giá cho cả tồn đầu, nhập, xuất); `Tồn = 0` thì `GIAVON = 0`; chỉ mặt hàng loại rỗng/`0`/`2`.

## 3. Phiếu nhập kho: tiền (`PN:70-86`, `240-258`)

```
THANHTIEN dòng = Math.Round(SLNHAPCHUAQUYDOI * DONGIA * (1 - TILEGIAMGIA/100), 0)     -- Round mặc định (ToEven)
sửa THANHTIEN thì DONGIA = Round(THANHTIEN / (SL * (1 - TL/100)), 0)   (0 nếu SL = 0 hoặc TL = 100)
TIENHANG = Σ THANHTIEN
giảm theo tiền: TILEGIAMGIA = TIENHANG == 0 ? 0 : 100 * TIENGIAMGIA / TIENHANG       -- không làm tròn
giảm theo %:    TIENGIAMGIA = 100 * Math.Round(TIENHANG * TILE / 10000)               -- bội 100, ToEven
TIENTHUE = TILETHUE * (TIENHANG - TIENGIAMGIA) / 100                                   -- không làm tròn
TONGCONG = TIENHANG - TIENGIAMGIA + TIENTHUE + PHIVANCHUYEN                            -- không làm tròn
```

- `TIENTHANHTOAN` là ô nhập tay trên phiếu (`designcode.cs:39-40`), không tự tính. Công nợ NCC lấy từ đó ([công nợ](cong-thuc-cong-no.md)).
- Sau lưu: nếu `TuDongTinhGiaVon = 30` thì gọi `TinhLaiGiaVon.ThucHien()` (`PN:401-409`); hàm luôn tính lại **toàn bộ** lịch sử.

## 4. Tính lại giá vốn (`GV:100-470`): bình quân cuối kỳ theo tháng

1. Lấy `MIN(NGAY)` đến `MAX(NGAY)` của mọi `TDONHANG` (không lọc `STATUS`/`DATHANHTOAN`/cửa hàng) (`GV:108-109`, `170-173`). Duyệt từng tháng có giao dịch (`GV:225-247`).
2. Nguyên liệu/kiêm vật tư (`DLOAIMATHANGID` = `0` hoặc `2`; `GV:128-130`, `371-373`): mỗi tháng `ton = tồnMangSang + Σ SLNHAP` và `giaTri = giaTriMangSang + Σ THANHTIEN` của dòng `LOAI = 1` hoặc `97`; `giaVon = ton == 0 ? 0 : Round(giaTri/ton, 2)` (`ToEven`, `GV:417-420`). Ghi `giaVon` vào `GIAVON` mọi dòng trong tháng nếu khác. Dòng loại khác 1/97: `ton -= SLXUAT - SLNHAP`, `giaTri -= (SLXUAT - SLNHAP) * giaVon` (`GV:428-433`). Không có nhánh cho `ton < 0` (ra giá âm), không đặt `giaTri = 0` khi `ton = 0`.
3. Định lượng (món `DLOAIMATHANGID` = `1` hoặc `4`, tối đa 2 cấp; `GV:123-140`, `289-357`): `giaVon = Round(Σ giaVonVatTu * SOLUONG, 2)` (`ToEven`) với giá vật tư là giá tháng đang xử lý (vật tư chưa có giao dịch tính 0); ghi cho dòng `LOAI <> 1 AND LOAI <> 97` khác giá.
4. Cuối: `DMATHANG.GIAVON` = giá tháng cuối nếu khác giá cũ (`GV:257-280`). Mọi mặt hàng có giao dịch mà không thuộc hai nhóm trên bị ghi **về 0** vì cột `GIAVON` tạm không được gán.

## 5. Lãi gộp (`RP`, `query.sql`)

Cả bốn báo cáo lọc `TDONHANG.STATUS = 30 AND LOAI = 0 AND DATHANHTOAN = 30 AND NGAY BETWEEN`, bỏ dòng combo con (`COMBOPARENTID` rỗng) và dòng xuất vật tư (`XUATVATTU = 0`).

- Giá vốn (`TỔNG HỢP LÃI GỘP THEO MẶT HÀNG (GIÁ VỐN)__3063bf7d`, `CHI TIẾT LÃI THEO HÓA ĐƠN (GIÁ VỐN)__ae8442a0`): vốn = `(SLXUATCHUAQUYDOI - SLNHAPCHUAQUYDOI) * DMATHANG.GIAVON * (ĐVT dòng = ĐVT chẵn ? QUYDOI : 1)` — dùng `DMATHANG.GIAVON` **hiện tại**, không phải `TDONHANGCHITIET.GIAVON` của dòng.
- Doanh thu `= (SLXUAT - SLNHAP) * DONGIA`; giảm giá dòng `= … * DONGIA * TILEGIAMGIA/100`; thực thu `= … * DONGIA * (100 - TILE)/100`; lợi nhuận `= (SLXUAT - SLNHAP) * (DONGIA * (100 - TILE)/100 - vốn)`. Chỉ dùng `TILEGIAMGIA`, không dùng `TIENGIAMGIA` dòng.
- Thêm một dòng "GIẢM GIÁ TỔNG BILL" `= -ΣTIENGIAMGIA` của `TDONHANG` (bản tổng hợp: `LOAI = 0 AND DATHANHTOAN = 30`, không lọc `STATUS`; bản chi tiết: **chỉ lọc `NGAY`**, tức cả bill chưa thanh toán và phiếu kho).
- Giá nhập (`…(GIÁ NHẬP)__24236ec6`, `__af533035`): thay vốn bằng `DMATHANG.GIANHAP`. Bản tổng hợp chia `QUYDOI` khi mặt hàng có ĐVT chẵn (`GIANHAP / CASE WHEN COALESCE(DDONVITINHCHANID,'') <> '' THEN QUYDOI ELSE 1`), bản chi tiết nhân `QUYDOI` khi ĐVT dòng = ĐVT chẵn: hai bản **tính khác nhau** cho cùng mặt hàng.
