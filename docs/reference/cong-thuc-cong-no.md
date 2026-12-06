# Công thức nghiệp vụ POS TAP: công nợ khách hàng và nhà cung cấp (đọc 06/12/2026)

Base `e0965c5`. `RP` = `POS_TAP_SRC_EXPORT/SREPORT/`. Cùng bộ: [tiền bill](cong-thuc-nghiep-vu.md), [kho, giá vốn](cong-thuc-kho-gia-von.md), [đối chiếu](doi-chieu-cong-thuc.md). Chi tiết phiếu thu/chi, công nợ ban đầu: [nghiệp vụ thu chi công nợ](../pos-tap-nghiep-vu-thu-chi-cong-no.md); đo thật trên app gốc: [đối chiếu tiền kho](../doi-chieu-tien-kho.md) mục 6.

## 1. Khách hàng: khi nào phát sinh nợ, khi nào trừ

- **Phát sinh** khi đóng bill: `CONGNO = TienNo` và `TIENTHANHTOAN = datTruoc + clamp(TienTra, 0, TONGTIEN)`; nợ của bill = `TONGCONG - TIENTHANHTOAN` ([tiền bill](cong-thuc-nghiep-vu.md) mục 5). Chỉ cho nợ khi `ChoPhepKhachNo = 30` và đã chọn khách (`Xác nhận thanh toán code.cs:218-236`).
- **Nợ cũ cộng vào bill kế**: `TONGTIEN = bill + noCu - datTruoc`; khách trả đủ thì `TienNo = -noCu` (âm = đã trả bớt nợ cũ).
- **Trừ nợ** bằng phiếu thu `TTHUCHI` có `DKHACHHANGID` (`THU`), app gốc không sửa `TIENTHANHTOAN` của bill, không phân bổ theo đơn (đo 03/12).

Công thức tổng hợp (`RP/TỔNG HỢP CÔNG NỢ KHÁCH HÀNG__2fec6d44/query.sql`):

```
nợ khách = Σ (TONGCONG - TIENTHANHTOAN)  FROM TDONHANG  WHERE DKHACHHANG.STATUS = 30 AND LOAI IN (0, 99) AND DATHANHTOAN = 30
         + Σ (CHI - THU)                 FROM TTHUCHI   WHERE COALESCE(KHONGTHAYDOICONGNO,0) = 0
HAVING nợ <> 0
```

Báo cáo theo kỳ (`RP/BÁO CÁO CÔNG NỢ KHÁCH HÀNG__3277f782/query.sql`): `NODAU = muaĐầuKỳ - thanhToánĐầuKỳ`, `MUA = ΣTONGCONG trong kỳ`, `THANHTOAN = ΣTIENTHANHTOAN trong kỳ + Σ(THU - CHI) trong kỳ`, `NOCUOI = NODAU + MUA - THANHTOAN`, bill lọc `LOAI IN (0, 99) AND DATHANHTOAN = 30`, theo `NGAY`. Không lọc `TDONHANG.STATUS`, không loại phiếu thu có `TDATHANGID`.

## 2. Nhà cung cấp

- **Phát sinh**: phiếu nhập `LOAI = 1`: nợ = `TONGCONG - TIENTHANHTOAN` (`TIENTHANHTOAN` nhập tay trên phiếu, `Phiếu nhập kho designcode.cs:39-40`). Xuất trả hàng `LOAI = 2` đảo dấu. Công nợ đầu NCC `LOAI = 98` (một phiếu cho mỗi NCC, `TONGCONG = số tiền`).
- **Trừ**: phiếu chi `TTHUCHI` có `DNHACUNGCAPID` (`CHI`), trừ vào nợ.

```
nợ NCC = Σ ( (LOAI=2 ? -TONGCONG : TONGCONG) - (LOAI=2 ? -TIENTHANHTOAN : TIENTHANHTOAN) )  FROM TDONHANG  WHERE LOAI IN (1, 2, 98)
       + Σ (CHI - THU)  FROM TTHUCHI  WHERE DNHACUNGCAPID …      -- RP/TỔNG HỢP CÔNG NỢ NHÀ CUNG CẤP__14b4bc7d/query.sql
```

- Không lọc `DATHANHTOAN`, không lọc `STATUS`, **không lọc `KHONGTHAYDOICONGNO`** ở bản tổng hợp (khác bản theo kỳ `RP/BÁO CÁO CÔNG NỢ NHÀ CUNG CẤP__0fa7c207`, có lọc cờ này và trừ `CHI - THU`).
- **Dấu phiếu chi không nhất quán trong chính app gốc.** Báo cáo tổng hợp NCC (`14b4bc7d`) **cộng** `CHI - THU` vào `TONGNO` (phiếu chi làm nợ tăng). Báo cáo theo kỳ (`0fa7c207`) trừ `CHI - THU` (phiếu chi làm nợ giảm). Màn "Công nợ nhà cung cấp" đo được trên app gốc: phiếu chi 100.000 làm nợ giảm (350.000 so 450.000, [đối chiếu tiền kho](../doi-chieu-tien-kho.md) mục 6), khớp báo cáo theo kỳ, nên truy vấn của màn đó không phải `14b4bc7d` (truy vấn của màn không nằm trong `layout.xml`, chưa tìm thấy). Xem C3 trong [đối chiếu](doi-chieu-cong-thuc.md).
- Xuất trả: danh sách đảo `TONGCONG` nhưng đo ra không đảo `TIENTHANHTOAN` (lệch 2 lần số trả) — Chiến chốt 03/12 giữ cách "đảo cả hai".

## 3. Điểm, thẻ trả trước, voucher (ảnh hưởng số phải thu)

- Trừ tích lũy: `DIEMGIAM = TruTichLuy / QuyDoi1DiemSangTien`; điểm cộng `DIEM = (int)(TONGCONG / Max(DoanhSoTuongUngVoi1Diem, 1))` (`NH:2851-2867`).
- Thẻ trả trước: chặn `numTheTraTruoc > SoTienConLai` (`Xác nhận thanh toán code.cs:238`); thẻ và voucher là nguồn tiền như tiền mặt trong `TienTra`, không sinh nợ.
- Cọc đặt trước: `datTruoc` = `SOTIEN` của `TTHUCHI` gắn `TDATHANGID`; cọc dư ở bill nhóm không trả lại (`NH:2818-2822` để trống); bill đơn dư (`TONGTIEN < 0`) trả lại bằng phiếu chi `TraLaiKhach` (`NH:2888-2891`).
