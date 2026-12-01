# Spec B3: Báo cáo bán hàng SQL và biểu đồ

- Trạng thái: **ĐÃ DUYỆT 01/12/2026** (Chiến: "làm hoàn thiện báo cáo trước đi", dùng agy; phạm vi B3 và quyết định "sửa bug tiền" Q1, Q7 đã duyệt 30/11 trong [`cau-hoi.md`](cau-hoi.md)).
- Thuộc: [`index.md`](index.md) đợt B3 ([`dot-giao.md`](dot-giao.md)). Base: `origin/main` @ `46a1990`.
- Loại: **nặng** (doanh thu).

## Phạm vi

Thêm 9 báo cáo vào **khung báo cáo SQL chung đã có từ B1, B2** (`ReportSqlView`, `SqlReportRegistry`, `SqlReportService`, `SqlReportRepository`, `SqlReportPrintDataBuilder`, `FastReportEngine`). Làm đúng cách B2 đã làm (định nghĩa ở Domain, SQL ở Data, hậu xử lý ở Services). Không viết khung mới.

| Mã | Mục menu (SREPORT) | SREPORT.ID bắt đầu | Tham số (`SREPORT.PARAMS`) | Mẫu `LASTTEMPLATEID` |
|---|---|---|---|---|
| CT-NGAY | BÁO CÁO CHI TIẾT BÁN HÀNG THEO NGÀY | f5321aa7 | `@FromDate`, `@ToDate` (DATE, bắt buộc) | 6dcd8369 |
| CT-HD | CHI TIẾT BÁN HÀNG THEO HÓA ĐƠN | dd8dbc0c | `@FromDate`, `@ToDate` (DATE, bắt buộc) | c0bbeaef |
| LOAIDO | TỔNG HỢP DOANH THU THEO LOẠI ĐỒ | 5a167ba4 | `@FromDate`, `@ToDate` (DATE, **không** bắt buộc) | 53094aa6 |
| THANG-GT | BÁO CÁO TỔNG HỢP GIÁ TRỊ BÁN THEO THÁNG | b36b6d81 | `@MONTH` Tháng, `@YEAR` Năm (INT, không bắt buộc) | 414aa9d0 |
| THANG-SL | BÁO CÁO TỔNG HỢP SỐ LƯỢNG BÁN THEO THÁNG | b1c4dfb1 | `@MONTH`, `@YEAR` (INT) | 551bdd16 |
| BD-NHOM | BIỂU ĐỒ DOANH SỐ THEO NHÓM | 5870b82b | `@FromDate`, `@ToDate` (DATE, bắt buộc) | 55707507 |
| BD-NGAY | BIỂU ĐỒ DOANH THU NGÀY TRONG THÁNG | 7c69ef99 | `@Year` Năm (INT, bắt buộc) | d678dd84 |
| BD-THANG | BIỂU ĐỒ DOANH THU THÁNG TRONG NĂM | 0dd3d9b7 | `@Year` Năm (INT, bắt buộc) | b4c338a8 |
| BD-NV | BIỂU ĐỒ THEO NHÂN VIÊN KINH DOANH | 12ef0b05 | `@FromDate`, `@ToDate` (DATE, bắt buộc) | a109eafd |

Đã kiểm 01/12 (Claude, bản chép `DATA.fdb`, PowerShell 32-bit với bản build B2): `FastReport.DLL` 1.2.47 **dựng được** cả 4 mẫu biểu đồ (`MSChartObject`, có script `AfterData`) ra ảnh, qua `FastReportEngine.ResolveReferencedAssemblies`. Mẫu cần các tham số `CompanyName`, `CompanyAddress`, `CompanyPhone`, `CompanyEmail` như các mẫu khác. CT-HD còn một mẫu "Mẫu 80mm" có `TEMPLATE` rỗng: không liệt kê mẫu rỗng trong ô chọn mẫu.

## Quy tắc

1. **Giữ y hệt SQL gốc** (nguyên văn ở cuối file), trừ các chỗ sửa bug dưới đây (Chiến chốt Q1 "sửa bug tiền" và Q7 "sửa cả bốn", 30/11).
2. **CT-NGAY** có hai bảng: `Table0` hóa đơn, `Table1` dòng hàng (`PARENTID` = `ID` hóa đơn). Hậu xử lý gốc: khi cấu hình `CoTienGio` bật (`SystemConfig.CoTienGio`), hóa đơn nào không có dòng hàng thì thêm một dòng trống `PARENTID` = ID hóa đơn vào `Table1`. Giữ y hệt. Lưới trên màn hiện `Table0` (như các báo cáo nhiều bảng của B2), mẫu in dùng cả hai.
3. **CT-HD**: cột `TOTAL` là tổng `TONGCONG` mọi hóa đơn trong kỳ (truy vấn con), giữ y hệt.
4. **LOAIDO**: ngày không bắt buộc. Để trống ngày thì truyền `NULL` như gốc, `NGAY BETWEEN NULL AND NULL` cho kết quả rỗng; giữ y hệt, không tự đặt mặc định.
5. **THANG-GT, THANG-SL (sửa B-TOTAL):** SQL giữ y hệt (THANG-GT chia `THANHTIEN / 1000`). Mẫu in gốc cộng nhầm cột: `Total` tên `T18` = `[Table0.D19]`, `T19` = `[Table0.D20]`, `T24` = `[Table0.D25]`; ô tổng cộng cả dòng là `[T01]+…+[T18]+[T19]+[T19]+[T20]+…` (đếm `T19` hai lần), ô tổng nhóm `…+[TN18]+[TN19]+[TN19]+…` cũng vậy. **Sửa trong bộ nhớ sau khi nạp mẫu, trước khi `Prepare`** (không ghi DB, không sửa blob `SREPORTTEMPLATE`): đặt `T18` = `[Table0.D18]`, `T19` = `[Table0.D19]`, `T24` = `[Table0.D24]`; trong biểu thức chữ của ô, thay `+[T19]+[T19]+` bằng `+[T19]+` và `+[TN19]+[TN19]+` bằng `+[TN19]+`. Chỉ áp cho hai mẫu này (nhận theo `SREPORTTEMPLATE.ID` 414aa9d0…, 551bdd16… hoặc theo mã báo cáo), viết thành một hàm riêng có tên rõ trong tầng in (UI/Printing). Nếu mẫu không có đúng các chuỗi trên thì không sửa gì (mẫu đã được người dùng sửa).
   - Ví dụ: D18 = 100, D19 = 200, D20 = 300, D24 = 50, D25 = 70 (một mặt hàng). Gốc in ô tổng ngày 18 = 200, ngày 19 = 300, ngày 24 = 70, tổng cả tháng sai. Sau sửa: 100, 200, 50, tổng = 100 + 200 + 300 + 50 + 70 = 720.
6. **BD-NGAY (sửa B-NGAY):** SQL đầu chỉ dựng bảng rỗng; hậu xử lý gốc chạy 31 lần câu truy vấn theo ngày (`code.cs` gốc ở cuối file) rồi thêm từng dòng. **Sửa:** gán `NGAY` = số ngày (1…31) cho từng dòng (gốc để 0 nên trục X không có nhãn). Giữ điều kiện `(LOAI = 0 OR LOAI = 5 OR LOAI = 6)` y hệt gốc (`LOAI 5/6` chưa biết là gì, CHỜ-9). Viết lại bằng `decimal`, tham số hóa, ở Services/Data; có thể gộp 31 lần truy vấn thành một truy vấn `GROUP BY EXTRACT(DAY …)` miễn ra đúng 31 dòng (kể cả ngày không có doanh thu = 0) và đúng số.
7. **BD-THANG (sửa B-THANG12):** gốc lặp `i = 1; i < 12` (thiếu tháng 12) và đặt nhầm tên cột: `NAMNGOAI` lấy năm `@Year`, `NAMNAY` lấy năm `@Year − 1`, trong khi mẫu vẽ dãy "Năm nay" từ `NAMNAY`, "Năm ngoái" từ `NAMNGOAI`. **Sửa:** 12 dòng (`THANG` 1…12), `NAMNAY` = doanh thu năm `@Year`, `NAMNGOAI` = năm `@Year − 1`. Điều kiện `DATHANHTOAN = 30 AND LOAI = 0`, cộng `TONGCONG`, giữ y hệt.
   - Ví dụ: năm 2026, tháng 12/2026 thu 50.000.000, tháng 12/2025 thu 30.000.000. Gốc: không có tháng 12; tháng 1 dãy "Năm nay" hiện số của 2025. Sau sửa: dòng 12 có `NAMNAY` 50.000.000, `NAMNGOAI` 30.000.000.
8. **BD-NHOM, BD-NV:** một bảng, SQL y hệt. Lưới hiện bảng số liệu (`NAME`, `TONGCONG`), xem trước và in vẽ biểu đồ theo mẫu.
9. **Biểu đồ trên màn:** màn dùng lưới như mọi báo cáo SQL khác; biểu đồ chỉ cần hiện ở **xem trước nhúng và in** (mẫu `.frx` tự vẽ). Không tự vẽ biểu đồ bằng control khác.
10. **Biên "Đến ngày":** như B1, B2 (trọn ngày cuối).
11. Không đổi mẫu in trong DB, không ghi `SREPORT*`/`STEMPLATE`/DB. Không làm báo cáo khác.

## Tiêu chí nghiệm thu (mỗi tiêu chí ít nhất một ca selftest, tên ca ghi rõ tiêu chí)

Ca tự tạo dữ liệu trên bản chép (hóa đơn đã thanh toán và chưa thanh toán, `LOAI` khác 0, dòng `XUATVATTU`, combo con, dòng trả `SLNHAP`, nhóm hàng có `DLOAIDOID` 0/1/2/3, nhân viên xuất, ngày ở các tháng khác nhau kể cả tháng 12 năm trước) và tự dọn.

- B3-1: 9 mục lá mở `ReportSqlView`; các mục B1, B2 vẫn như cũ; mục chưa làm vẫn `ReportNotImplementedView`.
- B3-2: CT-NGAY: chỉ hóa đơn `LOAI = 0` đã thanh toán trong kỳ; dòng hàng bỏ `XUATVATTU` và combo con; khi `CoTienGio` bật, hóa đơn không có dòng hàng có một dòng trống ở `Table1` (khi tắt thì không).
- B3-3: CT-HD: `SOLUONG = SLXUAT − SLNHAP`, `TOTAL` bằng tổng `TONGCONG` các hóa đơn đã thanh toán trong kỳ.
- B3-4: LOAIDO: cột Đồ ăn/Đồ uống/Dịch vụ/Đồ khác theo `DLOAIDOID` '0'…'3', `TONGCONG` theo ngày; để trống ngày ra rỗng, không văng.
- B3-5: THANG-GT, THANG-SL: số từng ngày đúng (GT chia 1000; SL là `SLXUAT − SLNHAP`); **mẫu in sau sửa** in ô tổng ngày 18, 19, 24 và tổng cả tháng đúng như ví dụ Quy tắc 5 (đọc chữ trên trang đã dựng, như ca in của B2); hàm sửa không đổi gì khi mẫu không có chuỗi lỗi.
- B3-6: BD-NGAY: đúng 31 dòng, `NGAY` 1…31, số `THANGn` đúng theo ngày-tháng, gồm `LOAI` 0/5/6, bỏ chưa thanh toán.
- B3-7: BD-THANG: đúng 12 dòng, `NAMNAY` là năm chọn, `NAMNGOAI` là năm trước, có tháng 12 (ví dụ Quy tắc 7).
- B3-8: BD-NHOM, BD-NV: tổng theo nhóm hàng / nhân viên xuất, bỏ dòng tổng 0.
- B3-9: xem trước và in dựng được mẫu `LASTTEMPLATEID` của cả 9 báo cáo (ít nhất một trang, biểu đồ không lỗi script); Total trùng tham số đã gỡ; F5 và Xuất Excel hoạt động.
- B3-10: không SQL trong View; tiền `decimal`; file `.cs` ≤ 500 dòng; selftest toàn bộ 0 lỗi.

## Nguyên văn SQL và mã gốc (nguồn chuẩn; agy không được đọc `POS_TAP_SRC_EXPORT`)

## Nguồn: BÁO CÁO CHI TIẾT BÁN HÀNG THEO NGÀY (mã `CT-NGAY`)

Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/BÁO CÁO CHI TIẾT BÁN HÀNG THEO NGÀY__f5321aa7/`

### query.sql

```sql
SELECT ID, NGAY, NAME, TONGCONG, TIENGIAMGIATONG AS TIENGIAMGIA, TIENHANG, TIENTHANHTOAN, 
TIENGIO, PHIDICHVU, TIENTHUE, CONGNO,
(SELECT NAME FROM DKHACHHANG WHERE ID = DKHACHHANGID) AS KHACHHANG FROM TDONHANG WHERE NGAY BETWEEN @FromDate AND @ToDate
AND DATHANHTOAN = 30 AND LOAI = 0
GO;
SELECT TDONHANGID AS PARENTID, TENHANG, SLXUAT AS SOLUONG,
TDONHANGCHITIET.DONGIA, THANHTIEN, TDONHANGCHITIET.TILEGIAMGIA, TDONHANGCHITIET.TIENGIAMGIA
FROM TDONHANGCHITIET INNER JOIN TDONHANG ON TDONHANGCHITIET.TDONHANGID = TDONHANG.ID
INNER JOIN DMATHANG ON TDONHANGCHITIET.DMATHANGID = DMATHANG.ID
WHERE NGAY BETWEEN @FromDate AND @ToDate AND DATHANHTOAN = 30 AND LOAI = 0
AND (COALESCE(XUATVATTU, 0) = 0)
AND COALESCE(COMBOPARENTID, '') = ''
```

### code.cs

```csharp
using System;
using System.Drawing;
using System.Data;
using System.Text;
using System.Windows.Forms;
using No1Lib.Sys;
using No1Lib.Db;
using No1Lib.Utils;
using FirebirdSql.Data.FirebirdClient;
using System.ComponentModel;
using System.Collections.Generic;
using FastReport;

namespace No1Run
{
    public class BaoCaoChiTietBanHangTheoNgay : INo1Report
    {
        public override void AfterGetData(Report rpt, DataSet ds)
        {
            if (Shared.CoTienGio)
            {
                DataTable dt = ds.Tables[0];
                DataTable dtChild = ds.Tables[1];
                foreach (DataRow r in dt.Rows)
                {
                    DataRow[] rows = dtChild.Select("PARENTID='" + r["ID"].ToString() + "'");
                    if (rows.Length == 0)
                    {
                        //add empty row
                        DataRow newRow = dtChild.NewRow();
                        newRow["PARENTID"] = r["ID"].ToString();
                        dtChild.Rows.Add(newRow);
                    }
                }
            }
        }
    }
}

```

## Nguồn: CHI TIẾT BÁN HÀNG THEO HÓA ĐƠN (mã `CT-HD`)

Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/CHI TIẾT BÁN HÀNG THEO HÓA ĐƠN__dd8dbc0c/`

### query.sql

```sql
SELECT TENHANG, 
TDONHANG.NAME AS SOPHIEU,
TDONHANG.TILEGIAMGIA AS CKDONHANG,
TDONHANG.TIENGIAMGIA,
GIOTHANHTOAN,
(SELECT NAME FROM DNHANVIEN WHERE ID = DNHANVIENXUATID) AS NHANVIEN,
(SELECT NAME FROM SUSER WHERE ID = USERTHANHTOANID) AS THUNGAN,
(SELECT NAME FROM DDONVITINH WHERE ID = TDONHANGCHITIET.DDONVITINHID) AS DVT,
COALESCE(SLXUAT, 0) - COALESCE(SLNHAP, 0) AS SOLUONG,
TDONHANGCHITIET.DONGIA,
TDONHANGCHITIET.TILEGIAMGIA,
THANHTIEN,
(SELECT SUM(TONGCONG) FROM TDONHANG WHERE LOAI = 0 AND DATHANHTOAN = 30 AND NGAY BETWEEN @FromDate AND @ToDate) AS TOTAL,
TONGCONG
FROM TDONHANG INNER JOIN TDONHANGCHITIET ON TDONHANG.ID = TDONHANGCHITIET.TDONHANGID
INNER JOIN DMATHANG ON TDONHANGCHITIET.DMATHANGID = DMATHANG.ID
WHERE DATHANHTOAN = 30 AND LOAI = 0 AND NGAY BETWEEN @FromDate AND @ToDate
AND (COALESCE(XUATVATTU, 0) = 0)
AND COALESCE(COMBOPARENTID, '') = ''
```

## Nguồn: TỔNG HỢP DOANH THU THEO LOẠI ĐỒ (mã `LOAIDO`)

Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/TỔNG HỢP DOANH THU THEO LOẠI ĐỒ__5a167ba4/`

### query.sql

```sql
SELECT NGAY,
SUM(CASE WHEN DLOAIDOID = '0' THEN THANHTIEN ELSE 0 END) AS DOAN,
SUM(CASE WHEN DLOAIDOID = '1' THEN THANHTIEN ELSE 0 END) AS DOUONG,
SUM(CASE WHEN DLOAIDOID = '2' THEN THANHTIEN ELSE 0 END) AS DICHVU,
SUM(CASE WHEN DLOAIDOID = '3' THEN THANHTIEN ELSE 0 END) AS DOKHAC,
SUM(THANHTIEN) AS TONGCONG
FROM TDONHANG INNER JOIN TDONHANGCHITIET ON TDONHANG.ID = TDONHANGCHITIET.TDONHANGID
INNER JOIN DMATHANG ON TDONHANGCHITIET.DMATHANGID = DMATHANG.ID
INNER JOIN DNHOMMATHANG ON DMATHANG.DNHOMMATHANGID = DNHOMMATHANG.ID
WHERE NGAY BETWEEN @FromDate AND @ToDate
AND LOAI = 0 AND DATHANHTOAN = 30
AND COALESCE(XUATVATTU, 0) = 0
AND COALESCE(COMBOPARENTID, '') = ''
GROUP BY NGAY
ORDER BY NGAY
```

## Nguồn: BÁO CÁO TỔNG HỢP GIÁ TRỊ BÁN THEO THÁNG (mã `THANG-GT`)

Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/BÁO CÁO TỔNG HỢP GIÁ TRỊ BÁN THEO THÁNG__b36b6d81/`

### query.sql

```sql
SELECT
    DNHOMMATHANG.NAME AS NHOM, DMATHANG.CODE, DMATHANG.NAME, (SELECT NAME FROM DDONVITINH WHERE ID=TDONHANGCHITIET.DDONVITINHID) AS DVT
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=01 THEN THANHTIEN / 1000 ELSE 0 END) AS D01
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=02 THEN THANHTIEN / 1000 ELSE 0 END) AS D02
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=03 THEN THANHTIEN / 1000 ELSE 0 END) AS D03
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=04 THEN THANHTIEN / 1000 ELSE 0 END) AS D04
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=05 THEN THANHTIEN / 1000 ELSE 0 END) AS D05
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=06 THEN THANHTIEN / 1000 ELSE 0 END) AS D06
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=07 THEN THANHTIEN / 1000 ELSE 0 END) AS D07
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=08 THEN THANHTIEN / 1000 ELSE 0 END) AS D08
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=09 THEN THANHTIEN / 1000 ELSE 0 END) AS D09
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=10 THEN THANHTIEN / 1000 ELSE 0 END) AS D10
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=11 THEN THANHTIEN / 1000 ELSE 0 END) AS D11
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=12 THEN THANHTIEN / 1000 ELSE 0 END) AS D12
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=13 THEN THANHTIEN / 1000 ELSE 0 END) AS D13
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=14 THEN THANHTIEN / 1000 ELSE 0 END) AS D14
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=15 THEN THANHTIEN / 1000 ELSE 0 END) AS D15
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=16 THEN THANHTIEN / 1000 ELSE 0 END) AS D16
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=17 THEN THANHTIEN / 1000 ELSE 0 END) AS D17
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=18 THEN THANHTIEN / 1000 ELSE 0 END) AS D18
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=19 THEN THANHTIEN / 1000 ELSE 0 END) AS D19
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=20 THEN THANHTIEN / 1000 ELSE 0 END) AS D20
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=21 THEN THANHTIEN / 1000 ELSE 0 END) AS D21
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=22 THEN THANHTIEN / 1000 ELSE 0 END) AS D22
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=23 THEN THANHTIEN / 1000 ELSE 0 END) AS D23
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=24 THEN THANHTIEN / 1000 ELSE 0 END) AS D24
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=25 THEN THANHTIEN / 1000 ELSE 0 END) AS D25
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=26 THEN THANHTIEN / 1000 ELSE 0 END) AS D26
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=27 THEN THANHTIEN / 1000 ELSE 0 END) AS D27
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=28 THEN THANHTIEN / 1000 ELSE 0 END) AS D28
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=29 THEN THANHTIEN / 1000 ELSE 0 END) AS D29
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=30 THEN THANHTIEN / 1000 ELSE 0 END) AS D30
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=31 THEN THANHTIEN / 1000 ELSE 0 END) AS D31
FROM TDONHANG INNER JOIN TDONHANGCHITIET ON TDONHANGCHITIET.TDONHANGID=TDONHANG.ID
INNER JOIN DMATHANG ON TDONHANGCHITIET.DMATHANGID = DMATHANG.ID
INNER JOIN DNHOMMATHANG ON DMATHANG.DNHOMMATHANGID = DNHOMMATHANG.ID
WHERE EXTRACT(MONTH FROM NGAY)=@MONTH AND EXTRACT(YEAR FROM NGAY)=@YEAR
AND LOAI = 0 AND DATHANHTOAN = 30
AND COALESCE(XUATVATTU, 0) = 0
AND COALESCE(COMBOPARENTID, '') = ''
GROUP BY DNHOMMATHANG.NAME, CODE, DMATHANG.NAME, TDONHANGCHITIET.DDONVITINHID
```

## Nguồn: BÁO CÁO TỔNG HỢP SỐ LƯỢNG BÁN THEO THÁNG (mã `THANG-SL`)

Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/BÁO CÁO TỔNG HỢP SỐ LƯỢNG BÁN THEO THÁNG__b1c4dfb1/`

### query.sql

```sql
SELECT
    DNHOMMATHANG.NAME AS NHOM, DMATHANG.CODE, DMATHANG.NAME, (SELECT NAME FROM DDONVITINH WHERE ID=TDONHANGCHITIET.DDONVITINHID) AS DVT
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=01 THEN SLXUAT - SLNHAP ELSE 0 END) AS D01
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=02 THEN SLXUAT - SLNHAP ELSE 0 END) AS D02
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=03 THEN SLXUAT - SLNHAP ELSE 0 END) AS D03
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=04 THEN SLXUAT - SLNHAP ELSE 0 END) AS D04
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=05 THEN SLXUAT - SLNHAP ELSE 0 END) AS D05
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=06 THEN SLXUAT - SLNHAP ELSE 0 END) AS D06
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=07 THEN SLXUAT - SLNHAP ELSE 0 END) AS D07
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=08 THEN SLXUAT - SLNHAP ELSE 0 END) AS D08
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=09 THEN SLXUAT - SLNHAP ELSE 0 END) AS D09
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=10 THEN SLXUAT - SLNHAP ELSE 0 END) AS D10
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=11 THEN SLXUAT - SLNHAP ELSE 0 END) AS D11
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=12 THEN SLXUAT - SLNHAP ELSE 0 END) AS D12
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=13 THEN SLXUAT - SLNHAP ELSE 0 END) AS D13
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=14 THEN SLXUAT - SLNHAP ELSE 0 END) AS D14
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=15 THEN SLXUAT - SLNHAP ELSE 0 END) AS D15
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=16 THEN SLXUAT - SLNHAP ELSE 0 END) AS D16
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=17 THEN SLXUAT - SLNHAP ELSE 0 END) AS D17
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=18 THEN SLXUAT - SLNHAP ELSE 0 END) AS D18
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=19 THEN SLXUAT - SLNHAP ELSE 0 END) AS D19
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=20 THEN SLXUAT - SLNHAP ELSE 0 END) AS D20
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=21 THEN SLXUAT - SLNHAP ELSE 0 END) AS D21
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=22 THEN SLXUAT - SLNHAP ELSE 0 END) AS D22
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=23 THEN SLXUAT - SLNHAP ELSE 0 END) AS D23
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=24 THEN SLXUAT - SLNHAP ELSE 0 END) AS D24
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=25 THEN SLXUAT - SLNHAP ELSE 0 END) AS D25
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=26 THEN SLXUAT - SLNHAP ELSE 0 END) AS D26
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=27 THEN SLXUAT - SLNHAP ELSE 0 END) AS D27
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=28 THEN SLXUAT - SLNHAP ELSE 0 END) AS D28
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=29 THEN SLXUAT - SLNHAP ELSE 0 END) AS D29
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=30 THEN SLXUAT - SLNHAP ELSE 0 END) AS D30
    ,SUM(CASE WHEN EXTRACT(DAY FROM NGAY)=31 THEN SLXUAT - SLNHAP ELSE 0 END) AS D31
FROM TDONHANG INNER JOIN TDONHANGCHITIET ON TDONHANGCHITIET.TDONHANGID=TDONHANG.ID
INNER JOIN DMATHANG ON TDONHANGCHITIET.DMATHANGID = DMATHANG.ID
INNER JOIN DNHOMMATHANG ON DMATHANG.DNHOMMATHANGID = DNHOMMATHANG.ID
WHERE EXTRACT(MONTH FROM NGAY)=@MONTH AND EXTRACT(YEAR FROM NGAY)=@YEAR
AND LOAI = 0 AND DATHANHTOAN = 30
AND COALESCE(XUATVATTU, 0) = 0
AND COALESCE(COMBOPARENTID, '') = ''
GROUP BY DNHOMMATHANG.NAME, CODE, DMATHANG.NAME, TDONHANGCHITIET.DDONVITINHID
```

## Nguồn: BIỂU ĐỒ DOANH SỐ THEO NHÓM (mã `BD-NHOM`)

Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/BIỂU ĐỒ DOANH SỐ THEO NHÓM__5870b82b/`

### query.sql

```sql
SELECT DNHOMMATHANG.NAME, SUM(THANHTIEN) AS TONGCONG FROM TDONHANG INNER JOIN TDONHANGCHITIET ON TDONHANG.ID = TDONHANGCHITIET.TDONHANGID
INNER JOIN DMATHANG ON TDONHANGCHITIET.DMATHANGID = DMATHANG.ID
INNER JOIN DNHOMMATHANG ON DMATHANG.DNHOMMATHANGID = DNHOMMATHANG.ID
WHERE NGAY BETWEEN @FromDate AND @ToDate AND DATHANHTOAN = 30 AND LOAI = 0
GROUP BY DNHOMMATHANG.NAME
HAVING SUM(THANHTIEN) <> 0
```

## Nguồn: BIỂU ĐỒ DOANH THU NGÀY TRONG THÁNG (mã `BD-NGAY`)

Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/BIỂU ĐỒ DOANH THU NGÀY TRONG THÁNG__7c69ef99/`

### query.sql

```sql
SELECT
0 AS NGAY, 
0 AS THANG1, 0 AS THANG2, 0 AS THANG3, 0 AS THANG4, 0 AS THANG5, 0 AS THANG6, 0 AS THANG7, 0 AS THANG8, 0 AS THANG9, 0 AS THANG10, 0 AS THANG11, 0 AS THANG12 FROM RDB$DATABASE
WHERE 0 = 1
```

### code.cs

```csharp
using System;
using System.Drawing;
using System.Data;
using System.Text;
using System.Windows.Forms;
using No1Lib.Sys;
using No1Lib.Db;
using No1Lib.Utils;
using FirebirdSql.Data.FirebirdClient;
using System.ComponentModel;
using System.Collections.Generic;
using FastReport;

namespace No1Run
{
    public class BieuDoDoanhThuNgayTrongThang : INo1Report
    {
        public override void AfterGetData(Report rpt, DataSet ds)
        {
            int year = ConvertTo.Int(lstControls["@Year"].EditValue);
            DataTable dt = ds.Tables[0];
            for (int i = 1; i <= 31; i++)
            {
                string sql = @"SELECT
        SUM(CASE WHEN EXTRACT(DAY FROM NGAY) = @Ngay AND EXTRACT(MONTH FROM NGAY) = 1 THEN TONGCONG ELSE 0 END) AS THANG1,
SUM(CASE WHEN EXTRACT(DAY FROM NGAY) = @Ngay AND EXTRACT(MONTH FROM NGAY) = 2 THEN TONGCONG ELSE 0 END) AS THANG2,
SUM(CASE WHEN EXTRACT(DAY FROM NGAY) = @Ngay AND EXTRACT(MONTH FROM NGAY) = 3 THEN TONGCONG ELSE 0 END) AS THANG3,
SUM(CASE WHEN EXTRACT(DAY FROM NGAY) = @Ngay AND EXTRACT(MONTH FROM NGAY) = 4 THEN TONGCONG ELSE 0 END) AS THANG4,
SUM(CASE WHEN EXTRACT(DAY FROM NGAY) = @Ngay AND EXTRACT(MONTH FROM NGAY) = 5 THEN TONGCONG ELSE 0 END) AS THANG5,
SUM(CASE WHEN EXTRACT(DAY FROM NGAY) = @Ngay AND EXTRACT(MONTH FROM NGAY) = 6 THEN TONGCONG ELSE 0 END) AS THANG6,
SUM(CASE WHEN EXTRACT(DAY FROM NGAY) = @Ngay AND EXTRACT(MONTH FROM NGAY) = 7 THEN TONGCONG ELSE 0 END) AS THANG7,
SUM(CASE WHEN EXTRACT(DAY FROM NGAY) = @Ngay AND EXTRACT(MONTH FROM NGAY) = 8 THEN TONGCONG ELSE 0 END) AS THANG8,
SUM(CASE WHEN EXTRACT(DAY FROM NGAY) = @Ngay AND EXTRACT(MONTH FROM NGAY) = 9 THEN TONGCONG ELSE 0 END) AS THANG9,
SUM(CASE WHEN EXTRACT(DAY FROM NGAY) = @Ngay AND EXTRACT(MONTH FROM NGAY) = 10 THEN TONGCONG ELSE 0 END) AS THANG10,
SUM(CASE WHEN EXTRACT(DAY FROM NGAY) = @Ngay AND EXTRACT(MONTH FROM NGAY) = 11 THEN TONGCONG ELSE 0 END) AS THANG11,
SUM(CASE WHEN EXTRACT(DAY FROM NGAY) = @Ngay AND EXTRACT(MONTH FROM NGAY) = 12 THEN TONGCONG ELSE 0 END) AS THANG12
FROM TDONHANG WHERE (LOAI = 0 OR LOAI = 5 OR LOAI = 6) AND DATHANHTOAN = 30 AND EXTRACT(YEAR FROM NGAY) = @Year";
                FbCommand cmd = Config.Db.GetCommand(sql);
                cmd.Parameters.Add("@Year", FbDbType.Integer).Value = year;
                cmd.Parameters.Add("@Ngay", FbDbType.Integer).Value = i;

                DataRow r = Config.Db.GetFirstRow(cmd);
                dt.ImportRow(r);
            }
        }
    }
}

```

## Nguồn: BIỂU ĐỒ DOANH THU THÁNG TRONG NĂM (mã `BD-THANG`)

Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/BIỂU ĐỒ DOANH THU THÁNG TRONG NĂM__0dd3d9b7/`

### query.sql

```sql
SELECT 0 AS THANG, 0 AS NAMNAY, 0 AS NAMNGOAI FROM DMATHANG WHERE 0 = 1
```

### code.cs

```csharp
using System;
using System.Drawing;
using System.Data;
using System.Text;
using System.Windows.Forms;
using No1Lib.Sys;
using No1Lib.Db;
using No1Lib.Utils;
using FirebirdSql.Data.FirebirdClient;
using System.ComponentModel;
using System.Collections.Generic;
using FastReport;

namespace No1Run
{
    public class BieuDoDoanhThuThangTrongNam : INo1Report
    {        
        public override void AfterGetData(Report rpt, DataSet ds)
        {
            int year = ConvertTo.Int(lstControls["@Year"].EditValue);
            DataTable dt = ds.Tables[0];
            for (int i = 1; i < 12; i++)
            {
                string sql = @"SELECT 0 AS THANG, SUM(CASE WHEN EXTRACT(YEAR FROM NGAY) = @Year AND EXTRACT(MONTH FROM NGAY) = @Month THEN TONGCONG ELSE 0 END) AS NAMNGOAI, 
                    SUM(CASE WHEN EXTRACT(YEAR FROM NGAY) = @Year - 1 AND EXTRACT(MONTH FROM NGAY) = @Month THEN TONGCONG ELSE 0 END) AS NAMNAY FROM TDONHANG
                    WHERE DATHANHTOAN = 30 AND LOAI = 0";

                FbCommand cmd = Config.Db.GetCommand(sql);
                cmd.Parameters.Add("@Year", FbDbType.Integer).Value = year;
                cmd.Parameters.Add("@Month", FbDbType.Integer).Value = i;

                DataRow r = Config.Db.GetFirstRow(cmd);
                r["THANG"] = i;
                dt.ImportRow(r);
            }
        }
    }
}

```

## Nguồn: BIỂU ĐỒ THEO NHÂN VIÊN KINH DOANH (mã `BD-NV`)

Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/BIỂU ĐỒ THEO NHÂN VIÊN KINH DOANH__12ef0b05/`

### query.sql

```sql
SELECT DNHANVIEN.NAME, SUM(TONGCONG) AS TONGCONG FROM TDONHANG
INNER JOIN DNHANVIEN ON DNHANVIEN.ID = DNHANVIENXUATID
WHERE NGAY BETWEEN @FromDate AND @ToDate AND DATHANHTOAN = 30 AND LOAI = 0
GROUP BY DNHANVIEN.NAME
HAVING SUM(TONGCONG) <> 0
```
