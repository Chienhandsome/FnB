# Nghiệp vụ báo cáo: công thức đã đọc từ nguồn, bug của mã và mẫu gốc

Nhãn: **ĐÃ ĐỌC** = đọc đúng dòng nguồn trong phiên này (30/11); **THEO DOCS** = lấy từ `docs/pos-tap-nghiep-vu-bao-cao.md` và `docs/deep/bao-cao.md`, chưa đọc lại; **CHƯA BIẾT** = cần chạy app gốc. Đường dẫn rút gọn: `SRC/` = `POS_TAP_SRC_EXPORT/SREPORT/`. Nghiệp vụ chuẩn dùng chung (bill bán `LOAI = 0 AND DATHANHTOAN = 30`, loại dòng vật tư `XUATVATTU` và combo con, SL bán `SLXUAT − SLNHAP`) xem `docs/pos-tap-nghiep-vu-bao-cao.md` §0.

## 1. Cách báo cáo gốc chạy (ĐÃ KIỂM bằng DB)

- Mỗi báo cáo = một dòng `SREPORT`: tham số hộp lọc ở `PARAMS` (XML: `NAME`, `NOTE` nhãn, `CONTROL` DATE/LOOKUP/INT/CHECKBOX, `TABLE` nguồn lookup, `MUSTINPUT` bắt buộc); SQL ở `SQL` (báo cáo SQL), mã điều chỉnh sau truy vấn ở `CODE`/`SERVERCODE` (`AfterGetData`); mẫu mặc định `LASTTEMPLATEID` → `SREPORTTEMPLATE.TEMPLATE` (`.frx`).
- **Báo cáo tự sinh (73)**: `SREPORT.SQL` rỗng; cột, nhóm, cờ tổng nằm ở `SREPORTTEMPLATE.CONFIG` (XML `<Data>`: `COT` tiêu đề, `DATAFIELD`, `HIENTHI`, `NHOM1`/`NHOM2`, `TONGNHOM1/2`, `TONGCONG`, `INDEX`, `WIDTH`, `FORMAT`, `CONTROLTYPE`); ô lọc ở `SREPORT.FILTERCONFIG` (`<NAME>` dạng `TDONHANG.NGAY`, `DKHOXUATID`…, `VALUE` mặc định "Hôm nay", "Tháng này", "30 ngày gần nhất"). 118/118 mẫu tự sinh có `CONFIG`, chỉ 1 có `.frx`. Tên `DATAFIELD` có hậu tố `_NAME` là cột tra tên từ ID (ví dụ `DLYDOTHUCHI_NAME`).
- **Chưa biết**: điều kiện `WHERE` gốc (có lọc `LOAI`, `DATHANHTOAN` không?) và cách gom nhóm/cộng của 73 báo cáo tự sinh, vì cơ chế sinh nằm trong `No1Lib`. Phải thử app gốc (CHỜ-1).
- DB mẫu: `TDONHANG` 0 dòng, mặt hàng chưa có đơn vị chẵn nào → mọi đối chiếu số phải seed dữ liệu vào bản chép.

## 2. Công nợ (ĐÃ ĐỌC)

Báo cáo theo kỳ khách hàng `SRC/BÁO CÁO CÔNG NỢ KHÁCH HÀNG__3277f782/query.sql`:
- Mua đầu kỳ (dòng 13-17) = `Σ(TONGCONG − TIENTHANHTOAN)` bill `LOAI IN (0, 99)` đã thanh toán, `NGAY < @FromDate`. Thanh toán đầu kỳ (18-22) = `Σ(THU − CHI)` phiếu thu chi của khách, `KHONGTHAYDOICONGNO = 0`, trước kỳ. `NODAU = MUADAUKY − THANHTOANDAUKY` (dòng 2).
- Trong kỳ: `MUA = Σ TONGCONG` (23-27), `THANHTOAN = Σ TIENTHANHTOAN(bill)` (28-32) `+ Σ(THU − CHI)(phiếu)` (33-37); `NOCUOI = NODAU + MUA − THANHTOAN` (dòng 5). Ẩn khách mọi số bằng 0 (42-44).
- **Lỗi tên tham số**: dòng 25 và 30 dùng `@TODATE` (hoa), dòng 35 dùng `@ToDate`. Cùng lỗi ở `SRC/BÁO CÁO CÔNG NỢ NHÀ CUNG CẤP__0fa7c207/query.sql:26,31`. Hộp lọc chỉ khai báo `@ToDate`. **CHƯA BIẾT** trình điều khiển Firebird có coi hai tên là một không: nếu không thì phát sinh trong kỳ (`MUA`, bill thanh toán) luôn bằng 0 hoặc lỗi. Phải xem bản in của app gốc (CHỜ-4) trước khi chốt.
- NCC (`0fa7c207/query.sql`, THEO DOCS): bill `LOAI IN (1, 2, 98)` **không lọc `DATHANHTOAN`**; `LOAI = 2` (xuất trả) đảo dấu cả `TONGCONG` lẫn `TIENTHANHTOAN`; phiếu thu chi theo `DNHACUNGCAPID`, `THANHTOAN = Σ(CHI − THU)`.

Tổng hợp công nợ khách hàng `SRC/TỔNG HỢP CÔNG NỢ KHÁCH HÀNG__2fec6d44/query.sql:3-9`: `Σ(TONGCONG − TIENTHANHTOAN)` bill `LOAI IN (0, 99)` đã thanh toán **cộng** `Σ(CHI − THU)` phiếu (có lọc `KHONGTHAYDOICONGNO`); ẩn khách tổng 0. Hai biểu thức tương đương với báo cáo theo kỳ (không bug).

Tổng hợp công nợ NCC `SRC/TỔNG HỢP CÔNG NỢ NHÀ CUNG CẤP__14b4bc7d/query.sql:3-9`: dòng 3-5 bill `LOAI IN (1, 2, 98)` (đảo dấu LOAI 2); **dòng 7 cộng `Σ(CHI − THU)`**, trong khi báo cáo theo kỳ/đối chiếu **trừ** `Σ(CHI − THU)`. Và dòng 7-9 **không có** `COALESCE(KHONGTHAYDOICONGNO, 0) = 0`. → bug B-NCC.

Đối chiếu công nợ (KH và NCC, `code.cs` của hai thư mục `46022918`, `0d555613`): nợ đầu/cuối tính như trên, "thanh toán trong kỳ" là số suy ngược (nợ đầu + phát sinh − nợ cuối), 4 dòng tổng do mã chèn vào (THEO DOCS).

## 3. Quỹ: "Báo cáo tồn quỹ" khác màn "Tồn quỹ" (ĐÃ ĐỌC)

`SRC/BÁO CÁO TỒN QUỸ__4c7c3a16/query.sql` và `code.cs`:
- Dòng trong kỳ: phiếu thu chi `TTHUCHI` (`THU`, `CHI`) lọc loại quỹ: `''` tất cả; `'0'` tiền mặt = `CHUYENKHOAN = 0`; `'1'` ngân hàng = `CHUYENKHOAN = 30` (+ đúng tài khoản nếu chọn); `'2'` thẻ = không có phiếu thu chi (`0 = 1`) (query.sql:7-13).
- Bill (query.sql:15-30): bán thường đã thanh toán → **THU** = `TIENMAT` (quỹ tất cả/0) `+ CHUYENKHOAN` (tất cả/1) `+ THE` (tất cả/2) (dòng 18-21); **phiếu `LOAI = 2` có NCC → THU = `TIENTHANHTOAN`** (dòng 22); **phiếu `LOAI = 1` (nhập) → CHI = `TIENTHANHTOAN`** (dòng 23). Không lọc `STATUS`.
- Tồn đầu kỳ (code.cs:21-56) = `Σ(THU − CHI)` phiếu thu chi trước kỳ (21-29) + (bán thường đã thanh toán: `TIENTHANHTOAN`/`TIENMAT`/`THE`/`CHUYENKHOAN` theo quỹ; **`LOAI = 1` hoặc `LOAI = 2` có NCC: `−TIENTHANHTOAN`**) (37-44). Ở nhánh ngân hàng (code.cs:49) không kiểm `CHUYENKHOAN <> 0`.
- Dòng TỒN cộng dồn: `tồn trước + THU − CHI` (code.cs:66); dòng "TỒN ĐẦU KỲ" chèn đầu (60-70).
- **Mâu thuẫn dấu `LOAI = 2` có NCC**: trong kỳ là THU (query.sql:22), tồn đầu kỳ là −`TIENTHANHTOAN` (code.cs:43). Cùng một phiếu hiện thu trong kỳ nhưng làm giảm tồn đầu của kỳ sau → hai kỳ liền nhau không khớp. Xem `cau-hoi.md` Q3.
- Màn "Tồn quỹ" của app mới (`FundBalanceView`, `docs/specs/quy-tien.md` §4.7) là **màn quản lý** tính bằng `FundLedgerRules`, chuẩn nghiệp vụ quỹ của dự án. "Báo cáo tồn quỹ" phải **làm theo SQL gốc** ở trên (y hệt), đối chiếu với `FundLedgerRules` và ghi chỗ lệch cho Chiến (xem Q3).

## 4. Lãi gộp (4 báo cáo, ĐÃ ĐỌC 3/4)

Mỗi dòng nhóm theo đơn giá + mặt hàng (+ tên hóa đơn ở bản chi tiết):
```
SOLUONG   = Σ SLXUATCHUAQUYDOI              DOITRA = Σ SLNHAPCHUAQUYDOI
DOANHTHU  = Σ (SLXUAT − SLNHAP chưa quy đổi) × DONGIA
GIAMGIA   = Σ (…) × DONGIA × TILEGIAMGIA / 100
THUCTHU   = Σ (…) × DONGIA × (100 − TILEGIAMGIA) / 100
GIATRIVON = Σ (…) × giáVốnĐơnVị
LOINHUAN  = Σ (…) × (DONGIA × (100 − TILEGIAMGIA)/100 − giáVốnĐơnVị)
```
(trong `(…)` là `SLXUATCHUAQUYDOI − SLNHAPCHUAQUYDOI`.) Bộ lọc chung: `TDONHANG.STATUS = 30 AND LOAI = 0 AND DATHANHTOAN = 30`, `NGAY BETWEEN @FromDate AND @ToDate`, bỏ combo con và `XUATVATTU`.
- `giáVốnĐơnVị` (khác nhau giữa 3 bản đã đọc):
  - Chi tiết, giá vốn (`SRC/CHI TIẾT LÃI THEO HÓA ĐƠN (GIÁ VỐN)__ae8442a0/query.sql:7`): `COALESCE(DMATHANG.GIAVON × (QUYDOI nếu đơn vị dòng = đơn vị chẵn, ngược lại 1), 0)`.
  - Tổng hợp, giá vốn (`SRC/TỔNG HỢP LÃI GỘP THEO MẶT HÀNG (GIÁ VỐN)__3063bf7d/query.sql:8`): cùng công thức (nhân).
  - **Tổng hợp, giá nhập** (`SRC/TỔNG HỢP LÃI GỘP THEO MẶT HÀNG (GIÁ NHẬP)__24236ec6/query.sql:8-9`): `DMATHANG.GIANHAP / (QUYDOI nếu mặt hàng CÓ đơn vị chẵn, ngược lại 1)` (**chia**, điều kiện không xét đơn vị của dòng bán).
  - Chi tiết, giá nhập (`af533035`): THEO DOCS giống chi tiết giá vốn nhưng dùng `GIANHAP` (nhân), chưa đọc lại.
- **Dòng "GIẢM GIÁ TỔNG BILL"** (`−Σ TIENGIAMGIA`): chi tiết (`ae8442a0/query.sql:21-22`, `UNION`) lọc `NGAY BETWEEN …` **không lọc `LOAI`, `DATHANHTOAN`, `STATUS`**; tổng hợp (`24236ec6/query.sql:27-30`, `3063bf7d/query.sql:27-30`, `UNION ALL`) lọc `LOAI = 0 AND DATHANHTOAN = 30` và chỉ khi không chọn nhóm hàng.
- **Lọc nhóm hàng (mới phát hiện)**: `24236ec6/query.sql:22` và `3063bf7d/query.sql:22` có `SELECT B.ID FROM DNHOMMATHANG INNER JOIN DNHOMMATHANG B ON DNHOMMATHANG.PARENTID = DNHOMMATHANG.ID …` (điều kiện nối so cùng một bảng với chính nó, không dùng `B`): nhánh "nhóm cháu" hầu như không bao giờ khớp; chỉ nhóm chọn và các nhóm con trực tiếp (dòng 23) được tính. **CHƯA BIẾT** hành vi thật trên app gốc (CHỜ-5).
- Tổng lãi in: mẫu có `Total` `SumGiamGiaTong = [Table0.LOINHUAN]` nên tổng lãi **đã gồm** dòng giảm giá tổng (âm) (THEO DOCS).

## 5. Kho: giá trị tồn, XNT (ĐÃ ĐỌC XNT thường)

`SRC/BÁO CÁO TỔNG HỢP XUẤT NHẬP TỒN__cc7ff016/code.cs:26-111`:
- Mặt hàng `STATUS = 30`, loại `0` hoặc `2` (dòng 64-65). Chứng từ tính tồn: `TDONHANG.STATUS = 30` và `((LOAI = 0 AND DATHANHTOAN = 30) OR LOAI IS NULL OR LOAI <> 0)` (dòng 39, 46, 53, 60): bill bán chưa thanh toán **không** tính.
- `TONDAU = Σ SLNHAP − Σ SLXUAT` ngày `< @TUNGAY` (36-47); `NHAP`, `XUAT` trong kỳ (49-61); `Ton = TONDAU + NHAP − XUAT` (dòng 89).
- **Một đơn giá vốn cho cả ba giá trị**: `GIAVON` = giá vốn của dòng chi tiết **mới nhất có `GIAVON > 0`** và `NGAY <= @DENNGAY` (dòng 33); `GTNHAP = SLNHAP × GIAVON`, `GTXUAT = SLXUAT × GIAVON`, `GTTONDAU = TONDAU × GIAVON` (27-29). Giá trị nhập/xuất **không** là giá thật của từng phiếu.
- `GiaTriTon = GTTONDAU + GTNHAP − GTXUAT` (dòng 90). Vì cả ba cùng nhân một `GIAVON`, `GiaTriTon = Ton × GIAVON`: **bằng 0 khi `Ton = 0`**. `if (Ton == 0) GiaVon = 0` chỉ xóa cột đơn giá (dòng 92). Chỉ in dòng có `TONDAU`, `NHAP`, `XUAT` hoặc `Ton` khác 0 (94).
- **Đính chính tài liệu cũ**: `docs/pos-tap-nghiep-vu-bao-cao.md` §8.3 và `docs/deep/bao-cao.md` (Q20, H2) viết "`Ton = 0` mà `GiaTriTon ≠ 0` vẫn in". Với mã đã đọc thì không xảy ra (trừ khi sai số làm tròn của cột `DECIMAL(18,2)`); cần đối chiếu số khi seed (đợt B4).
- Hàng tồn kho, Thẻ kho, XNT chi tiết, HSD: THEO DOCS (`docs/pos-tap-nghiep-vu-bao-cao.md` §5); đọc lại nguồn ở đầu đợt B4.

## 6. Bug của mã và mẫu gốc cần Chiến quyết "y hệt hay sửa"

| Mã | Báo cáo | Chuyện gì | Ví dụ số | Đề xuất |
|---|---|---|---|---|
| B-KQKD | KQKD | `TangGiam` dòng LÃI LỖ thiếu ngoặc, lệch `2 × CP tháng trước` | tháng này DT 900 / CP 600, tháng trước DT 800 / CP 500: đúng `0`, gốc `−1.000` | **Đã sửa trên `main`** theo `tong-hop-ket-qua-kinh-doanh.md:98`; giữ |
| B-NCC | Tổng hợp công nợ NCC | trả tiền NCC làm nợ in ra tăng; thiếu lọc `KHONGTHAYDOICONGNO` | mua chịu 10 triệu, trả 4 triệu: đúng 6 triệu, gốc **14 triệu** | **Sửa** (số in sai tiền rõ ràng) |
| B-THANG12 | Biểu đồ doanh thu tháng trong năm | chỉ tháng 1-11; nhãn năm nay/năm ngoái đảo | tháng 12/2026 thu 50 triệu: không hiện | **Sửa** |
| B-NGAY | Biểu đồ doanh thu ngày trong tháng | cột `NGAY` không gán nên trục X trống | ngày 15 thu 3 triệu: cột không có nhãn "15" | **Sửa** |
| B-TOTAL | 2 báo cáo bán theo tháng (giá trị, số lượng) | `T18`, `T19`, `T24` cộng nhầm cột `D19`, `D20`, `D25`; tổng cộng đếm `T19` hai lần | D18 = 100, D19 = 200, D20 = 300, D24 = 50, D25 = 70: ô ngày 18 in 200 (đúng 100); tổng lệch `2×300 + 70 − 100 − 50 = 520` | **Sửa** (cộng đúng cột) |
| B-GIAMGIA | Lãi gộp chi tiết vs tổng hợp | dòng "GIẢM GIÁ TỔNG BILL" cộng trên hai tập bill khác nhau | kỳ có bill đã thanh toán giảm 10.000 và bill chưa thanh toán giảm 5.000: chi tiết −15.000, tổng hợp −10.000 | Giữ y hệt, ghi chú (Q4) |
| B-QUYDOI | Lãi gộp tổng hợp giá nhập | chia `QUYDOI` theo mặt hàng, không theo đơn vị của dòng bán | thùng 24 lon, `GIANHAP` 240.000: bán 1 thùng giá vốn 10.000 (chia) hay 240.000 | Giữ y hệt, chờ số thật (Q5) |
| B-QUY2 | Báo cáo tồn quỹ | dấu `LOAI = 2` có NCC trong kỳ ≠ tồn đầu | phiếu xuất trả NCC 2 triệu: trong kỳ THU +2 triệu, kỳ sau trừ −2 triệu | Chờ (Q3) |
| B-TODATE | Công nợ KH/NCC theo kỳ | `@TODATE` ≠ `@ToDate` | CHỜ bản in | Chờ (CHỜ-4) |
| B-NHOMCHAU | Lãi gộp tổng hợp | lọc nhóm cháu sai | CHỜ | Chờ (CHỜ-5) |
| H-GIAVON-MOINHAT | XNT thường | giá trị tồn đầu, nhập, xuất, tồn đều nhân **một giá vốn mới nhất** của dòng chi tiết, không theo giá của từng phiếu | nhập 10 cái giá vốn 10.000 tháng trước, tháng này giá vốn đổi 12.000: tồn đầu 10 in giá trị 120.000 (không phải 100.000) | Giữ y hệt (Q6) |

Hành vi khác (giữ y hệt, không hỏi): KQKD tỉ lệ cố định "100%" và không có cột "N HĐ"; Thẻ kho chỉ có số lượng; "Phân tích tình hình bán hàng" 3 bảng lọc khác nhau (THEO DOCS); "Chi tiết bán hàng theo ngày" hai số giảm giá cùng in.
