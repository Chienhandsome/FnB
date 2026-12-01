# Spec B4: Báo cáo kho SQL (tồn kho, xuất nhập tồn, thẻ kho, hạn dùng)

- Trạng thái: **ĐÃ DUYỆT 01/12/2026** (Chiến: "làm tiếp B4 luôn khi B3 xong"; phạm vi B4 và Q6 "giữ y hệt" đã duyệt 30/11 trong [`cau-hoi.md`](cau-hoi.md)).
- Thuộc: [`index.md`](index.md) đợt B4 ([`dot-giao.md`](dot-giao.md)). Base: `origin/main` @ `69c72f9` (sau B3).
- Loại: **nặng** (kho, giá vốn).

## Phạm vi

Thêm 7 báo cáo vào khung báo cáo SQL chung (B1–B3), cùng cách làm. Không viết khung mới.

| Mã | Mục menu (SREPORT) | SREPORT.ID bắt đầu | Tham số (`SREPORT.PARAMS`) | Mẫu |
|---|---|---|---|---|
| TONKHO | BÁO CÁO HÀNG TỒN KHO | 4b5b6d54 | `@ToDate` Ngày (bắt buộc), `@DKHOHANGID` Kho, `@DNHOMMATHANGID` Nhóm hàng | 857a659f |
| XNT | BÁO CÁO TỔNG HỢP XUẤT NHẬP TỒN | cc7ff016 | `@FromDate`, `@ToDate` (bắt buộc), `@DKHOHANGID` Kho, `@DNHOMHANGID` Nhóm hàng | 5b9b4f92 |
| XNT-CT | BÁO CÁO TỔNG HỢP XUẤT NHẬP TỒN CHI TIẾT | dc1361e9 | `@DKHOHANGID` Kho (duy nhất) | 26881cef |
| THEKHO | THẺ KHO | e3689095 | `@FromDate`, `@ToDate`, `@DMATHANGID` Mặt hàng (bắt buộc), `@DKHOHANGID` Kho | 6329549b |
| HSD-TON | BÁO CÁO HÀNG TỒN KHO CÓ HẠN DÙNG | 04b53620 | `@ToDate` "Tồn ngày" (bắt buộc), Kho, Nhóm hàng | a47569ef |
| HSD-HET | BÁO CÁO HÀNG ĐÃ HẾT HẠN | bea7422c | `@ToDate` "Ngày hết hạn trước" (bắt buộc), Kho, Nhóm hàng | 10ec0f5b |
| HSD-THEO | BÁO CÁO THEO HẠN DÙNG | 791e3b0d | `@FromDate` "Hạn sử dụng từ", `@ToDate` "Hạn sử dụng đến" (bắt buộc), Kho, Nhóm hàng | 975ff9d9 |

Menu: 7 mục này nằm trong nhóm "BÁO CÁO KHO HÀNG" (4 mục trực tiếp và nhóm con "THEO HSD") đã dựng từ cây `SREPORT` ở B0; chỉ cần nối vào `ReportSqlView`.

## Quy tắc

1. **Giữ y hệt SQL và mã gốc** (nguyên văn ở cuối file). Đây là kho: không sửa công thức, kể cả các hành vi lạ dưới đây (Chiến chốt Q6 "giữ y hệt" và Q1 "chỉ sửa lỗi in sai tiền rõ ràng", 30/11). Nếu thấy chỗ nghi sai mà không có trong danh sách này: ghi vào `AGY-NOTES.md`, **không sửa**.
   - **XNT:** `GIAVON` là giá vốn của dòng chi tiết **mới nhất có `GIAVON > 0`** và `NGAY <= @DENNGAY`; giá trị tồn đầu, nhập, xuất đều nhân **một** giá vốn đó (Q6). `if (Ton == 0) GiaVon = 0`; chỉ in dòng có `TONDAU`, `NHAP`, `XUAT` hoặc `TON` khác 0. Bill bán chưa thanh toán không tính; `TDONHANG.STATUS = 30`.
   - **TONKHO:** không lọc `TDONHANG.STATUS`; giá vốn và giá bán lấy từ `DMATHANG` (hiện tại); chỉ dòng `TON <> 0`.
   - **XNT-CT:** **không có lọc ngày** (chỉ kho), không lọc `TDONHANG.STATUS`, không lọc `DATHANHTOAN`; `XUATVATTU = 0`/`= 30` so thẳng (dòng `XUATVATTU` NULL không vào cột bán/vật tư); có cột `QUYDOI` trong `GROUP BY` nhưng không quy đổi số lượng. Giữ y hệt.
   - **THEKHO:** dòng "TỒN ĐẦU KỲ" (`MODE = -1`), từng phiếu (`MODE = 0`, diễn giải "Xuất vật tư" / "Bán hàng" / `TDONHANG.DIENGIAI`), dòng "TỒN CUỐI KỲ" (`MODE = 1`); tồn cộng dồn; các cột giá trị luôn 0 như gốc (`GiaTriTon` không tính). Ô chọn mặt hàng (bắt buộc) chỉ liệt kê mặt hàng `COALESCE(DLOAIMATHANGID, '0') = '0' OR DLOAIMATHANGID = '2'`.
   - **HSD-HET:** điều kiện `HANSUDUNG <= DATEADD(1 DAY TO @ToDate)` (gồm cả mốc 0 giờ ngày hôm sau). Giữ y hệt.
2. **Biên ngày** (`TDONHANG.NGAY`, `TDONHANGCHITIET.HANSUDUNG` là TIMESTAMP):
   - Câu dùng `BETWEEN … AND @ToDate`/`@DENNGAY` (XNT, THEKHO, HSD-THEO): như B1–B3, truyền cuối ngày 23:59:59 (trọn ngày cuối).
   - Câu dùng `DATEADD(1 DAY TO @ToDate)` (TONKHO, HSD-TON, HSD-HET): truyền **0 giờ** của ngày chọn (đã gồm trọn ngày đó). Không truyền 23:59:59, nếu không sẽ tính thêm gần một ngày.
   - XNT: `GIAVON` lấy dòng `NGAY <= @DENNGAY` cùng biên cuối ngày như trên.
   - Mặc định ngày như app gốc (B3, Chiến chốt 01/12): ô "từ" = đầu tháng, ô còn lại = hôm nay.
3. **Ô chọn mẫu:** TONKHO và XNT có thêm "Mẫu 80" với `TEMPLATE` rỗng: không liệt kê (khung B3 đã lọc mẫu rỗng).
4. **THEKHO, ô Mặt hàng:** lookup `DMATHANG` chỉ liệt kê mặt hàng `STATUS = 30` và `(COALESCE(DLOAIMATHANGID, '0') = '0' OR DLOAIMATHANGID = '2')` (giống `CustomLoadData` gốc). Thiếu mặt hàng thì báo bắt buộc như các ô bắt buộc khác, không chạy truy vấn.
5. **Quyền xem giá nhập:** TONKHO (`GIAVON`, `GIATRIVON`) và XNT (`GIAVON`, mọi cột giá trị) chỉ đưa cột giá vốn/giá trị vốn khi người dùng là quản trị hoặc có quyền "Xem giá nhập" (dùng đúng cách B2 đã kiểm). Không có quyền: **vẫn chạy báo cáo số lượng**, nhưng các cột giá vốn và giá trị theo giá vốn không có trong lưới, `DataSet` in và Excel (Services gán 0 cho các cột đó trước khi trả kết quả, giữ cột để mẫu in không lỗi; ô in hiện 0). `GIABAN`, `GIATRIBAN` của TONKHO không cần quyền. THEKHO, XNT-CT, ba báo cáo HSD không có giá vốn.
6. Không đổi mẫu in trong DB, không ghi `SREPORT*`/`STEMPLATE`/DB. Không làm báo cáo khác.

## Tiêu chí nghiệm thu (mỗi tiêu chí ít nhất một ca selftest, tên ca "B4-<số>")

Ca tự tạo dữ liệu trên bản chép: hai kho; mặt hàng loại 0, loại 2 và loại khác (không được ra); mặt hàng có hạn dùng (`COHANSUDUNG = 30`) với các `HANSUDUNG` trước, trong, sau kỳ; phiếu nhập (`LOAI = 1`), tồn đầu (`97`), chuyển kho (`3`), kiểm kê (`4`), xuất khác (`2`), bill bán đã/chưa thanh toán, dòng xuất vật tư, phiếu `STATUS` khác 30; giá vốn đổi giữa hai phiếu. Tự dọn.

- B4-1: 7 mục lá mở `ReportSqlView`; các mục B1–B3 như cũ.
- B4-2: TONKHO: tồn đến ngày theo kho/nhóm; `GIATRIVON = GIAVON × TON`, `GIATRIBAN = GIABAN × TON`; bỏ dòng tồn 0; bill chưa thanh toán không tính.
- B4-3: XNT: tồn đầu, nhập, xuất, tồn đúng theo kỳ; mọi giá trị nhân giá vốn mới nhất (ví dụ: nhập 10 cái giá vốn 10.000 tháng trước, tháng này dòng mới giá vốn 12.000, xuất 4: tồn đầu 10 → 120.000, xuất 4 → 48.000, tồn 6 → 72.000); `Ton = 0` thì cột giá vốn 0 và giá trị tồn 0.
- B4-4: XNT-CT: đúng từng cột theo `LOAI`/`XUATVATTU`, không lọc ngày, lọc kho.
- B4-5: THEKHO: dòng tồn đầu, từng phiếu theo thứ tự `NGAY, TIMECREATED`, tồn cộng dồn, tồn cuối; ô mặt hàng không liệt kê mặt hàng loại khác 0/2; thiếu mặt hàng thì báo bắt buộc, không văng.
- B4-6: ba báo cáo HSD: đúng tập dòng theo điều kiện từng báo cáo (kể cả mốc `HANSUDUNG` đúng ngày hôm sau ở HSD-HET).
- B4-7: quyền "Xem giá nhập": không có quyền thì TONKHO và XNT không lộ giá vốn/giá trị vốn ở lưới, DataSet in, Excel và chuỗi sao chép; có quyền thì đủ.
- B4-8: xem trước và in dựng được mẫu `LASTTEMPLATEID` của cả 7 (ít nhất một trang), Total trùng tham số đã gỡ; F5, Xuất Excel hoạt động.
- B4-9: không SQL trong View; tiền và số lượng `decimal`; file `.cs` ≤ 500 dòng; selftest toàn bộ 0 lỗi.

## Nguyên văn SQL và mã gốc (nguồn chuẩn; agy không được đọc `POS_TAP_SRC_EXPORT`)

## Nguồn: BÁO CÁO HÀNG TỒN KHO (mã `TONKHO`)

Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/BÁO CÁO HÀNG TỒN KHO__4b5b6d54/`

### query.sql

```sql
SELECT A.*, A.GIAVON * TON AS GIATRIVON, A.GIABAN * TON AS GIATRIBAN FROM
    (
        SELECT 
        (SELECT NAME FROM DNHOMMATHANG WHERE ID = DNHOMMATHANGID) AS NHOMHANG,
        CODE AS MAHANG, NAME AS TENHANG,
        (SELECT NAME FROM DDONVITINH WHERE ID = DDONVITINHID) AS DVT,
        TONTOITHIEU, TONTOIDA, GIABAN, GIAVON,
        (SELECT SUM(COALESCE(SLNHAP, 0) - COALESCE(SLXUAT, 0)) FROM TDONHANG INNER JOIN TDONHANGCHITIET ON TDONHANG.ID = TDONHANGCHITIET.TDONHANGID
        WHERE NGAY < DATEADD(1 DAY TO @ToDate) AND ((LOAI = 0 AND DATHANHTOAN = 30) OR (LOAI <> 0)) AND (CAST(@DKHOHANGID AS VARCHAR(36)) = '' OR DKHOHANGID = @DKHOHANGID) AND DMATHANGID = DMATHANG.ID) AS TON
        FROM DMATHANG WHERE STATUS = 30
        AND (COALESCE(DLOAIMATHANGID, '0') = '0' OR DLOAIMATHANGID = '2')        
        AND (CAST(@DNHOMMATHANGID AS VARCHAR(36)) = '' OR DNHOMMATHANGID = @DNHOMMATHANGID)
    ) A
    WHERE A.TON <> 0
```

## Nguồn: BÁO CÁO TỔNG HỢP XUẤT NHẬP TỒN (mã `XNT`)

Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/BÁO CÁO TỔNG HỢP XUẤT NHẬP TỒN__cc7ff016/`

### query.sql

```sql
SELECT '' AS NHOMHANG, '' AS MAHANG, '' AS TENHANG, '' AS DVT, CAST(0 AS DECIMAL(18, 2)) AS GIAVON, 
CAST(0 AS DECIMAL(18, 2)) AS TONDAU, CAST(0 AS DECIMAL(18, 2)) AS GIATRITONDAU, 
CAST(0 AS DECIMAL(18, 2)) AS NHAP, CAST(0 AS DECIMAL(18, 2)) AS GIATRINHAP, CAST(0 AS DECIMAL(18, 2)) AS XUAT, 
CAST(0 AS DECIMAL(18, 2)) AS GIATRIXUAT, CAST(0 AS DECIMAL(18, 2)) AS TON, CAST(0 AS DECIMAL(18, 2)) AS GIATRITON FROM DMATHANG WHERE 0 = 1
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
    public class BaoCaoTongHopXuatNhapTon : INo1Report
    {
        public override void AfterGetData(Report rpt, DataSet ds)
        {
            DateTime TuNgay = ConvertTo.Date(lstControls["@FromDate"].EditValue);
            DateTime DenNgay = ConvertTo.Date(lstControls["@ToDate"].EditValue);

            string DNHOMHANGID = ConvertTo.String(lstControls["@DNHOMHANGID"].EditValue);
            string DKHOHANGID = ConvertTo.String(lstControls["@DKHOHANGID"].EditValue);

            string sql = @"SELECT A.*, 
    A.SLNHAP * A.GIAVON AS GTNHAP, 
    A.SLXUAT * A.GIAVON AS GTXUAT, 
    A.TONDAU * A.GIAVON AS GTTONDAU
    FROM (SELECT NAME, CODE,     
    (SELECT NAME FROM DNHOMMATHANG WHERE ID = DNHOMMATHANGID) AS NHOM,
    (SELECT NAME FROM DDONVITINH WHERE ID = DDONVITINHID) AS DVT,
    (SELECT FIRST 1 GIAVON FROM TDONHANGCHITIET INNER JOIN TDONHANG ON TDONHANGCHITIET.TDONHANGID = TDONHANG.ID WHERE DMATHANGID=DMATHANG.ID AND GIAVON>0 AND NGAY<=@DENNGAY ORDER BY TDONHANGCHITIET.TIMECREATED DESC) AS GIAVON,
    (
    
        SELECT CASE WHEN SUM(SLNHAP) IS NULL THEN 0 ELSE SUM(SLNHAP) END 
        FROM TDONHANG INNER JOIN TDONHANGCHITIET ON TDONHANG.ID = TDONHANGCHITIET.TDONHANGID 
        WHERE TDONHANG.STATUS = 30 AND TDONHANGCHITIET.DMATHANGID = DMATHANG.ID AND
        TDONHANG.NGAY < @TUNGAY AND ('' = CAST(@DKHOID AS VARCHAR(36)) OR DKHOHANGID = @DKHOID) AND ((LOAI = 0 AND DATHANHTOAN = 30) OR LOAI IS NULL OR LOAI <> 0)
    )
    -
    (
        SELECT CASE WHEN SUM(SLXUAT) IS NULL THEN 0 ELSE SUM(SLXUAT) END 
        FROM TDONHANG INNER JOIN TDONHANGCHITIET ON TDONHANG.ID = TDONHANGCHITIET.TDONHANGID
        WHERE TDONHANG.STATUS = 30 AND TDONHANGCHITIET.DMATHANGID = DMATHANG.ID AND
        TDONHANG.NGAY < @TUNGAY AND ('' = CAST(@DKHOID AS VARCHAR(36)) OR DKHOHANGID = @DKHOID) AND ((LOAI = 0 AND DATHANHTOAN = 30) OR LOAI IS NULL OR LOAI <> 0)
    ) AS TONDAU
    ,    
    (
        SELECT CASE WHEN SUM(SLNHAP) IS NULL THEN 0 ELSE SUM(SLNHAP) END 
        FROM TDONHANG INNER JOIN TDONHANGCHITIET ON TDONHANG.ID = TDONHANGCHITIET.TDONHANGID 
        WHERE TDONHANG.STATUS = 30 AND TDONHANGCHITIET.DMATHANGID = DMATHANG.ID AND
        TDONHANG.NGAY BETWEEN @TUNGAY AND @DENNGAY AND ('' = CAST(@DKHOID AS VARCHAR(36)) OR DKHOHANGID = @DKHOID) AND ((LOAI = 0 AND DATHANHTOAN = 30) OR LOAI IS NULL OR LOAI <> 0)
    ) AS SLNHAP    
    ,
    (
        SELECT CASE WHEN SUM(SLXUAT) IS NULL THEN 0 ELSE SUM(SLXUAT) END 
        FROM TDONHANG INNER JOIN TDONHANGCHITIET ON TDONHANG.ID = TDONHANGCHITIET.TDONHANGID
        WHERE TDONHANG.STATUS = 30 AND TDONHANGCHITIET.DMATHANGID = DMATHANG.ID AND
        TDONHANG.NGAY BETWEEN @TUNGAY AND @DENNGAY AND ('' = CAST(@DKHOID AS VARCHAR(36)) OR DKHOHANGID = @DKHOID) AND ((LOAI = 0 AND DATHANHTOAN = 30) OR LOAI IS NULL OR LOAI <> 0)
    ) AS SLXUAT
    FROM DMATHANG 
    WHERE 
    (COALESCE(DLOAIMATHANGID, '0') = '0' OR DLOAIMATHANGID = '2') AND
    STATUS = 30 AND (CAST(@DNHOMMATHANGID AS VARCHAR(36)) = '' OR DNHOMMATHANGID = @DNHOMMATHANGID)) A";
            FbCommand cmd = Config.Db.GetCommand(sql);
            cmd.Parameters.Add("@TUNGAY", FbDbType.TimeStamp).Value = TuNgay;
            cmd.Parameters.Add("@DENNGAY", FbDbType.TimeStamp).Value = DenNgay;

            cmd.Parameters.Add("@DNHOMMATHANGID", FbDbType.VarChar).Value = DNHOMHANGID;
            cmd.Parameters.Add("@DKHOID", FbDbType.VarChar).Value = DKHOHANGID;

            DataTable dtMatHang = Config.Db.GetTable(cmd);
            DataTable dt = ds.Tables[0];
            foreach (DataRow r in dtMatHang.Rows)
            {
                string MaHang = r["CODE"].ToString();
                string TenHang = r["NAME"].ToString();
                string NhomHang = r["NHOM"].ToString();
                string Dvt = r["DVT"].ToString();
                decimal GiaVon = ConvertTo.Decimal(r["GIAVON"]);
                decimal TonDau = ConvertTo.Decimal(r["TONDAU"]);
                decimal GtTonDau = ConvertTo.Decimal(r["GTTONDAU"]);
                decimal SlNhap = ConvertTo.Decimal(r["SLNHAP"]);
                decimal GtNhap = ConvertTo.Decimal(r["GTNHAP"]);
                decimal SlXuat = ConvertTo.Decimal(r["SLXUAT"]);
                decimal GtXuat = ConvertTo.Decimal(r["GTXUAT"]);

                decimal Ton = TonDau + SlNhap - SlXuat;
                decimal GiaTriTon = GtTonDau + GtNhap - GtXuat;

                if (Ton == 0) GiaVon = 0;

                if (TonDau != 0 || SlNhap != 0 || SlXuat != 0 || Ton != 0)
                {
                    DataRow newRow = dt.NewRow();
                    newRow["NHOMHANG"] = NhomHang;
                    newRow["MAHANG"] = MaHang;
                    newRow["TENHANG"] = TenHang;
                    newRow["DVT"] = Dvt;
                    newRow["GIAVON"] = GiaVon;
                    newRow["TONDAU"] = TonDau;
                    newRow["GIATRITONDAU"] = GtTonDau;
                    newRow["NHAP"] = SlNhap;
                    newRow["GIATRINHAP"] = GtNhap;
                    newRow["XUAT"] = SlXuat;
                    newRow["GIATRIXUAT"] = GtXuat;
                    newRow["TON"] = Ton;
                    newRow["GIATRITON"] = GiaTriTon;
                    dt.Rows.Add(newRow);
                }
            }
        }
    }
}

```

## Nguồn: BÁO CÁO TỔNG HỢP XUẤT NHẬP TỒN CHI TIẾT (mã `XNT-CT`)

Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/BÁO CÁO TỔNG HỢP XUẤT NHẬP TỒN CHI TIẾT__dc1361e9/`

### query.sql

```sql
SELECT
    NHOM, CODE, NAME, DVT
    ,SUM(TONDAU) AS TONDAU
    ,SUM(SLNHAPMUA) AS SLNHAPMUA
    ,SUM(SLNHAPDIEUCHINH) AS SLNHAPDIEUCHINH
    ,SUM(SLNHAPCHUYENKHO) AS SLNHAPCHUYENKHO
    ,SUM(SLNHAPMUA + SLNHAPDIEUCHINH + SLNHAPCHUYENKHO) AS TONGNHAP
    ,SUM(SLXUATBAN) AS SLXUATBAN
    ,SUM(SLXUATVATTU) AS SLXUATVATTU
    ,SUM(SLXUATDIEUCHINH) AS SLXUATDIEUCHINH
    ,SUM(SLXUATCHUYENKHO) AS SLXUATCHUYENKHO
    ,SUM(SLXUATKHAC) AS SLXUATKHAC
    ,SUM(SLXUATBAN + SLXUATVATTU + SLXUATDIEUCHINH + SLXUATCHUYENKHO + SLXUATKHAC) AS TONGXUAT
    ,SUM(TONDAU + SLNHAPMUA + SLNHAPDIEUCHINH + SLNHAPCHUYENKHO - SLXUATBAN - SLXUATVATTU - SLXUATDIEUCHINH - SLXUATCHUYENKHO - SLXUATKHAC) AS TONKHO
FROM
(
    SELECT
        DNHOMMATHANG.NAME AS NHOM, DMATHANG.CODE, DMATHANG.NAME, (SELECT NAME FROM DDONVITINH WHERE ID=DMATHANG.DDONVITINHID) AS DVT, 
        CASE WHEN COALESCE(QUYDOI,0)=0 THEN 1 ELSE QUYDOI END AS QUYDOI
        ,CASE WHEN LOAI=97 THEN SLNHAP ELSE 0 END AS TONDAU
        ,CASE WHEN LOAI=1 THEN SLNHAP ELSE 0 END AS SLNHAPMUA
        ,CASE WHEN LOAI=4 THEN SLNHAP ELSE 0 END AS SLNHAPDIEUCHINH
        ,CASE WHEN LOAI=3 THEN SLNHAP ELSE 0 END AS SLNHAPCHUYENKHO
        ,CASE WHEN LOAI=0 AND XUATVATTU=0 THEN SLXUAT ELSE 0 END AS SLXUATBAN
        ,CASE WHEN LOAI=0 AND XUATVATTU=30 THEN SLXUAT ELSE 0 END AS SLXUATVATTU
        ,CASE WHEN LOAI=4 THEN SLXUAT ELSE 0 END AS SLXUATDIEUCHINH
        ,CASE WHEN LOAI=3 THEN SLXUAT ELSE 0 END AS SLXUATCHUYENKHO    
        ,CASE WHEN LOAI=2 THEN SLXUAT ELSE 0 END AS SLXUATKHAC
    FROM TDONHANG INNER JOIN TDONHANGCHITIET ON TDONHANGCHITIET.TDONHANGID=TDONHANG.ID
    INNER JOIN DMATHANG ON TDONHANGCHITIET.DMATHANGID = DMATHANG.ID
    INNER JOIN DNHOMMATHANG ON DMATHANG.DNHOMMATHANGID = DNHOMMATHANG.ID
    WHERE (DLOAIMATHANGID='0' OR DLOAIMATHANGID='2') AND (DKHOHANGID=@DKHOHANGID OR CAST(@DKHOHANGID AS VARCHAR(36))='')
    AND DMATHANG.STATUS = 30
)t GROUP BY NHOM, CODE, NAME, DVT, QUYDOI ORDER BY NHOM, NAME
```

## Nguồn: THẺ KHO (mã `THEKHO`)

Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/THẺ KHO__e3689095/`

### query.sql

```sql
SELECT '' AS SOPHIEU, CURRENT_DATE AS NGAYTHANG, '' AS DIENGIAI, CAST(0 AS DECIMAL(18, 2)) AS SLNHAP, CAST(0 AS DECIMAL(18, 2)) AS SLXUAT, CAST(0 AS DECIMAL(18, 2)) AS SLTON, 0 AS MODE, CAST(0 AS DECIMAL(18, 2)) AS GIATRINHAP, CAST(0 AS DECIMAL(18, 2)) AS GIATRIXUAT, CAST(0 AS DECIMAL(18, 2)) AS GIATRITON, 0 AS GIANHAP, CAST(0 AS DECIMAL(18, 2)) AS GIAXUAT, CAST(0 AS DECIMAL(18, 2)) AS GIATON FROM DMATHANG WHERE 0 = 1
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
    public class TheKho : INo1Report
    {
        public override void OnCreatingParamControl(string paramName, INo1Control control)
        {
            if (paramName == "@DMATHANGID")
            {
                (control as No1GridLookup).CustomLoadData += new CustomLoadDataHandler(TheKho_CustomLoadData);
            }
        }

        void TheKho_CustomLoadData(object sender, CustomLoadDataArgs e)
        {
            if (e.Where.Length > 0) e.Where += " AND ";
            e.Where += "(COALESCE(DLOAIMATHANGID, '0') = '0' OR DLOAIMATHANGID = '2')";
        }

        public override void AfterGetData(Report rpt, DataSet ds)
        {
            GetNhapXuatTon(ds, lstControls);
        }

        internal static void GetNhapXuatTon(DataSet ds, Dictionary<string, INo1Control> lstControls)
        {
            DataTable dt = ds.Tables[0];

            string sql = @"SELECT COALESCE(SUM(COALESCE(SLNHAP, 0) - COALESCE(SLXUAT, 0)), 0) AS SOLUONG FROM TDONHANGCHITIET INNER JOIN TDONHANG ON TDONHANG.ID = TDONHANGCHITIET.TDONHANGID
    WHERE DMATHANGID = @DMATHANGID AND (CAST(@DKHOID AS VARCHAR(36)) = '' OR TDONHANGCHITIET.DKHOHANGID = @DKHOID)
    AND ((LOAI = 0 AND DATHANHTOAN = 30) OR LOAI IS NULL OR LOAI <> 0)
    AND NGAY < @TUNGAY";
            DateTime TuNgay = ConvertTo.Date(lstControls["@FromDate"].EditValue);
            DateTime DenNgay = ConvertTo.Date(lstControls["@ToDate"].EditValue);

            string DMATHANGID = ConvertTo.String(lstControls["@DMATHANGID"].EditValue);
            string DKHOHANGID = ConvertTo.String(lstControls["@DKHOHANGID"].EditValue);
            FbCommand cmd = Config.Db.GetCommand(sql);
            cmd.Parameters.Add("@TUNGAY", FbDbType.TimeStamp).Value = TuNgay;
            cmd.Parameters.Add("@DENNGAY", FbDbType.TimeStamp).Value = DenNgay;
            cmd.Parameters.Add("@DMATHANGID", FbDbType.VarChar).Value = DMATHANGID;
            cmd.Parameters.Add("@DKHOID", FbDbType.VarChar).Value = DKHOHANGID;
            DataRow r = Config.Db.GetFirstRow(cmd);
            decimal SlTon = ConvertTo.Decimal(r["SOLUONG"]);

            AddRow(dt, "", DBNull.Value, "TỒN ĐẦU KỲ", DBNull.Value, DBNull.Value, SlTon, -1, DBNull.Value, DBNull.Value, 0, DBNull.Value, DBNull.Value, DBNull.Value);

            sql = @"SELECT 
                TDONHANG.NAME AS SOPHIEU, NGAY, 
            CASE WHEN LOAI = 0 AND XUATVATTU = 30 THEN 'Xuất vật tư'
            WHEN LOAI = 0 THEN 'Bán hàng' ELSE TDONHANG.DIENGIAI END AS DIENGIAI, COALESCE(TDONHANGCHITIET.SLNHAP, 0) AS SLNHAP, COALESCE(TDONHANGCHITIET.SLXUAT, 0) AS SLXUAT
    FROM TDONHANG INNER JOIN TDONHANGCHITIET ON TDONHANG.ID = TDONHANGCHITIET.TDONHANGID
    WHERE TDONHANG.STATUS = 30 AND TDONHANGCHITIET.DMATHANGID = @DMATHANGID AND (CAST(@DKHOID AS VARCHAR(36)) = '' OR TDONHANGCHITIET.DKHOHANGID = @DKHOID)
    AND NGAY BETWEEN @TUNGAY AND @DENNGAY  AND ((LOAI = 0 AND DATHANHTOAN = 30) OR LOAI IS NULL OR LOAI <> 0)
    ORDER BY NGAY, TDONHANG.TIMECREATED";

            cmd.CommandText = sql;
            DataTable dtNhapXuat = Config.Db.GetTable(cmd);

            foreach (DataRow rNhapXuat in dtNhapXuat.Rows)
            {
                SlTon = SlTon + ConvertTo.Decimal(rNhapXuat["SLNHAP"]) - ConvertTo.Decimal(rNhapXuat["SLXUAT"]);
                //GiaTriTon = GiaTriTon + ConvertTo.Decimal(rNhapXuat["GIATRINHAP"]) - ConvertTo.Decimal(rNhapXuat["GIATRIXUAT"]);
                AddRow(dt, rNhapXuat["SOPHIEU"].ToString(), rNhapXuat["NGAY"], rNhapXuat["DIENGIAI"].ToString(), rNhapXuat["SLNHAP"], rNhapXuat["SLXUAT"], SlTon, 0, 0, 0, 0, 0, 0, 0);
            }

            AddRow(dt, "", DBNull.Value, "TỒN CUỐI KỲ", DBNull.Value, DBNull.Value, SlTon, 1, DBNull.Value, DBNull.Value, 0, DBNull.Value, DBNull.Value, DBNull.Value);
        }

        private static void AddRow(DataTable dt, string SoPhieu, object NgayThang, string DienGiai, object SlNhap, object SlXuat, object SlTon,
            int Mode, object GiaTriNhap, object GiaTriXuat, object GiaTriTon, object GiaNhap, object GiaXuat, object GiaTon)
        {
            DataRow r = dt.NewRow();
            r["SOPHIEU"] = SoPhieu;
            r["NGAYTHANG"] = NgayThang;
            r["DIENGIAI"] = DienGiai;
            r["SLNHAP"] = SlNhap;
            r["SLXUAT"] = SlXuat;
            r["SLTON"] = SlTon;
            r["MODE"] = Mode;
            r["GIATRINHAP"] = GiaTriNhap;
            r["GIATRIXUAT"] = GiaTriXuat;
            r["GIATRITON"] = GiaTriTon;
            r["GIANHAP"] = GiaNhap;
            r["GIAXUAT"] = GiaXuat;
            if (SlTon != DBNull.Value)
            {
                r["GIATON"] = ((ConvertTo.Decimal(SlTon) == 0) ? 0 : Math.Round(ConvertTo.Decimal(GiaTriTon) / ConvertTo.Decimal(SlTon), 2));
            }
            dt.Rows.Add(r);
        }
    }
}

```

## Nguồn: BÁO CÁO HÀNG TỒN KHO CÓ HẠN DÙNG (mã `HSD-TON`)

Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/BÁO CÁO HÀNG TỒN KHO CÓ HẠN DÙNG__04b53620/`

### query.sql

```sql
SELECT DMATHANG.CODE AS MAHANG, DMATHANG.NAME AS TENHANG, 
(SELECT NAME FROM DDONVITINH WHERE ID = DMATHANG.DDONVITINHID) AS DVT,
(SELECT NAME FROM DNHOMMATHANG WHERE ID = DMATHANG.DNHOMMATHANGID) AS NHOMHANG,
SUM(COALESCE(SLNHAP, 0) - COALESCE(SLXUAT, 0)) AS TON,
HANSUDUNG
FROM TDONHANG INNER JOIN TDONHANGCHITIET ON TDONHANG.ID = TDONHANGCHITIET.TDONHANGID
INNER JOIN DMATHANG ON TDONHANGCHITIET.DMATHANGID = DMATHANG.ID
WHERE DMATHANG.COHANSUDUNG = 30 AND DMATHANG.STATUS = 30
      AND (CAST(@DNHOMMATHANGID AS VARCHAR(36)) = '' OR DNHOMMATHANGID = @DNHOMMATHANGID)
      AND NGAY < DATEADD(1 DAY TO @ToDate) 
      AND ((LOAI = 0 AND DATHANHTOAN = 30) OR (LOAI <> 0)) 
      AND (CAST(@DKHOHANGID AS VARCHAR(36)) = '' OR DKHOHANGID = @DKHOHANGID)
      GROUP BY HANSUDUNG, DMATHANG.DDONVITINHID, DMATHANG.CODE, DMATHANG.NAME, DMATHANG.DNHOMMATHANGID
HAVING SUM(COALESCE(SLNHAP, 0) - COALESCE(SLXUAT, 0)) <> 0 AND HANSUDUNG IS NOT NULL
```

## Nguồn: BÁO CÁO HÀNG ĐÃ HẾT HẠN (mã `HSD-HET`)

Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/BÁO CÁO HÀNG ĐÃ HẾT HẠN__bea7422c/`

### query.sql

```sql
SELECT DMATHANG.CODE AS MAHANG, DMATHANG.NAME AS TENHANG, 
(SELECT NAME FROM DDONVITINH WHERE ID = DMATHANG.DDONVITINHID) AS DVT,
(SELECT NAME FROM DNHOMMATHANG WHERE ID = DMATHANG.DNHOMMATHANGID) AS NHOMHANG,
SUM(COALESCE(SLNHAP, 0) - COALESCE(SLXUAT, 0)) AS TON,
HANSUDUNG
FROM TDONHANG INNER JOIN TDONHANGCHITIET ON TDONHANG.ID = TDONHANGCHITIET.TDONHANGID
INNER JOIN DMATHANG ON TDONHANGCHITIET.DMATHANGID = DMATHANG.ID
WHERE DMATHANG.COHANSUDUNG = 30 AND DMATHANG.STATUS = 30
      AND (CAST(@DNHOMMATHANGID AS VARCHAR(36)) = '' OR DNHOMMATHANGID = @DNHOMMATHANGID)
      AND HANSUDUNG <= DATEADD(1 DAY TO @ToDate) 
      AND ((LOAI = 0 AND DATHANHTOAN = 30) OR (LOAI <> 0)) 
      AND (CAST(@DKHOHANGID AS VARCHAR(36)) = '' OR DKHOHANGID = @DKHOHANGID)
      GROUP BY HANSUDUNG, DMATHANG.DDONVITINHID, DMATHANG.CODE, DMATHANG.NAME, DMATHANG.DNHOMMATHANGID
      HAVING SUM(COALESCE(SLNHAP, 0) - COALESCE(SLXUAT, 0)) <> 0
```

## Nguồn: BÁO CÁO THEO HẠN DÙNG (mã `HSD-THEO`)

Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/BÁO CÁO THEO HẠN DÙNG__791e3b0d/`

### query.sql

```sql
SELECT DMATHANG.CODE AS MAHANG, DMATHANG.NAME AS TENHANG, 
(SELECT NAME FROM DDONVITINH WHERE ID = DMATHANG.DDONVITINHID) AS DVT,
(SELECT NAME FROM DNHOMMATHANG WHERE ID = DMATHANG.DNHOMMATHANGID) AS NHOMHANG,
SUM(COALESCE(SLNHAP, 0) - COALESCE(SLXUAT, 0)) AS TON,
HANSUDUNG
FROM TDONHANG INNER JOIN TDONHANGCHITIET ON TDONHANG.ID = TDONHANGCHITIET.TDONHANGID
INNER JOIN DMATHANG ON TDONHANGCHITIET.DMATHANGID = DMATHANG.ID
WHERE DMATHANG.COHANSUDUNG = 30 AND DMATHANG.STATUS = 30
      AND (CAST(@DNHOMMATHANGID AS VARCHAR(36)) = '' OR DNHOMMATHANGID = @DNHOMMATHANGID)      
      AND ((LOAI = 0 AND DATHANHTOAN = 30) OR (LOAI <> 0)) 
      AND (CAST(@DKHOHANGID AS VARCHAR(36)) = '' OR DKHOHANGID = @DKHOHANGID)
      GROUP BY HANSUDUNG, DMATHANG.DDONVITINHID, DMATHANG.CODE, DMATHANG.NAME, DMATHANG.DNHOMMATHANGID
      HAVING SUM(COALESCE(SLNHAP, 0) - COALESCE(SLXUAT, 0)) <> 0 AND HANSUDUNG BETWEEN @FromDate AND @ToDate
```
