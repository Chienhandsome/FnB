# Spec B1: Công nợ và Báo cáo tồn quỹ (menu Báo cáo)

- Trạng thái: **ĐÃ DUYỆT 30/11/2026** (Chiến: "có thắc mắc thì hỏi, không thì làm hết cho tôi"; quyết định Q1–Q10 trong [`cau-hoi.md`](cau-hoi.md) áp dụng nguyên).
- Thuộc: [`index.md`](index.md) §B1 (`dot-giao.md`). Base: `origin/main` @ 68b0ce3 (sau B0).
- Loại: **nặng** (công nợ, tiền quỹ).

## Phạm vi

1. **Khung màn báo cáo chung** (B0 chưa làm): mở một mục báo cáo SQL từ cây menu bằng một màn gồm:
   - Dải lọc dựng từ `SREPORT.PARAMS` (XML `<Table>`, mỗi tham số: `NAME`, `NOTE` nhãn, `CONTROL` = DATE / LOOKUP / INT / CHECKBOX, `TABLE` nguồn lookup, `MUSTINPUT`). Mặc định DATE = đầu tháng và hôm nay (khớp app gốc: "Từ" 01/11, "Đến" 30/11).
   - Nút Tải dữ liệu (F5), Xem (trước), In, Xuất Excel. In và xem trước dùng `EmbeddedReportPreviewController` và mẫu `LASTTEMPLATEID` (qua `PrintTemplateRepository.LoadReportTemplate`), dữ liệu đưa vào Table0 với đúng tên cột SQL gốc.
   - Trước khi truyền tham số vào mẫu: gỡ `Total` trùng tên tham số (quy tắc trong `docs/specs/in-xuat-excel/nghiep-vu.md`).
   - SQL và công thức nằm trong tầng Data (repository mới, SQL tham số hóa), không SQL trong View. Logic `AfterGetData` (C#) đặt trong Services.
2. **Bảy báo cáo** (mã trong bảng dưới). Giữ y hệt SQL và code gốc (đính kèm ở cuối file), **trừ** các chỗ đánh dấu SỬA.
3. **Tham số lọc** (đúng với `PARAMS` của DB):
   - CN-KH-KY, CN-NCC-KY: `@FromDate` (Từ ngày), `@ToDate` (Đến ngày), nhóm (KH: `@DNHOMKHACHID`; NCC: `@DNHOMKHACHID` tên tham số bị đặt nhầm trong DB, giá trị là nhóm NCC `DNHOMNHACUNGCAP`; giữ tên SQL gốc trong code, hiển thị nhãn "Nhóm nhà cung cấp").
   - DC-KH: `@FromDate`, `@ToDate`, `@DKHACHHANGID` (bắt buộc). DC-NCC: `@FromDate`, `@ToDate`, `@DNHACUNGCAPID` (bắt buộc).
   - TH-KH: nhóm khách. TH-NCC: nhóm NCC.
   - TONQUY: `@FromDate`, `@ToDate`, loại quỹ `@DLOAIQUYID` (`''` tất cả, `0` tiền mặt, `1` ngân hàng, `2` thẻ), tài khoản `@DNGANHANGID` (`DTAIKHOANNGANHANG`).
   - SQL dùng `@TODATE` (hoa) ở CN-KH-KY và CN-NCC-KY: **giữ như gốc**, kết quả đã kiểm trên app gốc là đúng (CHỜ-4). Trong code C# đặt đúng tên tham số bạn truyền.
4. **Bốn sửa lỗi tiền đã chốt** (Q1 "sửa bug tiền"):
   - **TH-NCC (SỬA):** biểu thức tổng nợ phải dùng cùng dấu với báo cáo theo kỳ: `TONGNO = Σ(±TONGCONG − ±TIENTHANHTOAN) − Σ(CHI − THU)` của phiếu, và **thêm** điều kiện `COALESCE(KHONGTHAYDOICONGNO, 0) = 0` ở nhánh phiếu thu chi. Ví dụ chốt: mua chịu 10.000.000, trả 4.000.000 bằng phiếu chi → nợ **6.000.000** (gốc in 14.000.000).
   - Các báo cáo còn lại y hệt gốc, kể cả các chỗ đã ghi "giữ y hệt" (Q3 tồn quỹ `LOAI = 2`, Q4 giảm giá tổng bill không ở B1).
5. **Quyền:** mục báo cáo đã lọc theo SREPORTROLE ở B0. Không thêm quyền xem giá vốn ở B1 (không có cột giá vốn).

## Kiểm nghiệm (đối chiếu với app gốc trên bản chép, cùng seed)

Seed đã có trên bản chép `posbc` (thư mục tạm, không phải DATA.fdb gốc): KHTEST01 (KH có nợ), NCC TEST (PN001 nhập 300.000 trả 100.000; PC001 chi 30.000; TRA01 trả 50.000 LOAI 2), HD001–HD004, PT001 (thu nợ KH 20.000). Số đã đo trên app gốc (30/11):
- CN-KH-KY (01/11–30/11): KHTEST01: Nợ đầu 0, Mua 180.000, Thanh toán 120.000, Nợ cuối 60.000 (đã đo trên app gốc, CHỜ-4). HD004 (27/11, 120.000) **không gắn khách** nên không vào báo cáo khách.
- TONQUY (01/11–30/11): các dòng PN001 chi 100.000 (05/11), HD001 thu 100.000 (10/11), PT001 thu 20.000 (12/11), TRA01 thu 50.000 (22/11, LOAI 2), PC001 chi 30.000 (25/11), HD004 thu 120.000 (27/11). Tồn cuối **160.000** (dòng HD004 mới seed; trước đó đo được 40.000). Dòng TRA01 vào cột Thu (đã đo trên app gốc).
- TH-NCC: sau sửa, nợ NCC TEST = PN001 200.000 − PC001 30.000 = **170.000**. Gốc (bug) in 230.000 (đã tính từ công thức, cần đo lại trên app gốc khi thử).

Tiêu chí nghiệm thu B1 (mỗi tiêu chí một ca selftest tên rõ):
- B1-1: mỗi báo cáo trong bảng mở từ cây menu (`SREPORT` tương ứng), dải lọc hiện đúng tham số và nhãn lấy từ `PARAMS`.
- B1-2: CN-KH-KY, DC-KH, TH-KH, DC-NCC, CN-NCC-KY, TONQUY: số hàng và từng cột khớp kết quả app gốc trên cùng seed (ca dùng seed cố định, so với số cứng đã đo ở trên, ghi rõ nguồn).
- B1-3: TH-NCC sau sửa: khách có mua chịu 10.000.000 trả 4.000.000 → nợ 6.000.000; có phiếu `KHONGTHAYDOICONGNO = 30` thì không tính.
- B1-4: TONQUY giữ dấu `LOAI = 2` đúng như gốc (Q3), ca test ghi rõ.
- B1-5: In/xem trước mẫu (LASTTEMPLATEID) mở được, dữ liệu vào đúng tên cột; Total trùng tham số đã được gỡ.
- B1-6: không SQL trong View; tiền là decimal; SQL tham số hóa.
- B1-7: selftest toàn bộ 0 lỗi; mốc bản chép không đổi ngoài ca mới.

Không làm ở B1: báo cáo khác (B2–B7); thay đổi mẫu in; ghi vào SREPORT/SREPORTTEMPLATE/DB.

## Nguyên văn SQL và mã gốc (nguồn chuẩn để chép công thức; agy không được đọc `POS_TAP_SRC_EXPORT`)


## Nguồn: Báo cáo công nợ khách hàng (theo kỳ) (mã `CN-KH-KY`)
Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/BÁO CÁO CÔNG NỢ KHÁCH HÀNG__3277f782/`

### query.sql

```sql
SELECT ID, TENKHACH, NHOMKHACH, MAKHACH, DIACHI, DIENTHOAI, EMAIL, 
MUADAUKY - THANHTOANDAUKY AS NODAU,
MUATRONGKY AS MUA,
THANHTOANTRONGKY1 + THANHTOANTRONGKY2 AS THANHTOAN,
MUADAUKY - THANHTOANDAUKY + MUATRONGKY - THANHTOANTRONGKY1 - THANHTOANTRONGKY2 AS NOCUOI
FROM
(
SELECT 
(SELECT NAME FROM DNHOMKHACHHANG WHERE ID = DNHOMKHACHHANGID) AS NHOMKHACH, 
DKHACHHANG.ID,
DKHACHHANG.MAKHACH, DKHACHHANG.NAME AS TENKHACH, 
DKHACHHANG.DIACHI, DKHACHHANG.DIENTHOAI, DKHACHHANG.EMAIL,
(
SELECT COALESCE(SUM(COALESCE(TONGCONG, 0) - COALESCE(TIENTHANHTOAN, 0)), 0) FROM TDONHANG WHERE DKHACHHANGID = DKHACHHANG.ID
AND (LOAI = 0 OR LOAI = 99) AND DATHANHTOAN = 30 AND NGAY < @FromDate
)
AS MUADAUKY,
(
SELECT COALESCE(SUM(COALESCE(THU, 0)-COALESCE(CHI, 0)), 0) FROM TTHUCHI WHERE DKHACHHANGID = DKHACHHANG.ID AND COALESCE(KHONGTHAYDOICONGNO, 0) = 0
AND NGAY < @FromDate
)
AS THANHTOANDAUKY,
(
SELECT COALESCE(SUM(COALESCE(TONGCONG, 0)), 0) FROM TDONHANG WHERE DKHACHHANGID = DKHACHHANG.ID
AND (LOAI = 0 OR LOAI = 99) AND DATHANHTOAN = 30 AND NGAY BETWEEN @FromDate AND @TODATE
)
AS MUATRONGKY,
(
SELECT COALESCE(SUM(COALESCE(TIENTHANHTOAN, 0)), 0) FROM TDONHANG WHERE DKHACHHANGID = DKHACHHANG.ID
AND (LOAI = 0 OR LOAI = 99) AND DATHANHTOAN = 30 AND NGAY BETWEEN @FromDate AND @TODATE
)
AS THANHTOANTRONGKY1,
(
SELECT COALESCE(SUM(COALESCE(THU, 0)-COALESCE(CHI, 0)), 0) FROM TTHUCHI WHERE DKHACHHANGID = DKHACHHANG.ID AND COALESCE(KHONGTHAYDOICONGNO, 0) = 0
AND NGAY BETWEEN @FromDate AND @ToDate
)
AS THANHTOANTRONGKY2
FROM DKHACHHANG
WHERE STATUS = 30 AND (CAST(@DNHOMKHACHID AS VARCHAR(36)) = '' OR DNHOMKHACHHANGID = @DNHOMKHACHID)
)
A
WHERE 
MUADAUKY - THANHTOANDAUKY <> 0 OR
MUATRONGKY <> 0 OR
THANHTOANTRONGKY1 + THANHTOANTRONGKY2 <> 0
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
    public class BaoCaoCongNoKhachHang : INo1Report
    {
        public override bool OnLinkRequest(string cellText, SourceGrid.GridRow r)
        {
            return cellText == "[Table0.TENKHACH]";
        }

        public override void OnLinkClicked(string cellText, SourceGrid.Cells.Cell cell)
        {            
            //mở báo cáo tương ứng
            if (cellText == "[Table0.TENKHACH]")
            {
                Dictionary<string, object> dicParams = new Dictionary<string, object>();
                dicParams.Add("@FromDate", lstControls["@FromDate"].EditValue);
                dicParams.Add("@ToDate", lstControls["@ToDate"].EditValue);
                dicParams.Add("@DKHACHHANGID", cell.Row.Row["ID"]);
                Config.ShowReport("Đối chiếu công nợ", Reports.DoiChieuCongNoKhachHang, dicParams);
            }
        }
    }
}
```

### servercode.cs

```csharp
using System;
using System.Drawing;
using System.Data;
using System.Text;
using System.Windows.Forms;
using FirebirdSql.Data.FirebirdClient;
using System.ComponentModel;
using System.Collections.Generic;

namespace No1Run
{
    public class BaoCaoCongNoKhachHang : IWebReport
    {
    }
}
```

## Nguồn: Báo cáo công nợ nhà cung cấp (theo kỳ) (mã `CN-NCC-KY`)
Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/BÁO CÁO CÔNG NỢ NHÀ CUNG CẤP__0fa7c207/`

### query.sql

```sql
SELECT
ID, TENKHACH, NHOMKHACH, MAKHACH, DIACHI, DIENTHOAI, EMAIL, 
MUADAUKY - THANHTOANDAUKY AS NODAU,
MUATRONGKY AS MUA,
THANHTOANTRONGKY1 + THANHTOANTRONGKY2 AS THANHTOAN,
MUADAUKY - THANHTOANDAUKY + MUATRONGKY - THANHTOANTRONGKY1 - THANHTOANTRONGKY2 AS NOCUOI
FROM
(
SELECT 
(SELECT NAME FROM DNHOMNHACUNGCAP WHERE ID = DNHOMNHACUNGCAPID) AS NHOMKHACH, 
DNHACUNGCAP.ID,
DNHACUNGCAP.MANHACUNGCAP AS MAKHACH, DNHACUNGCAP.NAME AS TENKHACH, 
DNHACUNGCAP.DIACHI, DNHACUNGCAP.DIENTHOAI, DNHACUNGCAP.EMAIL,
(
SELECT COALESCE(SUM(COALESCE(CASE WHEN LOAI = 2 THEN - TONGCONG ELSE TONGCONG END, 0) - COALESCE(CASE WHEN LOAI = 2 THEN - TIENTHANHTOAN ELSE TIENTHANHTOAN END, 0)), 0) FROM TDONHANG WHERE DNHACUNGCAPID = DNHACUNGCAP.ID
AND (LOAI = 1 OR LOAI = 2 OR LOAI = 98) AND NGAY < @FromDate
)
AS MUADAUKY,
(
SELECT COALESCE(SUM(COALESCE(CHI, 0)-COALESCE(THU, 0)), 0) FROM TTHUCHI WHERE DNHACUNGCAPID = DNHACUNGCAP.ID AND COALESCE(KHONGTHAYDOICONGNO, 0) = 0
AND NGAY < @FromDate
)
AS THANHTOANDAUKY,
(
SELECT COALESCE(SUM(COALESCE(CASE WHEN LOAI = 2 THEN - TONGCONG ELSE TONGCONG END, 0)), 0) FROM TDONHANG WHERE DNHACUNGCAPID = DNHACUNGCAP.ID
AND (LOAI = 1 OR LOAI = 2 OR LOAI = 98) AND NGAY BETWEEN @FromDate AND @TODATE
)
AS MUATRONGKY,
(
SELECT COALESCE(SUM(COALESCE(CASE WHEN LOAI = 2 THEN - TIENTHANHTOAN ELSE TIENTHANHTOAN END, 0)), 0) FROM TDONHANG WHERE DNHACUNGCAPID = DNHACUNGCAP.ID
AND (LOAI = 1 OR LOAI = 2 OR LOAI = 98) AND NGAY BETWEEN @FromDate AND @TODATE
)
AS THANHTOANTRONGKY1,
(
SELECT COALESCE(SUM(COALESCE(CHI, 0)-COALESCE(THU, 0)), 0) FROM TTHUCHI WHERE DNHACUNGCAPID = DNHACUNGCAP.ID AND COALESCE(KHONGTHAYDOICONGNO, 0) = 0
AND NGAY BETWEEN @FromDate AND @ToDate
)
AS THANHTOANTRONGKY2
FROM DNHACUNGCAP
WHERE STATUS = 30 AND (CAST(@DNHOMKHACHID AS VARCHAR(36)) = '' OR DNHOMNHACUNGCAPID = @DNHOMKHACHID)
)
A
WHERE 
MUADAUKY - THANHTOANDAUKY <> 0 OR
MUATRONGKY <> 0 OR
THANHTOANTRONGKY1 + THANHTOANTRONGKY2 <> 0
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
    public class BaoCaoCongNoNhaCungCap : INo1Report
    {
        public override bool OnLinkRequest(string cellText, SourceGrid.GridRow r)
        {
            return cellText == "[Table0.TENKHACH]";
        }

        public override void OnLinkClicked(string cellText, SourceGrid.Cells.Cell cell)
        {
            //mở báo cáo tương ứng
            if (cellText == "[Table0.TENKHACH]")
            {
                Dictionary<string, object> dicParams = new Dictionary<string, object>();
                dicParams.Add("@FromDate", lstControls["@FromDate"].EditValue);
                dicParams.Add("@ToDate", lstControls["@ToDate"].EditValue);
                dicParams.Add("@DNHACUNGCAPID", cell.Row.Row["ID"]);
                Config.ShowReport("Đối chiếu công nợ ncc", Reports.DoiChieuCongNoNhaCungCap, dicParams);
            }
        }
    }
}
```

## Nguồn: Đối chiếu công nợ khách hàng (mã `DC-KH`)
Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/ĐỐI CHIẾU CÔNG NỢ KHÁCH HÀNG__46022918/`

### query.sql

```sql
SELECT * FROM
(
    SELECT 0 AS LOAI, NGAY, TDONHANG.NAME AS SO, DMATHANG.CODE AS MAHANG, DMATHANG.NAME AS TENHANG, 
    (SELECT NAME FROM DDONVITINH WHERE ID = TDONHANGCHITIET.DDONVITINHID) AS DVT,
    TONGCONG, 
    TIENTHANHTOAN AS THANHTOAN, 
    THANHTIEN, COALESCE(SLXUATCHUAQUYDOI, 0) - COALESCE(SLNHAPCHUAQUYDOI, 0) AS SOLUONG, 
    TDONHANGCHITIET.DONGIA, 0 AS THU, 0 AS CHI, TDONHANGCHITIET.TILEGIAMGIA
    FROM TDONHANG INNER JOIN TDONHANGCHITIET ON TDONHANG.ID = TDONHANGCHITIET.TDONHANGID
    AND NGAY BETWEEN @FromDate AND @ToDate AND DKHACHHANGID = @DKHACHHANGID
    INNER JOIN DMATHANG ON TDONHANGCHITIET.DMATHANGID = DMATHANG.ID
    AND DATHANHTOAN = 30 AND COALESCE(XUATVATTU, 0) = 0
    UNION ALL
    SELECT 1, NGAY, NAME, '', DIENGIAI, '', 0, 0, 0, 0, 0, COALESCE(THU, 0) AS THU, COALESCE(CHI, 0) AS CHI, 0
    FROM TTHUCHI WHERE NGAY BETWEEN @FromDate AND @ToDate AND DKHACHHANGID = @DKHACHHANGID
    AND COALESCE(KHONGTHAYDOICONGNO, 0) = 0
)
A
ORDER BY LOAI, NGAY, SO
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
    public class DoiChieuCongNoKhachHang : INo1Report
    {
        public override void AfterGetData(Report rpt, DataSet ds)
        {
            DateTime TuNgay = ConvertTo.Date(lstControls["@FromDate"].EditValue);
            DateTime DenNgay = ConvertTo.Date(lstControls["@ToDate"].EditValue);

            string DKHACHHANGID = ConvertTo.String(lstControls["@DKHACHHANGID"].EditValue);
            DataTable dt = ds.Tables[0];

            string sql = @"SELECT COALESCE(SUM(TONGCONG - COALESCE(TIENTHANHTOAN, 0)), 0) FROM TDONHANG WHERE DKHACHHANGID = @DKHACHHANGID AND ((LOAI = 0 AND DATHANHTOAN = 30) OR LOAI <> 0) AND NGAY < @TUNGAY";
            FbCommand cmd = Config.Db.GetCommand(sql);

            cmd.Parameters.Add("@TUNGAY", FbDbType.TimeStamp).Value = TuNgay;
            cmd.Parameters.Add("@DENNGAY", FbDbType.TimeStamp).Value = DenNgay;

            cmd.Parameters.Add("@DKHACHHANGID", FbDbType.VarChar).Value = DKHACHHANGID;
            decimal Mua = Config.Db.GetFirstFieldDec(cmd);

            sql = "SELECT COALESCE(SUM(TONGCONG), 0) FROM TDONHANG WHERE ((LOAI = 0 AND DATHANHTOAN = 30)) AND DKHACHHANGID = @DKHACHHANGID AND NGAY BETWEEN @TUNGAY AND @DENNGAY";
            cmd.CommandText = sql;
            decimal PsMua = Config.Db.GetFirstFieldDec(cmd);

            sql = "SELECT COALESCE(SUM(COALESCE(THU, 0) - COALESCE(CHI, 0)), 0) FROM TTHUCHI WHERE DKHACHHANGID = @DKHACHHANGID AND NGAY < @TUNGAY AND COALESCE(KHONGTHAYDOICONGNO, 0) = 0";
            cmd.CommandText = sql;
            decimal Tra = Config.Db.GetFirstFieldDec(cmd);

            decimal NoDauKy = Mua - Tra;
            AddRow(dt, 2, "NỢ ĐẦU KỲ", NoDauKy);

            sql = "SELECT COALESCE(SUM((TONGCONG - COALESCE(TIENTHANHTOAN, 0))), 0) FROM TDONHANG WHERE ((LOAI = 0 AND DATHANHTOAN = 30) OR LOAI <> 0) AND DKHACHHANGID = @DKHACHHANGID AND NGAY <= @DENNGAY";
            cmd.CommandText = sql;
            Mua = Config.Db.GetFirstFieldDec(cmd);

            sql = @"SELECT COALESCE(SUM(COALESCE(THU, 0) - COALESCE(CHI, 0)), 0) FROM TTHUCHI WHERE DKHACHHANGID = @DKHACHHANGID AND NGAY <= @DENNGAY AND COALESCE(KHONGTHAYDOICONGNO, 0) = 0";
            cmd.CommandText = sql;
            Tra = Config.Db.GetFirstFieldDec(cmd);

            decimal NoCuoiKy = Mua - Tra;

            AddRow(dt, 2, "PHÁT SINH MUA TRONG KỲ", PsMua);
            AddRow(dt, 2, "THANH TOÁN TRONG KỲ", NoDauKy + PsMua - NoCuoiKy);
            AddRow(dt, 2, "NỢ CUỐI KỲ", NoCuoiKy);
        }

        private void AddRow(DataTable dt, int Loai, string DienGiai, decimal GiaTri)
        {
            DataRow r = dt.NewRow();
            r["LOAI"] = Loai;
            r["TENHANG"] = DienGiai;
            r["TONGCONG"] = GiaTri;
            dt.Rows.Add(r);
        }
    }
}
```

## Nguồn: Đối chiếu công nợ nhà cung cấp (mã `DC-NCC`)
Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/ĐỐI CHIẾU CÔNG NỢ NHÀ CUNG CẤP__0d555613/`

### query.sql

```sql
SELECT * FROM
(
    SELECT 0 AS LOAI, NGAY, TDONHANG.NAME AS SO, DMATHANG.CODE AS MAHANG, DMATHANG.NAME AS TENHANG, 
    (SELECT NAME FROM DDONVITINH WHERE ID = TDONHANGCHITIET.DDONVITINHID) AS DVT,
    CASE WHEN LOAI = 2 THEN - TONGCONG ELSE TONGCONG END AS TONGCONG, 
    CASE WHEN LOAI = 2 THEN - TIENTHANHTOAN ELSE TIENTHANHTOAN END AS THANHTOAN, 
    THANHTIEN, SLNHAPCHUAQUYDOI AS SOLUONG, 
    TDONHANGCHITIET.DONGIA, 0 AS THU, 0 AS CHI
    FROM TDONHANG INNER JOIN TDONHANGCHITIET ON TDONHANG.ID = TDONHANGCHITIET.TDONHANGID
    AND NGAY BETWEEN @FromDate AND @ToDate AND DNHACUNGCAPID = @DNHACUNGCAPID
    INNER JOIN DMATHANG ON TDONHANGCHITIET.DMATHANGID = DMATHANG.ID    
    UNION ALL
    SELECT 1, NGAY, NAME, '', DIENGIAI, '', 0, 0, 0, 0, 0, COALESCE(THU, 0) AS THU, COALESCE(CHI, 0) AS CHI
    FROM TTHUCHI WHERE NGAY BETWEEN @FromDate AND @ToDate AND DNHACUNGCAPID = @DNHACUNGCAPID
    AND COALESCE(KHONGTHAYDOICONGNO, 0) = 0
)
A
ORDER BY LOAI, NGAY, SO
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
    public class DoiChieuCongNoNhaCungCap : INo1Report
    {
        public override void AfterGetData(Report rpt, DataSet ds)
        {
            DateTime TuNgay = ConvertTo.Date(lstControls["@FromDate"].EditValue);
            DateTime DenNgay = ConvertTo.Date(lstControls["@ToDate"].EditValue);

            string DNHACUNGCAPID = ConvertTo.String(lstControls["@DNHACUNGCAPID"].EditValue);
            DataTable dt = ds.Tables[0];

            string sql = @"SELECT COALESCE(SUM(CASE WHEN LOAI = 2 THEN -1 ELSE 1 END * (TONGCONG - COALESCE(TIENTHANHTOAN, 0))), 0) FROM TDONHANG WHERE DNHACUNGCAPID = @DNHACUNGCAPID AND NGAY < @TUNGAY";
            FbCommand cmd = Config.Db.GetCommand(sql);

            cmd.Parameters.Add("@TUNGAY", FbDbType.TimeStamp).Value = TuNgay;
            cmd.Parameters.Add("@DENNGAY", FbDbType.TimeStamp).Value = DenNgay;

            cmd.Parameters.Add("@DNHACUNGCAPID", FbDbType.VarChar).Value = DNHACUNGCAPID;
            decimal Mua = Config.Db.GetFirstFieldDec(cmd);

            sql = "SELECT COALESCE(SUM(CASE WHEN LOAI = 2 THEN -1 ELSE 1 END * TONGCONG), 0) FROM TDONHANG WHERE DNHACUNGCAPID = @DNHACUNGCAPID AND NGAY BETWEEN @TUNGAY AND @DENNGAY";
            cmd.CommandText = sql;
            decimal PsMua = Config.Db.GetFirstFieldDec(cmd);

            sql = "SELECT COALESCE(SUM(COALESCE(CHI, 0) - COALESCE(THU, 0)), 0) FROM TTHUCHI WHERE DNHACUNGCAPID = @DNHACUNGCAPID AND NGAY < @TUNGAY AND COALESCE(KHONGTHAYDOICONGNO, 0) = 0";
            cmd.CommandText = sql;
            decimal Tra = Config.Db.GetFirstFieldDec(cmd);

            decimal NoDauKy = Mua - Tra;
            AddRow(dt, 2, "NỢ ĐẦU KỲ", NoDauKy);

            sql = "SELECT COALESCE(SUM(CASE WHEN LOAI = 2 THEN -1 ELSE 1 END * (TONGCONG - COALESCE(TIENTHANHTOAN, 0))), 0) FROM TDONHANG WHERE DNHACUNGCAPID = @DNHACUNGCAPID AND NGAY <= @DENNGAY";
            cmd.CommandText = sql;
            Mua = Config.Db.GetFirstFieldDec(cmd);

            sql = @"SELECT COALESCE(SUM(COALESCE(CHI, 0) - COALESCE(THU, 0)), 0) FROM TTHUCHI WHERE DNHACUNGCAPID = @DNHACUNGCAPID AND NGAY <= @DENNGAY AND COALESCE(KHONGTHAYDOICONGNO, 0) = 0";
            cmd.CommandText = sql;
            Tra = Config.Db.GetFirstFieldDec(cmd);

            decimal NoCuoiKy = Mua - Tra;

            AddRow(dt, 2, "PHÁT SINH MUA TRONG KỲ", PsMua);
            AddRow(dt, 2, "THANH TOÁN TRONG KỲ", NoDauKy + PsMua - NoCuoiKy);
            AddRow(dt, 2, "NỢ CUỐI KỲ", NoCuoiKy);
        }

        private void AddRow(DataTable dt, int Loai, string DienGiai, decimal GiaTri)
        {
            DataRow r = dt.NewRow();
            r["LOAI"] = Loai;
            r["TENHANG"] = DienGiai;
            r["TONGCONG"] = GiaTri;
            dt.Rows.Add(r);
        }
    }
}
```

## Nguồn: Tổng hợp công nợ khách hàng (mã `TH-KH`)
Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/TỔNG HỢP CÔNG NỢ KHÁCH HÀNG__2fec6d44/`

### query.sql

```sql
SELECT NHOMKHACH, MAKHACH, TENKHACH, DIACHI, DIENTHOAI, EMAIL, SUM(TONGNO) AS TONGNO FROM
(
SELECT (SELECT NAME FROM DNHOMKHACHHANG WHERE ID = DNHOMKHACHHANGID) AS NHOMKHACH, DKHACHHANG.MAKHACH, DKHACHHANG.NAME AS TENKHACH, DKHACHHANG.DIACHI, DKHACHHANG.DIENTHOAI, DKHACHHANG.EMAIL, COALESCE(TONGCONG, 0) - COALESCE(TIENTHANHTOAN, 0) AS TONGNO FROM TDONHANG INNER JOIN DKHACHHANG ON TDONHANG.DKHACHHANGID = DKHACHHANG.ID
WHERE DKHACHHANG.STATUS = 30 AND (LOAI = 0 OR LOAI = 99) AND DATHANHTOAN = 30 AND (CAST(@DNHOMKHACHID AS VARCHAR(36)) = '' OR DNHOMKHACHHANGID = @DNHOMKHACHID)
UNION ALL
SELECT (SELECT NAME FROM DNHOMKHACHHANG WHERE ID = DNHOMKHACHHANGID) AS NHOMKHACH, MAKHACH, DKHACHHANG.NAME, DKHACHHANG.DIACHI, DKHACHHANG.DIENTHOAI, DKHACHHANG.EMAIL, COALESCE(CHI, 0)-COALESCE(THU, 0) FROM TTHUCHI INNER JOIN DKHACHHANG ON TTHUCHI.DKHACHHANGID = DKHACHHANG.ID
WHERE DKHACHHANG.STATUS = 30
AND COALESCE(KHONGTHAYDOICONGNO, 0) = 0
AND (CAST(@DNHOMKHACHID AS VARCHAR(36)) = '' OR DNHOMKHACHHANGID = @DNHOMKHACHID)
)
A GROUP BY NHOMKHACH, MAKHACH, TENKHACH, DIACHI, DIENTHOAI, EMAIL
HAVING SUM(TONGNO) <> 0
```

## Nguồn: Tổng hợp công nợ nhà cung cấp (CÓ SỬA BUG) (mã `TH-NCC`)
Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/TỔNG HỢP CÔNG NỢ NHÀ CUNG CẤP__14b4bc7d/`

### query.sql

```sql
SELECT NHOMKHACH, MANHACUNGCAP AS MAKHACH, TENKHACH, DIACHI, DIENTHOAI, EMAIL, SUM(TONGNO) AS TONGNO FROM
(
SELECT (SELECT NAME FROM DNHOMNHACUNGCAP WHERE ID = DNHOMNHACUNGCAPID) AS NHOMKHACH, DNHACUNGCAP.MANHACUNGCAP, DNHACUNGCAP.NAME AS TENKHACH, DNHACUNGCAP.DIACHI, DNHACUNGCAP.DIENTHOAI, DNHACUNGCAP.EMAIL,
COALESCE(CASE WHEN LOAI = 2 THEN - TONGCONG ELSE TONGCONG END, 0) - COALESCE(CASE WHEN LOAI = 2 THEN - TIENTHANHTOAN ELSE TIENTHANHTOAN END, 0) AS TONGNO FROM TDONHANG INNER JOIN DNHACUNGCAP ON TDONHANG.DNHACUNGCAPID = DNHACUNGCAP.ID
WHERE DNHACUNGCAP.STATUS = 30 AND (LOAI = 1 OR LOAI = 2 OR LOAI = 98) AND (CAST(@DNHOMNHACUNGCAPID AS VARCHAR(36)) = '' OR DNHOMNHACUNGCAPID = @DNHOMNHACUNGCAPID)
UNION ALL
SELECT (SELECT NAME FROM DNHOMNHACUNGCAP WHERE ID = DNHOMNHACUNGCAPID) AS NHOMKHACH, MANHACUNGCAP, DNHACUNGCAP.NAME, DNHACUNGCAP.DIACHI, DNHACUNGCAP.DIENTHOAI, DNHACUNGCAP.EMAIL, COALESCE(CHI, 0)- COALESCE(THU, 0) FROM TTHUCHI INNER JOIN DNHACUNGCAP ON TTHUCHI.DNHACUNGCAPID = DNHACUNGCAP.ID
WHERE DNHACUNGCAP.STATUS = 30
AND (CAST(@DNHOMNHACUNGCAPID AS VARCHAR(36)) = '' OR DNHOMNHACUNGCAPID = @DNHOMNHACUNGCAPID)
)
A GROUP BY NHOMKHACH, MANHACUNGCAP, TENKHACH, DIACHI, DIENTHOAI, EMAIL
HAVING SUM(TONGNO) <> 0
```

## Nguồn: Báo cáo tồn quỹ (mã `TONQUY`)
Thư mục gốc: `POS_TAP_SRC_EXPORT/SREPORT/BÁO CÁO TỒN QUỸ__4c7c3a16/`

### query.sql

```sql
SELECT A.*, 1 AS LOAI, CAST(0 AS DECIMAL(18, 2)) AS TON FROM
(
        SELECT NGAY, NAME AS SOPHIEU, DIENGIAI,
        TIMECREATED AS THOIGIAN, 
        (SELECT NAME FROM SUSER WHERE ID = TTHUCHI.USERCREATEDID) AS TAOBOI, 
        COALESCE(THU, 0) AS THU, COALESCE(CHI, 0) AS CHI
        FROM TTHUCHI WHERE NGAY BETWEEN @FromDate AND @ToDate
        AND (
            (CAST(@DLOAIQUYID AS VARCHAR(36)) = '') OR 
            (CAST(@DLOAIQUYID AS VARCHAR(36)) = '0' AND CHUYENKHOAN = 0) OR
            (CAST(@DLOAIQUYID AS VARCHAR(36)) = '2' AND 0 = 1) OR
            (CAST(@DLOAIQUYID AS VARCHAR(36)) = '1' AND CHUYENKHOAN = 30 AND (CAST(@DNGANHANGID AS VARCHAR(36)) = '' OR @DNGANHANGID = DTAIKHOANNGANHANGID))
        )
        UNION ALL
        SELECT NGAY, NAME, DIENGIAI, 
        TIMECREATED, 
        (SELECT NAME FROM SUSER WHERE ID = TDONHANG.USERCREATEDID) AS TAOBOI, 
        CASE WHEN (LOAI = 0 AND DATHANHTOAN = 30) THEN         
            CASE WHEN (CAST(@DLOAIQUYID AS VARCHAR(36)) = '') OR (CAST(@DLOAIQUYID AS VARCHAR(36)) = '0') THEN COALESCE(TIENMAT, 0) ELSE 0 END + 
            CASE WHEN (CAST(@DLOAIQUYID AS VARCHAR(36)) = '') OR (CAST(@DLOAIQUYID AS VARCHAR(36)) = '1') THEN COALESCE(CHUYENKHOAN, 0) ELSE 0 END + 
            CASE WHEN (CAST(@DLOAIQUYID AS VARCHAR(36)) = '') OR (CAST(@DLOAIQUYID AS VARCHAR(36)) = '2') THEN COALESCE(THE, 0) ELSE 0 END            
        WHEN (LOAI = 2 AND DNHACUNGCAPID <> '') THEN TIENTHANHTOAN ELSE 0 END,
        CASE WHEN LOAI = 1 THEN TIENTHANHTOAN ELSE 0 END
        FROM TDONHANG WHERE NGAY BETWEEN @FromDate AND @ToDate AND TIENTHANHTOAN<>0  
        AND (
            (CAST(@DLOAIQUYID AS VARCHAR(36)) = '') OR 
            (CAST(@DLOAIQUYID AS VARCHAR(36)) = '0' AND COALESCE(TIENMAT, 0) <> 0) OR
            (CAST(@DLOAIQUYID AS VARCHAR(36)) = '2' AND COALESCE(THE, 0) <> 0) OR
            (CAST(@DLOAIQUYID AS VARCHAR(36)) = '1' AND COALESCE(CHUYENKHOAN, 0) <> 0 AND (CAST(@DNGANHANGID AS VARCHAR(36)) = '' OR @DNGANHANGID = DTAIKHOANNGANHANGID))
        )
)
A
ORDER BY A.NGAY, A.THOIGIAN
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
    public class BaoCaoTonQuy : INo1Report
    {
        public override void AfterGetData(Report rpt, DataSet ds)
        {
            //lấy tồn quỹ ban đầu
            string sql = @"SELECT SUM(COALESCE(THU, 0) - COALESCE(CHI, 0))
                FROM TTHUCHI WHERE NGAY < @FromDate
                AND (
                (CAST(@DLOAIQUYID AS VARCHAR(36)) = '') OR 
                (CAST(@DLOAIQUYID AS VARCHAR(36)) = '0' AND CHUYENKHOAN = 0) OR
                (CAST(@DLOAIQUYID AS VARCHAR(36)) = '2' AND 0 = 1) OR
                (CAST(@DLOAIQUYID AS VARCHAR(36)) = '1' AND CHUYENKHOAN = 30 AND (CAST(@DNGANHANGID AS VARCHAR(36)) = '' OR @DNGANHANGID = DTAIKHOANNGANHANGID))
                )                
                ";
            FbCommand cmd = Config.Db.GetCommand(sql);
            cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = lstControls["@FromDate"].EditValue;
            cmd.Parameters.Add("@DLOAIQUYID", FbDbType.VarChar).Value = ConvertTo.String(lstControls["@DLOAIQUYID"].EditValue);
            cmd.Parameters.Add("@DNGANHANGID", FbDbType.VarChar).Value = ConvertTo.String(lstControls["@DNGANHANGID"].EditValue);            

            decimal valThuChiDauKy = Config.Db.GetFirstFieldDec(cmd);

            sql = @"SELECT SUM(CASE WHEN COALESCE(LOAI, 0) = 0 AND DATHANHTOAN = 30 THEN COALESCE(
                CASE WHEN CAST(@DLOAIQUYID AS VARCHAR(36)) = '' THEN TIENTHANHTOAN
                WHEN CAST(@DLOAIQUYID AS VARCHAR(36)) = '0' THEN TIENMAT
                WHEN CAST(@DLOAIQUYID AS VARCHAR(36)) = '2' THEN THE
                WHEN CAST(@DLOAIQUYID AS VARCHAR(36)) = '1' THEN CHUYENKHOAN
                ELSE 0 END
                , 0) WHEN LOAI = 1 OR (LOAI = 2 AND DNHACUNGCAPID <> '') THEN -COALESCE(TIENTHANHTOAN , 0) ELSE 0 END)
                FROM TDONHANG WHERE NGAY < @FromDate AND ((COALESCE(LOAI, 0) = 0 AND DATHANHTOAN = 30) OR LOAI <> 0)  AND COALESCE(TIENTHANHTOAN, 0)<>0  
                AND (
                (CAST(@DLOAIQUYID AS VARCHAR(36)) = '') OR 
                (CAST(@DLOAIQUYID AS VARCHAR(36)) = '0' AND TIENMAT <> 0) OR
                (CAST(@DLOAIQUYID AS VARCHAR(36)) = '2' AND THE <> 0) OR
                (CAST(@DLOAIQUYID AS VARCHAR(36)) = '1' AND (CAST(@DNGANHANGID AS VARCHAR(36)) = '' OR @DNGANHANGID = DTAIKHOANNGANHANGID))
                )                
                ";

            cmd.CommandText = sql;
            decimal valMuaBanDauKy = Config.Db.GetFirstFieldDec(cmd);

            decimal tonDauKy = valThuChiDauKy + valMuaBanDauKy;
            DataTable dt = ds.Tables[0];
            DataRow r = dt.NewRow();

            r["LOAI"] = 0;
            r["DIENGIAI"] = "TỒN ĐẦU KỲ";
            r["TON"] = tonDauKy;

            foreach (DataRow row in dt.Rows)
            {
                tonDauKy = tonDauKy + ConvertTo.Decimal(row["THU"]) - ConvertTo.Decimal(row["CHI"]);
                row["TON"] = tonDauKy;
            }

            dt.Rows.InsertAt(r, 0);
        }
    }
}
```
