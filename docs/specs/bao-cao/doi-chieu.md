# Đối chiếu menu Báo cáo: code hiện tại, cây `SREPORT` thật, trạng thái trên `main`

Nguồn: `isql` đọc bản chép `POS TAP/Database/DATA.fdb` (30/11): `SREPORT` (cây, `PARENTID`, `SORTORDER`, `SQLMODE`, `STATUS`), `SREPORT.PARAMS` (35 báo cáo SQL), `SREPORT.FILTERCONFIG` (báo cáo tự sinh, có nơi để trống), `SREPORTTEMPLATE` (số mẫu, `AUTOGENREPORT`). Thư mục nguồn: `POS_TAP_SRC_EXPORT/SREPORT/<TÊN>__<8 ký tự đầu ID>/` (`query.sql`, `code.cs`).

Ký hiệu:
- **SQL** = báo cáo SQL viết tay (có thư mục nguồn); **TS** = tự sinh từ `SREPORTTEMPLATE.CONFIG` (không có SQL trong export, WHERE gốc chưa biết, xem `cau-hoi.md` CHỜ-1).
- **Menu** = có trong `MainMenuBuilder.cs:350-383` (mở tab trống). **Main** = đã có màn thật trên `main`.
- Lọc: "Từ-Đến" = khoảng ngày; "KH" khách hàng, "NV" nhân viên, "TN" thu ngân, "NCC" nhà cung cấp; ô lọc ngày của báo cáo TS có mặc định (ví dụ "30 ngày gần nhất", "Tháng này", "Hôm nay") nên màn mới phải cho chọn kiểu đó.
- Đợt: B0…B7, xem `dot-giao.md`.

Tổng: **108 báo cáo bật** (35 SQL + 73 TS) trong 8 nhóm gốc + 11 nhóm con. Menu code có 49, `main` có 2 (cả hai đã có xem trước FastReport nhúng nhưng mục menu Báo cáo chưa nối). Còn **106 báo cáo mới**.

Thứ tự 8 nhóm gốc trong code: Quỹ, Danh mục, Bán hàng, Đặt hàng, Công nợ, Quản trị, Biểu đồ. DB: 4 nhóm đầu (Bán hàng, Danh mục, Đặt hàng, Quỹ) cùng `SORTORDER` rỗng, sau đó Kho hàng (`ZZZb`), Công nợ (`ZZZc`), Quản trị (`ZZZd`), Biểu đồ (`ZZZe`). Đề xuất: giữ thứ tự code, chèn "Báo cáo kho hàng" giữa Đặt hàng và Công nợ; **CHỜ-2** xác nhận với app gốc.

## 1. Báo cáo quỹ (7)

| Mục | Loại | Id | Menu | Main | Lọc | Đợt |
|---|---|---|---|---|---|---|
| Danh sách phiếu thu theo ngày | TS (có SQL rỗng) | dca65e7d | có | chưa | `TTHUCHI.NGAY` (Tháng này), lý do thu chi, cửa hàng | B7 |
| Danh sách phiếu thu theo lý do thu chi | TS | c1efc60a | có | chưa | như trên | B7 |
| Danh sách phiếu chi theo ngày | TS | 434e4e68 | có | chưa | như trên | B7 |
| Danh sách phiếu chi theo lý do thu chi | TS | 083ee655 | có | chưa | như trên | B7 |
| Tổng hợp thu chi theo ngày | TS | 5321829a | có | chưa | `TTHUCHI.NGAY` (Tháng này), lý do, cửa hàng | B7 |
| Tổng hợp thu chi theo lý do | TS | 574b96ad | có | chưa | `NGAY` (30 ngày gần nhất), lý do, cửa hàng | B7 |
| Báo cáo tồn quỹ | SQL | 4c7c3a16 | có | chưa (màn Tồn quỹ là thứ khác) | Từ-Đến, loại quỹ (`DLOAIQUY`), tài khoản ngân hàng | B1 |

## 2. Báo cáo danh mục (11)

| Mục | Loại | Id | Menu | Main | Lọc | Đợt |
|---|---|---|---|---|---|---|
| Danh sách khách hàng theo nhóm | TS | e6ac0fcd | có | chưa | nhóm KH, NV | B7 |
| Danh sách khách hàng theo nhân viên | TS | 132958ee | có | chưa | nhóm KH, NV | B7 |
| Danh sách nhà cung cấp theo nhóm | TS | 6e3181cd | có | chưa | (không có cấu hình lọc) | B7 |
| Danh sách đợt khuyến mại | TS | 69f7261d | có | chưa | (không có) | B7 |
| Danh sách mặt hàng theo nhóm | TS | bb30b682 | có | chưa | nhóm hàng, loại hàng | B7 |
| Danh sách mặt hàng theo hãng sản xuất | TS | aa2a5d6b | có | chưa | nhóm hàng, hãng sản xuất | B7 |
| Khách hàng đến ngày sinh nhật | TS | 12d5ec21 | có | chưa | nhóm KH (khoảng ngày sinh: chưa biết) | B7 |
| Báo cáo cấu hình bàn khu vực | SQL | 5bdf118a | có | chưa | không tham số | B7 |
| Công thức định lượng | SQL | 84e983b5 | có | chưa | nhóm hàng | B7 |
| Báo cáo chi tiết phân quyền hệ thống | SQL | 8df4e25d | có | chưa | nhóm người dùng, người dùng, "hiển thị cả báo cáo" | B7 |
| Danh sách thẻ trả trước | TS | 76a32bd1 | **thiếu** | chưa | nhóm thẻ; cột "Số tiền còn" là cột tính (nạp − sử dụng) | B7 |

## 3. Báo cáo bán hàng (29, trong đó 1 tắt không tính)

Mục trực tiếp (6):

| Mục | Loại | Id | Menu | Main | Lọc | Đợt |
|---|---|---|---|---|---|---|
| Tổng hợp bán hàng theo ngày | TS | e618e79e | có | chưa | `NGAY` (30 ngày gần nhất), kho xuất, NV xuất, KH; 2 mẫu | B5 |
| Tổng hợp mặt hàng bán theo ngày | TS | fe3d424e | có | chưa | `NGAY` (Hôm nay), kho xuất, NV xuất; 2 mẫu | B5 |
| Báo cáo chi tiết bán hàng theo ngày | SQL | f5321aa7 | có | chưa | Từ-Đến | B3 |
| Tổng hợp doanh thu theo loại đồ | SQL | 5a167ba4 | có | chưa | Từ-Đến (không bắt buộc) | B3 |
| Tổng hợp doanh thu chưa thanh toán | TS | be2fae41 | có | chưa | (không có cấu hình lọc; điều kiện lọc gốc chưa biết) | B5 |
| Báo cáo bán hàng theo ngày | TS | d6cb9177 | có | chưa | `NGAY` (Tháng này), NV, KH, cửa hàng; 3 mẫu | B5 |

Theo nhân viên phục vụ (3, **thiếu hết trong menu code**): Tổng hợp bán theo nhân viên (c2d91a51), Tổng hợp mặt hàng bán theo nhân viên (dfc0b19b), Báo cáo bán hàng theo nhân viên (884275a8). TS, lọc `NGAY` + kho + NV xuất (báo cáo bán hàng thêm KH, thu ngân, cửa hàng). Đợt B5.

Theo khu vực (9, thiếu hết): Tổng hợp bán hàng theo khu vực (c16c5634), theo bàn phòng (78bea6a7), Danh sách hóa đơn theo khu vực (73df4d41), theo bàn (829f8cd4), Tổng hợp mặt hàng bán theo khu vực (6e6f752a), theo bàn (52f9eb05), Tổng hợp bán hàng theo nhóm hiển thị (e823e37d), Danh sách hóa đơn theo nhóm hiển thị (c92e213d), Tổng hợp mặt hàng theo nhóm hiển thị (0ce4bafd). TS, lọc `NGAY` (Hôm nay / Tháng này), khu vực (`DBAN.DKHUVUCID`), nhóm hiển thị (`DNHOMHIENTHI`, bảng 0 dòng trong DB mẫu), nhóm hàng. Đợt B5.

Theo thu ngân (3 bật + 1 tắt, thiếu hết): Tổng hợp bán theo thu ngân (2023666a), Báo cáo bán hàng theo thu ngân (7866832c), Tổng hợp mặt hàng bán theo thu ngân (1748f494); TS, lọc `NGAY` (Hôm nay), kho, NV xuất, thu ngân (`USERTHANHTOANID`). Đợt B5. "Báo cáo chi tiết bán hàng theo thu ngân" (1b44aa87): SQL, `STATUS = 0`, **bỏ**.

Theo khách hàng (3, thiếu hết): Tổng hợp mặt hàng bán theo khách hàng (28671197), Tổng hợp bán theo khách hàng (a2f952ff), Báo cáo bán hàng theo khách hàng (13ea9445). TS, lọc `NGAY`, KH, nhóm KH, kho, NV xuất, thu ngân. Đợt B5.

Bán hàng khác (5, thiếu hết):

| Mục | Loại | Id | Lọc | Đợt |
|---|---|---|---|---|
| Tổng hợp hoa hồng theo NVKD | TS | aa5ccc8d | `NGAY`, kho xuất, NV xuất; công thức tiền hoa hồng chưa biết (CHỜ-3) | B5 |
| Chi tiết bán hàng theo hóa đơn | SQL | dd8dbc0c | Từ-Đến | B3 |
| Báo cáo chi tiết hàng khuyến mại | TS | 07005fb8 | `NGAY`, thu ngân | B5 |
| Báo cáo tổng hợp giá trị bán theo tháng | SQL | b36b6d81 | Tháng, Năm | B3 |
| Báo cáo tổng hợp số lượng bán theo tháng | SQL | b1c4dfb1 | Tháng, Năm | B3 |

## 4. Báo cáo đặt hàng (6, đều TS, đều có trong menu, chưa có)

Danh sách đặt hàng theo ngày (e4b09d18; `TDATHANG.NGAY` Tháng này, KH, nhóm KH, NV), theo khách hàng (e877d080), Tổng hợp đặt hàng theo ngày (e19289ea), theo khách hàng (f1c65c5a), Tổng hợp mặt hàng đặt theo khách hàng (26b318fb; thêm nhóm hàng, mặt hàng), theo ngày (13a7e71b). Đợt B7. Nguồn là `TDATHANG` / `TDATHANGCHITIET` (không phải `TDONHANG`).

## 5. Báo cáo kho hàng (35, **toàn bộ thiếu trong menu code**)

Trực tiếp (4, SQL, đợt B4): Báo cáo hàng tồn kho (4b5b6d54; ngày, kho, nhóm hàng; 2 mẫu), Báo cáo tổng hợp xuất nhập tồn (cc7ff016; Từ-Đến, kho, nhóm; 2 mẫu), Báo cáo tổng hợp xuất nhập tồn chi tiết (dc1361e9; kho), Thẻ kho (e3689095; Từ-Đến, mặt hàng bắt buộc, kho).

Theo HSD (3, SQL, B4): Báo cáo hàng tồn kho có hạn dùng (04b53620), Báo cáo hàng đã hết hạn (bea7422c), Báo cáo theo hạn dùng (791e3b0d).

Nhóm con TS (đợt B6), lọc luôn có ngày và kho/NV/NCC tương ứng:
- **Xuất bán hàng** (3): Báo cáo xuất bán hàng theo ngày (2e7fc029), theo đơn (718fa999), Báo cáo xuất định lượng theo đơn (14273915). Thực chất là xuất vật tư theo đơn bán (`GIAVON`, `SLXUATCHUAQUYDOI`).
- **Kiểm kê** (4): danh sách phiếu kiểm kê theo ngày (17faf5c4), theo nhân viên (f10371be), tổng hợp mặt hàng phiếu kiểm kê theo ngày (ea30a0cb), theo nhân viên (b155c9cc).
- **Xuất khác** (6): danh sách phiếu xuất kho theo ngày (31880d2e), theo NV xuất (e2d3b083), tổng hợp xuất khác theo ngày (d60b4698), theo NV xuất (efcf82c2), tổng hợp mặt hàng xuất theo ngày (d578658d), theo NV xuất (8231192b).
- **Nhập hàng** (9): danh sách phiếu nhập kho theo ngày (6f05434d), theo NCC (380d3976), theo NV nhập (47018baf), tổng hợp nhập theo ngày (2ca28b4f), theo NCC (9386e7c0), theo NV nhập (98aa8988), tổng hợp mặt hàng phiếu nhập theo NCC (cfded01e), theo NV nhập (40f739fa), tổng hợp mặt hàng nhập kho theo ngày (e91fe369).
- **Chuyển kho** (6): danh sách phiếu chuyển kho theo ngày (658e1891), theo NV xuất (c633486e), theo NV nhập (e6af21c3), tổng hợp mặt hàng chuyển kho theo ngày (f139fd9c), theo NV chuyển (281af06c), theo NV nhận (d7c873b9).

## 6. Báo cáo công nợ (6, SQL, đều có trong menu, chưa có, đợt B1)

| Mục | Id | Lọc |
|---|---|---|
| Đối chiếu công nợ nhà cung cấp | 0d555613 | Từ-Đến, NCC (bắt buộc) |
| Báo cáo công nợ nhà cung cấp | 0fa7c207 | Từ-Đến, nhóm NCC |
| Đối chiếu công nợ khách hàng | 46022918 | Từ-Đến, KH (bắt buộc) |
| Tổng hợp công nợ khách hàng | 2fec6d44 | nhóm khách |
| Tổng hợp công nợ nhà cung cấp | 14b4bc7d | nhóm NCC |
| Báo cáo công nợ khách hàng | 3277f782 | Từ-Đến, nhóm khách |

## 7. Báo cáo quản trị (10)

| Mục | Loại | Id | Main | Lọc | Đợt |
|---|---|---|---|---|---|
| Tổng hợp lãi gộp theo mặt hàng (giá vốn) | SQL | 3063bf7d | chưa | Từ-Đến, nhóm hàng | B2 |
| Tổng hợp lãi gộp theo mặt hàng (giá nhập) | SQL | 24236ec6 | chưa | như trên | B2 |
| Chi tiết lãi theo hóa đơn (giá nhập) | SQL | af533035 | chưa | Từ-Đến | B2 |
| Chi tiết lãi theo hóa đơn (giá vốn) | SQL | ae8442a0 | chưa | Từ-Đến | B2 |
| Báo cáo kết quả kinh doanh | SQL | 9c30f012 | **có** `BusinessResultView` | Từ-Đến, cửa hàng | B0 (nối) |
| Chi tiết hoạt động trong ngày | SQL | 5b986bf4 | **có** `DailyActivityView` | Từ-Đến, thu ngân, cửa hàng | B0 (nối) |
| Báo cáo 20 mặt hàng bán chạy nhất | SQL | dea509ea | chưa | Từ-Đến, nhóm hàng | B2 |
| Phân tích tình hình bán hàng | SQL | 43bddb35 | chưa | Từ-Đến | B2 |
| Báo cáo bán hàng theo giờ | SQL | 36309424 | chưa | Từ-Đến | B2 |
| Danh sách món xóa, giảm, trả lại | TS | cf342e23 | chưa (có sẵn màn Lưu vết hoạt động, nguồn `TLUUVET`) | `TLUUVET.NGAY` (Hôm nay), chức năng | B7 |

## 8. Báo cáo biểu đồ (4, SQL, đợt B3)

| Mục | Id | Lọc | Ghi chú |
|---|---|---|---|
| Biểu đồ doanh số theo nhóm | 5870b82b | Từ-Đến | |
| Biểu đồ doanh thu ngày trong tháng | 7c69ef99 | Năm | bug trục X, `nghiep-vu.md` §6 |
| Biểu đồ doanh thu tháng trong năm | 0dd3d9b7 | Năm | bug thiếu tháng 12 + nhãn đảo |
| Biểu đồ theo nhân viên kinh doanh | 12ef0b05 | Từ-Đến | |

## 9. Tóm tắt theo đợt

| Đợt | Nội dung | Số báo cáo mới |
|---|---|---|
| B0 | Nền: cây menu từ `SREPORT`, quyền, khung màn báo cáo chung, nối 2 màn đã có | 0 (nối 2) |
| B1 | Công nợ (6) + Báo cáo tồn quỹ (1) | 7 |
| B2 | Quản trị: lãi gộp (4), 20 mặt hàng, phân tích, theo giờ | 7 |
| B3 | Bán hàng SQL (5) + Biểu đồ (4) | 9 |
| B4 | Kho SQL: tồn kho, XNT, XNT chi tiết, thẻ kho, HSD (3) | 7 |
| B5 | Máy báo cáo tự sinh + nhóm Bán hàng tự sinh | 24 |
| B6 | Kho tự sinh (nhập, xuất, chuyển, kiểm kê, xuất bán) | 28 |
| B7 | Danh mục (8 TS + 3 SQL), Đặt hàng (6), Quỹ danh sách (6), món xóa/giảm/trả (1) | 24 |
| | Tổng mới | **106** |
