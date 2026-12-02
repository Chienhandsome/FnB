# Spec B7: Danh mục, đặt hàng, quỹ, món xóa/giảm/trả (24 báo cáo)

- Trạng thái: **ĐÃ DUYỆT 02/12/2026** (Chiến: "Đồng ý cả hai" cho D2' và D5; D1, D3 theo hướng đã chốt).
- Thuộc: [`index.md`](index.md) đợt B7 ([`dot-giao.md`](dot-giao.md)). Dựa trên máy tự sinh B5 + bổ sung B6 ([`b5-ban-hang-tu-sinh.md`](b5-ban-hang-tu-sinh.md), [`b6-kho-tu-sinh.md`](b6-kho-tu-sinh.md)) và khung báo cáo SQL B1–B4. Base: `origin/main` sau `51c0aa1`.
- Loại: **nặng** (quỹ thu chi, tiền thẻ trả trước, đặt hàng).
- Nguồn: cấu hình trong bản chép `DATA.FDB` và SQL gốc (chép nguyên văn ở cuối). Chưa đối chiếu giao diện app gốc.

## Quyết định

| # | Nội dung | Trạng thái |
|---|---|---|
| D1, D3 | Như B5/B6: gom theo ngày khi báo cáo tổng hợp có cột Ngày (`TTHUCHI.NGAY`, `TDATHANG.NGAY`); "đến ngày" lấy trọn ngày cuối. | Chiến chốt 02/12 |
| D2' | Mở rộng D2: **bảng gốc và bảng chứng từ** (`TTHUCHI`, `TDATHANG`, `TDONHANG`) và **danh mục gốc** (`DKHACHHANG`, `DNHACUNGCAP`, `DMATHANG`, `DDOTKHUYENMAI`, `DTHETRATRUOC`) chỉ lấy `STATUS = 30` (bỏ bản ghi đã xóa/khóa). **Không áp** cho `TLUUVET` (nhật ký: ghi gì hiện nấy). | Chiến chốt 02/12 |
| D5 | "BÁO CÁO CẤU HÌNH BÀN KHU VỰC" (5bdf118a) chỉ in cấu hình **tính tiền giờ** (đơn giá/giờ, bảng giá giờ theo bàn/khu vực). Phạm vi đã chốt **bỏ tính giờ** ⇒ **không làm**, mục menu giữ "chưa làm". | Chiến chốt 02/12 |

## Phạm vi (24 mục, làm 23; 5bdf118a không làm theo D5)

| Nhóm | Id | Loại | Ghi chú |
|---|---|---|---|
| Quỹ (6) | dca65e7d, c1efc60a (phiếu thu theo ngày / lý do), 434e4e68, 083ee655 (phiếu chi), 5321829a (tổng hợp thu chi theo ngày), 574b96ad (theo lý do) | tự sinh, gốc `TTHUCHI` | `LOAI = 0` thu, `1` chi; lọc ngày, lý do thu chi, cửa hàng |
| Đặt hàng (6) | e4b09d18, e877d080 (danh sách), e19289ea, f1c65c5a (tổng hợp), 26b318fb, 13a7e71b (mặt hàng) | tự sinh, gốc `TDATHANG` / `TDATHANGCHITIET` | lọc ngày, KH, nhóm KH, NV phụ trách, nhóm hàng, mặt hàng |
| Danh mục tự sinh (8) | e6ac0fcd, 132958ee (khách hàng), 6e3181cd (NCC), 69f7261d (đợt KM), bb30b682, aa2a5d6b (mặt hàng), 12d5ec21 (sinh nhật hôm nay), 76a32bd1 (thẻ trả trước) | tự sinh | không có ô ngày |
| Danh mục SQL (3) | 84e983b5 Công thức định lượng, 8df4e25d Chi tiết phân quyền hệ thống, 5bdf118a Cấu hình bàn khu vực (D5) | SQL, khung B1–B4 | SQL nguyên văn ở cuối |
| Quản trị (1) | cf342e23 Danh sách món xóa, giảm, trả lại | tự sinh, gốc `TLUUVET` | lọc ngày (Hôm nay), chức năng |

## Bổ sung cho máy tự sinh

1. **Cột tự tính** (`CUSTOMFIELD = True`, `COLID` rỗng, có `ALIAS` và `REPLACE`): SELECT `(<REPLACE>) AS <ALIAS>`; CONFIG mẫu dùng `DATAFIELD = <ALIAS>`. Dùng ở 76a32bd1 cột "Số tiền còn" (`SOTIENCON` = tổng `TTHUCHI.THU` của thẻ − tổng `TDONHANG.THETRATRUOC` của thẻ, công thức nguyên văn cấu hình). Giữ y hệt công thức (không thêm lọc STATUS bên trong câu con).
2. **REPLACE dạng CASE / câu con** (cf342e23 `SODONHANG`, `BAN`): dùng nguyên văn như B5.
3. **Điều kiện ngày hiện tại** (12d5ec21): `CONDITION` có `CURRENT_DATE`, giữ nguyên văn: khách có ngày sinh (ngày + tháng) trùng hôm nay.
4. Mẫu `AUTOGENREPORT = 0` không có `.frx` (e6ac0fcd): xử lý như mẫu tự sinh.
5. D2': `<alias bảng>.STATUS = 30` cho các bảng liệt kê ở D2' khi là bảng gốc hoặc bảng chứng từ được nối (`TDATHANG` nối từ `TDATHANGCHITIET`). Không thêm cho bảng tra cứu chỉ lấy tên (nhóm, đơn vị tính…) để không làm mất dòng.

## Báo cáo SQL (khung B1–B4)

- 84e983b5 Công thức định lượng: tham số `@DNHOMMATHANGID` (Nhóm hàng, không bắt buộc). SQL nguyên văn.
- 8df4e25d Chi tiết phân quyền: tham số `@SGROUPUSERID` (nhóm người dùng), `@USERID` (người dùng), `@HienThiCaBaoCao` (ô đánh dấu "Hiển thị cả báo cáo", 30/0). Hậu xử lý theo `code.cs` gốc: cột `XEM`, `THEM`, `SUA`, `XOA` = "x" khi `MODE` có cờ tương ứng (`RoleModes` đã có trong `SecurityModels.cs`); `BIKHOA` = "x" khi `NOTE = 'View'` và không có Xem, hoặc khi không có cờ nào.
- 5bdf118a: không làm (D5).

## Tiêu chí nghiệm thu (tên ca "B7-<số>")

Ca tự tạo dữ liệu trên bản chép, tự dọn (năm riêng, ví dụ 1950–1955).

- B7-1: các mục lá B7 mở đúng màn (tự sinh hoặc SQL); 5bdf118a vẫn "chưa làm"; mục B1–B6 như cũ.
- B7-2: quỹ: phiếu thu chỉ `LOAI = 0`, phiếu chi chỉ `LOAI = 1`; tổng hợp theo ngày gom hai phiếu cùng ngày (D1), lấy phiếu 15:00 ngày cuối (D3); lọc lý do, cửa hàng.
- B7-3: đặt hàng: danh sách, tổng hợp, mặt hàng đúng số; lọc KH, nhóm KH, NV phụ trách, nhóm hàng, mặt hàng.
- B7-4: D2': phiếu thu chi, đơn đặt, khách hàng, mặt hàng `STATUS <> 30` không có; nhật ký `TLUUVET` không lọc STATUS.
- B7-5: thẻ trả trước: `SOTIENCON` = nạp − dùng đúng ví dụ (nạp 500.000 qua hai phiếu thu, dùng 120.000 qua hai bill → 380.000).
- B7-6: sinh nhật: chỉ khách có ngày + tháng sinh trùng hôm nay (khác năm vẫn ra).
- B7-7: món xóa/giảm/trả: chỉ `PHANLOAI` 5, 6, 16; cột loại ra "Xóa món"/"Giảm món"/"Trả lại"; số phiếu lấy từ `TDONHANG` hoặc `TDONHANGHUY`.
- B7-8: công thức định lượng và phân quyền đúng theo SQL/code.cs gốc (cờ Xem/Thêm/Sửa/Xóa, Bị khóa, ô "Hiển thị cả báo cáo").
- B7-9: xem trước/in/Excel cả các mục (mẫu tự sinh và mẫu `.frx` nếu có cho báo cáo SQL), ít nhất 1 trang.
- B7-10: selftest B5, B6 vẫn đạt; không SQL trong View; tiền `decimal`; tham số hóa; file `.cs` ≤ 500 dòng; không ghi DB; toàn bộ không thêm ca lỗi.

## Nguyên văn SQL và mã gốc (agy không được đọc `POS_TAP_SRC_EXPORT`)

### CÔNG THỨC ĐỊNH LƯỢNG (84e983b5) — query.sql

```sql
SELECT
(SELECT NAME FROM DNHOMMATHANG WHERE ID = DMATHANG.DNHOMMATHANGID) AS NHOM,
 DMATHANG.NAME AS MATHANG, B.NAME AS VATTU,
SOLUONG,
(SELECT NAME FROM DDONVITINH WHERE ID = DMATHANG.DDONVITINHID) AS DVT,
(SELECT NAME FROM DDONVITINH WHERE ID = B.DDONVITINHID) AS DVT_DINHLUONG
FROM DMATHANG INNER JOIN DDINHLUONG ON DMATHANG.ID = DDINHLUONG.DMATHANGID
INNER JOIN DMATHANG B ON B.ID = DDINHLUONG.DVATTUID
WHERE CAST(@DNHOMMATHANGID AS VARCHAR(36)) = '' OR DMATHANG.DNHOMMATHANGID = @DNHOMMATHANGID
```

### BÁO CÁO CHI TIẾT PHÂN QUYỀN HỆ THỐNG (8df4e25d) — query.sql

```sql
SELECT UPPER(SGROUPUSER.NAME) AS NHOM, MODE, UPPER(SFUNCTION.NAME) AS NAME, 'CHỨC NĂNG' AS PHANLOAI,
SFUNCTION.NOTE,
GROUPNAME
FROM SGROUPUSER INNER JOIN SGROUPROLE ON SGROUPUSER.ID = SGROUPROLE.SGROUPUSERID
INNER JOIN SFUNCTION ON SGROUPROLE.SFUNCTIONID = SFUNCTION.ID
WHERE SGROUPUSER.STATUS = 30 AND SFUNCTION.STATUS = 30 AND MODE <> 0
AND
(CAST(@USERID AS VARCHAR(255)) = '' OR SGROUPUSERID = (SELECT SGROUPUSERID FROM SUSER WHERE ID = @USERID)) AND
(CAST(@SGROUPUSERID AS VARCHAR(255)) = '' OR SGROUPUSERID = @SGROUPUSERID)
UNION ALL
SELECT UPPER(SGROUPUSER.NAME) AS NHOM, MODE, UPPER(SREPORT.NAME), 'BÁO CÁO', 'View',
(SELECT NAME FROM SREPORT B WHERE B.ID = SREPORT.PARENTID)
FROM SGROUPUSER INNER JOIN SREPORTROLE ON SREPORTROLE.SGROUPUSERID = SGROUPUSER.ID
INNER JOIN SREPORT ON SREPORT.ID = SREPORTROLE.SREPORTID
WHERE SGROUPUSER.STATUS = 30 AND SREPORTROLE.STATUS = 30 AND MODE <> 0
AND
(CAST(@USERID AS VARCHAR(255)) = '' OR SGROUPUSERID = (SELECT SGROUPUSERID FROM SUSER WHERE ID = @USERID)) AND
(CAST(@SGROUPUSERID AS VARCHAR(255)) = '' OR SGROUPUSERID = @SGROUPUSERID)
AND (@HienThiCaBaoCao = 30)
```

### code.cs (8df4e25d)

```csharp
DataTable dt = ds.Tables[0];
dt.Columns.Add("BIKHOA", typeof(string));
dt.Columns.Add("XEM", typeof(string));
dt.Columns.Add("THEM", typeof(string));
dt.Columns.Add("SUA", typeof(string));
dt.Columns.Add("XOA", typeof(string));
foreach (DataRow r in dt.Rows)
{
    bool MotQuyen = r["NOTE"].ToString() == "View";
    int mode = ConvertTo.Int(r["MODE"]);
    bool xem = DbUtils.CanDo(mode, RoleMode.ViewNew);
    bool them = DbUtils.CanDo(mode, RoleMode.AddNew);
    bool sua = DbUtils.CanDo(mode, RoleMode.EditNew);
    bool xoa = DbUtils.CanDo(mode, RoleMode.RemoveNew);
    r["XEM"] = xem ? "x" : "";
    r["THEM"] = them ? "x" : "";
    r["SUA"] = sua ? "x" : "";
    r["XOA"] = xoa ? "x" : "";
    bool khoa = MotQuyen ? !xem : (!(xem || them || sua || xoa));
    r["BIKHOA"] = khoa ? "x" : "";
}
```
