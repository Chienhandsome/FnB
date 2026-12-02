# Spec B5: Máy báo cáo tự sinh và 24 báo cáo bán hàng tự sinh

- Trạng thái: **ĐÃ DUYỆT 02/12/2026** (Chiến: "Duyệt, giao agy"). Ba quyết định nghiệp vụ dưới đây Chiến đã chốt 02/12 ("chốt luôn, khỏi đối chiếu").
- Thuộc: [`index.md`](index.md) đợt B5 ([`dot-giao.md`](dot-giao.md)). Base: `origin/main` @ `870a4a2` (sau B4).
- Loại: **nặng** (doanh thu, tiền hóa đơn).
- Nguồn: đọc mã dịch ngược `No1Lib.Sys/ViewLoader.cs`, `FilterManager.cs`, `TreeGridMg.cs` và cấu hình 24 báo cáo trong bản chép `DATA.FDB` (01–02/12). **Chưa đối chiếu bằng giao diện app gốc**: app gốc chạy quyền Admin nên Claude không bấm được; Chiến chọn chốt thay vì đối chiếu.

## Quyết định đã chốt (Chiến, 02/12)

| # | Câu hỏi | Chốt | Ghi chú so với app gốc |
|---|---|---|---|
| D1 | Báo cáo tổng hợp có cột Ngày (`TDONHANG.NGAY`, TIMESTAMP) gom theo gì? | **Gom theo ngày** (`CAST(... AS DATE)`): mọi hóa đơn cùng ngày ra **một** dòng. | Engine gốc không CAST, nên nhiều khả năng ra một dòng cho mỗi thời điểm. Cố ý khác. |
| D2 | Hóa đơn `STATUS <> 30` (đã hủy/chưa hoàn tất) có tính không? | **Không tính**: mọi câu có `TDONHANG` thêm `TDONHANG.STATUS = 30` (dùng đúng alias của bảng đó). | Engine gốc không tự lọc STATUS. Cố ý khác. |
| D3 | Ô "đến ngày" lấy tới mấy giờ? | **Trọn ngày cuối**: `@To` = ngày chọn 23:59:59. | `SCOLUMN.FORMAT` của `NGAY` rỗng nên gốc truyền 0 giờ và bỏ sót hóa đơn trong ngày cuối. Cố ý khác. |

Ví dụ kiểm (dùng trong selftest): HD001 10/11 10:00 = 100.000, HD004 10/11 15:00 = 50.000, HD005 20/11 16:00 `STATUS = 0` = 7.000. "Tổng hợp bán hàng theo ngày" từ 10/11 đến 10/11 phải ra **đúng 1 dòng 10/11, Tổng cộng 150.000**; ngày 20/11 không có 7.000.

## Phạm vi

1. **Máy báo cáo tự sinh** (dùng lại cho B6, B7): đọc cấu hình báo cáo từ DB lúc chạy, dựng SQL, dải lọc, lưới, in, Excel. Không chép tay SQL từng báo cáo.
2. **24 báo cáo** bán hàng tự sinh dưới đây, nối vào các mục menu đã dựng từ cây `SREPORT` ở B0.

| Id (8 ký tự đầu) | Tên (SREPORT.NAME) | Nhóm menu |
|---|---|---|
| e618e79e | TỔNG HỢP BÁN HÀNG THEO NGÀY | Báo cáo bán hàng |
| fe3d424e | TỔNG HỢP MẶT HÀNG BÁN THEO NGÀY | Báo cáo bán hàng |
| be2fae41 | TỔNG HỢP DOANH THU CHƯA THANH TOÁN | Báo cáo bán hàng |
| d6cb9177 | BÁO CÁO BÁN HÀNG THEO NGÀY | Báo cáo bán hàng |
| c2d91a51, dfc0b19b, 884275a8 | Tổng hợp bán / mặt hàng bán / Báo cáo bán hàng theo nhân viên | Theo nhân viên phục vụ |
| c16c5634, 78bea6a7, 73df4d41, 829f8cd4, 6e6f752a, 52f9eb05, e823e37d, c92e213d, 0ce4bafd | Theo khu vực, bàn phòng, nhóm hiển thị (tổng hợp, danh sách hóa đơn, mặt hàng) | Theo khu vực |
| 2023666a, 7866832c, 1748f494 | Theo thu ngân (tổng hợp, báo cáo, mặt hàng) | Theo thu ngân |
| 28671197, a2f952ff, 13ea9445 | Theo khách hàng (mặt hàng, tổng hợp, báo cáo) | Theo khách hàng |
| aa5ccc8d | TỔNG HỢP HOA HỒNG THEO NVKD | Bán hàng khác |
| 07005fb8 | BÁO CÁO CHI TIẾT HÀNG KHUYẾN MẠI | Bán hàng khác |

Cả 24 có `SREPORT.SQLMODE = 0`, mẫu `SREPORTTEMPLATE.AUTOGENREPORT = 30`, `TEMPLATE` rỗng (không có `.frx`).

## Cấu hình đọc từ DB (chỉ đọc, không ghi)

- `SREPORT.MASTERVIEW` (XML `DocumentElement/Data`): mỗi dòng một cột. Trường dùng: `CHECKED` (true = có trong SELECT), `COLID` (`SCOLUMN.ID`), `TABLEID`, `TOTAL` (`SUM` hoặc rỗng), `SORT` (`ASC`/`DESC`/rỗng), `CONDITION`, `REPLACE`, `CAPTION`, `PARENTID` (`SCOLUMN.ID` của cột khóa ngoại dẫn tới bảng của cột này; rỗng = bảng gốc). Thứ tự dòng là thứ tự SELECT/ORDER BY.
- `SCOLUMN` (`ID`, `NAME`, `STABLEDESCID` = bảng của cột, `REFTABLEID` = bảng mà khóa ngoại trỏ tới, `FORMAT`) và `STABLEDESC` (`ID`, `NAME` = tên bảng thật).
- `SREPORT.FILTERCONFIG` (XML): mỗi ô lọc có `NAME` (chỉ để hiện/ghi chú), `ID` (`SCOLUMN.ID` của cột lọc), `SORTORDER`, `VALUE` (mặc định, vd "30 ngày gần nhất"). `be2fae41` không có FILTERCONFIG: không có ô lọc.
- `SREPORTTEMPLATE.CONFIG` (XML) của mẫu `LASTTEMPLATEID` (các mẫu khác chọn được ở ô Mẫu): `DATAFIELD`, `COT` (tiêu đề), `CAPTION` (ưu tiên nếu có), `HIENTHI` (30 = hiện), `INDEX` (thứ tự), `WIDTH`, `NHOM1`/`NHOM2` (30 = cột nhóm cấp 1/2), `TONGNHOM1`/`TONGNHOM2`/`TONGCONG` (30 = có tổng nhóm/tổng cộng), `CONTROLTYPE` (`Date`, `Number`, `NotShow`), `FORMAT`.

## Quy tắc dựng SQL (tầng Data, hàm thuần kiểm được bằng selftest)

1. **Bảng gốc** = bảng (`STABLEDESC.NAME`) của các dòng không có `PARENTID`. Alias bảng gốc = tên bảng.
2. **JOIN:** dòng có `PARENTID` P: P là cột khóa ngoại (tên `FK`, bảng chứa = bảng của P, có thể chính P lại có `PARENTID`, tạo chuỗi). Nối `LEFT OUTER JOIN <REFTABLE> <alias> ON <alias>.ID = <alias bảng chứa P>.<FK>`. **INNER JOIN** khi tên bảng gốc = tên bảng được nối + `CHITIET` (vd gốc `TDONHANGCHITIET` nối `TDONHANG`). Mỗi P chỉ nối một lần. Alias = tên bảng; bảng thứ hai cùng tên thêm số `2`, `3`…
3. **Biểu thức cột** = `REPLACE` nếu có (nguyên văn, vd `TIENHANGCHUAGIAM`, `TIENGIAMGIATONG + GIAMGIAMATHANG`, `COALESCE(SLXUATCHUAQUYDOI, 0)`, `HOAHONG*(SLXUATCHUAQUYDOI - SLNHAPCHUAQUYDOI)`), ngược lại `<alias>.<COL>`. Tên cột kết quả: cột bảng gốc = `COL`; cột bảng nối = `<TÊN BẢNG NỐI>_<COL>` (vd `DKHACHHANG_NAME`, `TDONHANG_LOAI`). Dòng `CHECKED = false` không vào SELECT. Dòng khóa ngoại là `PARENTID` của dòng khác (vd `TDONHANGID`, `DMATHANGID`, `DKHACHHANGID` trong cây) chỉ là nút nối: không vào SELECT/GROUP BY dù `CHECKED = true` (nếu không, "tổng hợp mặt hàng" sẽ tách theo từng hóa đơn).
4. **Tổng:** có ít nhất một cột `TOTAL = SUM` thì cột đó là `SUM(<biểu thức>)` và mọi cột CHECKED khác vào `GROUP BY` (theo biểu thức). Không có cột SUM thì không GROUP BY.
5. **D1:** trong câu có GROUP BY, cột CHECKED không SUM có `CONTROLTYPE = Date` trong CONFIG của mẫu hoặc là `TDONHANG.NGAY`: SELECT và GROUP BY dùng `CAST(<biểu thức> AS DATE)`. Câu không GROUP BY giữ nguyên giờ.
6. **WHERE:** ghép bằng `AND`:
   - `CONDITION` của từng dòng (kể cả dòng không CHECKED): bắt đầu bằng toán tử (`=`, `<`, `>`, `<>`, `IS`, `IN`, `LIKE`, `STARTING`, `CONTAINING`) thì ghép `<biểu thức cột>` + điều kiện; bắt đầu bằng `(` thì dùng nguyên văn (vd `(DATHANHTOAN IS NULL OR DATHANHTOAN = 0)`, `(COALESCE(XUATVATTU, 0) = 0 AND COALESCE(COMBOPARENTID, '') = '')`, `(DMATHANGID='KM' OR TDONHANGCHITIET.TILEGIAMGIA=100)`).
   - **D2:** `<alias TDONHANG>.STATUS = 30` khi câu có bảng `TDONHANG`.
   - Ô lọc (mục dưới).
7. **ORDER BY:** cột có `SORT` theo thứ tự dòng, `ASC`/`DESC`.
8. Mọi giá trị lọc đi bằng tham số (`@F0`, `@T0`, `@P1`…), không nối chuỗi giá trị người dùng vào SQL. Chuỗi từ cấu hình DB (`CONDITION`, `REPLACE`) được nối nguyên văn như gốc.

## Ô lọc

- Cột lọc xác định bằng `FILTERCONFIG.ID` → `SCOLUMN` → bảng; biểu thức lọc = `<alias của bảng đó trong câu>.<COL>` (bảng gốc hoặc bảng đã nối; có nhiều alias cùng bảng thì lấy alias đầu). Không tìm được bảng trong câu: vẫn hiện ô nhưng tắt, ghi `AGY-NOTES.md`; không văng.
- Cột ngày (`NGAY`): ô khoảng ngày có nút chọn nhanh như gốc: Hôm nay, Tuần này, Tháng này, Năm nay, 7/15/30/45/90 ngày gần nhất. Mặc định = `VALUE` (rỗng thì Tháng này). Lọc `>= @F` (0 giờ ngày đầu) và `<= @T` (**D3**: 23:59:59 ngày cuối).
- Cột khóa ngoại (có `REFTABLEID`): ô chọn từ bảng tham chiếu (`ID`, `NAME`, `STATUS = 30`), có mục rỗng = không lọc; lọc `= @P`.
- Cột chữ (vd `DNHANVIEN.NAME` của aa5ccc8d): ô chọn danh sách giá trị `NAME` của bảng đó (`STATUS = 30`), lọc `= @P`.

## Hiển thị, in, Excel

- Lưới: cột theo CONFIG mẫu đang chọn (`HIENTHI = 30`, sắp theo `INDEX`, tiêu đề `CAPTION` hoặc `COT`, rộng `WIDTH`); `Number` canh phải, định dạng tiền như B1–B4; `Date` dạng dd/MM/yyyy (cột giờ của câu không GROUP BY: dd/MM/yyyy HH:mm). Có `NHOM1`/`NHOM2` thì nhóm trên lưới và dòng tổng nhóm cho cột `TONGNHOM1/2 = 30`; dòng tổng cộng cho cột `TONGCONG = 30`.
- In/xem trước: mẫu tự sinh dựng bằng code (FastReport): tiêu đề = tên báo cáo, dòng kỳ lọc, bảng cột như lưới, nhóm và tổng như trên. Số trên bản in = số trên lưới. Không nạp `.frx` ngoài.
- Xuất Excel, F5, Sao chép như khung B1–B4.
- Quyền xem báo cáo: theo `SREPORTROLE` như B0. Không có cột giá vốn trong 24 báo cáo này.

## Kiến trúc

- Dùng lại khung `ReportSqlView` (dải lọc, lưới, xem trước, Excel) nếu thêm được một nguồn dữ liệu tự sinh mà không phá B1–B4; không được thì thêm view riêng mỏng. View không có SQL.
- Domain: model cấu hình (MASTERVIEW, FILTERCONFIG, CONFIG mẫu) và kết quả dựng SQL. Data: đọc `SREPORT`/`SREPORTTEMPLATE`/`SCOLUMN`/`STABLEDESC`, hàm dựng SQL thuần, thực thi. Services: chọn mẫu, tính khoảng ngày theo nút chọn nhanh, quyền.
- Tiền, số lượng: `decimal`. File `.cs` ≤ 500 dòng. Không ghi DB, không đổi `SREPORT*`.

## SQL chuẩn để so (selftest so chuỗi đã chuẩn hóa khoảng trắng, hoặc so kết quả chạy)

e618e79e (lọc ngày, không chọn kho/NV/KH):

```sql
SELECT CAST(TDONHANG.NGAY AS DATE) AS NGAY, SUM(TDONHANG.TONGCONG) AS TONGCONG, SUM(TDONHANG.TIENTHUE) AS TIENTHUE,
  SUM(TIENHANGCHUAGIAM) AS TIENHANG, SUM(TDONHANG.TIENGIO) AS TIENGIO, SUM(TDONHANG.PHIDICHVU) AS PHIDICHVU,
  SUM(TIENGIAMGIATONG + GIAMGIAMATHANG) AS TIENGIAMGIATONG
FROM TDONHANG
WHERE TDONHANG.LOAI=0 AND TDONHANG.DATHANHTOAN=30 AND TDONHANG.STATUS = 30
  AND TDONHANG.NGAY >= @F0 AND TDONHANG.NGAY <= @T0
GROUP BY CAST(TDONHANG.NGAY AS DATE)
ORDER BY CAST(TDONHANG.NGAY AS DATE) ASC
```

fe3d424e (gốc `TDONHANGCHITIET`, không có cột Ngày nên không CAST):

```sql
SELECT TDONHANG.LOAI AS TDONHANG_LOAI, DNHOMMATHANG.NAME AS DNHOMMATHANG_NAME, TDONHANGCHITIET.TILEGIAMGIA AS TILEGIAMGIA,
  SUM(TDONHANGCHITIET.THANHTIEN) AS THANHTIEN, TDONHANGCHITIET.DONGIA AS DONGIA, DDONVITINH.NAME AS DDONVITINH_NAME,
  SUM(COALESCE(SLXUATCHUAQUYDOI, 0)) AS SLXUATCHUAQUYDOI, TDONHANGCHITIET.TENHANG AS TENHANG
FROM TDONHANGCHITIET
INNER JOIN TDONHANG TDONHANG ON TDONHANG.ID = TDONHANGCHITIET.TDONHANGID
LEFT OUTER JOIN DMATHANG DMATHANG ON DMATHANG.ID = TDONHANGCHITIET.DMATHANGID
LEFT OUTER JOIN DNHOMMATHANG DNHOMMATHANG ON DNHOMMATHANG.ID = DMATHANG.DNHOMMATHANGID
LEFT OUTER JOIN DDONVITINH DDONVITINH ON DDONVITINH.ID = TDONHANGCHITIET.DDONVITINHID
WHERE TDONHANG.LOAI=0 AND TDONHANG.DATHANHTOAN=30
  AND (COALESCE(XUATVATTU, 0) = 0 AND COALESCE(COMBOPARENTID, '') = '') AND TDONHANG.STATUS = 30
  AND TDONHANG.NGAY >= @F0 AND TDONHANG.NGAY <= @T0
GROUP BY TDONHANG.LOAI, DNHOMMATHANG.NAME, TDONHANGCHITIET.TILEGIAMGIA, TDONHANGCHITIET.DONGIA, DDONVITINH.NAME, TDONHANGCHITIET.TENHANG
ORDER BY TDONHANGCHITIET.TENHANG ASC
```

Thứ tự JOIN/WHERE có thể khác miễn kết quả giống. Selftest chạy cả hai câu trên dữ liệu ca tự tạo và so từng dòng.

## Tiêu chí nghiệm thu (mỗi tiêu chí ít nhất một ca selftest, tên "B5-<số>")

Ca tự tạo dữ liệu trên bản chép, tự dọn: hóa đơn bán `LOAI = 0` đã/chưa thanh toán, `STATUS` 30 và 0, hai hóa đơn cùng ngày khác giờ, hóa đơn 15:00 ngày cuối kỳ, khách có nhóm và nhân viên phụ trách, bàn có khu vực và nhóm hiển thị, hai kho thuộc hai cửa hàng, dòng chi tiết xuất vật tư, dòng con combo, dòng khuyến mại (`DMATHANGID = 'KM'` và `TILEGIAMGIA = 100`), mặt hàng có `HOAHONG`.

- B5-1: 24 mục lá mở báo cáo tự sinh; các mục B1–B4 như cũ; mục chưa làm vẫn "chưa làm".
- B5-2: hàm dựng SQL của e618e79e và fe3d424e cho kết quả trùng SQL chuẩn trên dữ liệu ca; cả 24 câu dựng ra chạy được (không lỗi Firebird) với mọi ô lọc rỗng và với mọi ô lọc có giá trị.
- B5-3: D1: hai hóa đơn 10:00 và 15:00 cùng ngày ra 1 dòng, cộng đúng tiền; báo cáo dạng danh sách (d6cb9177) vẫn ra 2 dòng có giờ.
- B5-4: D2: hóa đơn `STATUS = 0` không có ở cả 24 báo cáo.
- B5-5: D3: lọc đến ngày X có hóa đơn 15:00 ngày X; nút chọn nhanh ra đúng khoảng (Hôm nay, Tháng này, 30 ngày gần nhất…); mặc định theo `VALUE`.
- B5-6: ô lọc theo bảng nối đúng: cửa hàng (`DKHOHANG.DCUAHANGID`), nhân viên phụ trách khách (`DKHACHHANG.DNHANVIENID`), khu vực, nhóm hiển thị, nhóm khách, nhóm hàng, thu ngân, tên NVKD.
- B5-7: điều kiện riêng: be2fae41 chỉ hóa đơn chưa thanh toán (`DATHANHTOAN` NULL hoặc 0); 07005fb8 chỉ dòng KM hoặc giảm 100%; báo cáo mặt hàng bỏ dòng xuất vật tư và dòng con combo; aa5ccc8d `THANHTIEN = HOAHONG × (SL xuất − SL nhập)`.
- B5-8: lưới theo CONFIG mẫu (ẩn `NotShow`/`HIENTHI <> 30`, thứ tự, tiêu đề, nhóm, tổng nhóm, tổng cộng); đổi mẫu thì đổi cột.
- B5-9: xem trước và in mẫu tự sinh của cả 24 (ít nhất 1 trang, tổng trên bản in = tổng lưới); F5, Xuất Excel hoạt động.
- B5-10: không SQL trong View; tiền, số lượng `decimal`; giá trị lọc qua tham số; file `.cs` ≤ 500 dòng; không ghi DB; selftest toàn bộ không thêm ca lỗi.

## Không làm

- Không đối chiếu số bằng giao diện app gốc (Chiến bỏ, 02/12). Ba điểm D1–D3 cố ý khác app gốc.
- Không làm trình thiết kế báo cáo, không sửa cấu hình báo cáo trong DB, không làm 52 báo cáo tự sinh của B6/B7 (máy phải dùng được cho chúng nhưng không nối menu).
