# Spec B6: 28 báo cáo kho tự sinh (nhập, xuất khác, chuyển kho, kiểm kê, xuất bán)

- Trạng thái: **ĐÃ DUYỆT 02/12/2026** (Chiến: "ẩn cột tiền, duyệt B6, làm tiếp").
- Thuộc: [`index.md`](index.md) đợt B6 ([`dot-giao.md`](dot-giao.md)). Dựa trên máy báo cáo tự sinh của B5 ([`b5-ban-hang-tu-sinh.md`](b5-ban-hang-tu-sinh.md)). Base: sau khi B5 lên `main`.
- Loại: **nặng** (kho, giá nhập, giá vốn).
- Nguồn: cấu hình 28 báo cáo trong bản chép `DATA.FDB` (đọc 02/12). Chưa đối chiếu giao diện app gốc (app gốc chạy quyền Admin; Chiến chọn không đối chiếu).

## Quyết định

| # | Nội dung | Trạng thái |
|---|---|---|
| D1–D3 | Áp nguyên ba quyết định của B5 cho kho: gom theo ngày khi có cột Ngày trong báo cáo tổng hợp; chỉ phiếu `TDONHANG.STATUS = 30`; "đến ngày" lấy trọn ngày cuối (23:59:59). | **Chiến chốt 02/12** ("áp luôn 3 điểm đó cho kho") |
| D4 | Quyền "Xem giá nhập": người không có quyền thì các cột tiền (giá nhập, giá vốn, thành tiền, tổng cộng, tiền hàng, giảm giá, thuế, phí vận chuyển) của nhóm **Nhập hàng, Xuất khác, Chuyển kho, Xuất bán hàng** về 0 và ẩn khỏi lưới, bản in, Excel, sao chép (cách B4 Quy tắc 5); vẫn xem được số lượng. Kiểm kê không có cột tiền. | **Chiến chốt 02/12** ("ẩn cột tiền") |

## Phạm vi

28 mục lá trong "BÁO CÁO KHO HÀNG", tất cả `SQLMODE = 0`, mẫu tự sinh, không có `.frx`:

| Nhóm menu | Id (8 ký tự) | Loại phiếu (`TDONHANG.LOAI`) |
|---|---|---|
| Xuất bán hàng (3) | 2e7fc029 theo ngày, 718fa999 theo đơn, 14273915 định lượng theo đơn | bill bán `LOAI = 0`, `DATHANHTOAN = 30` (điều kiện trong cấu hình) |
| Kiểm kê (4) | 17faf5c4, f10371be (danh sách phiếu), ea30a0cb, b155c9cc (tổng hợp mặt hàng) | 4 |
| Xuất khác (6) | 31880d2e, e2d3b083 (danh sách), d60b4698, efcf82c2 (tổng hợp), d578658d, 8231192b (mặt hàng) | 2 |
| Nhập hàng (9) | 6f05434d, 380d3976, 47018baf (danh sách), 2ca28b4f, 9386e7c0, 98aa8988 (tổng hợp), cfded01e, 40f739fa, e91fe369 (mặt hàng) | 1 |
| Chuyển kho (6) | 658e1891, c633486e, e6af21c3 (danh sách), f139fd9c, 281af06c, d7c873b9 (mặt hàng) | 3 |

Một số báo cáo không có `FILTERCONFIG` (17faf5c4, f10371be, b155c9cc, e2d3b083): không có ô lọc, chạy trên toàn bộ phiếu như gốc.

## Bổ sung cho máy tự sinh (B5) — bắt buộc để chạy được cấu hình kho

Cấu hình kho là dạng cũ, khác 24 báo cáo B5:

1. **Dòng không có `PARENTID`**: cột của bảng khác bảng gốc mà không có `PARENTID` thì **cha là dòng khóa ngoại gần nhất phía trên** trong MASTERVIEW có `REFTABLEID` trỏ tới bảng của cột đó. Ví dụ 658e1891: `TDONHANG.DKHOXUATID` → dòng sau `DKHOHANG.NAME` (kho xuất); `TDONHANG.DKHONHAPID` → dòng sau `DKHOHANG.NAME` (kho nhập). Hai lần nối cùng bảng ra hai alias (`DKHOHANG`, `DKHOHANG2`). Dòng có `PARENTID` (B5) giữ cách cũ.
2. **Dòng `COLID` rỗng** (dòng đầu, chỉ có `TABLEID`): là dấu bảng gốc; bảng gốc lấy theo `TABLEID` của dòng này; không vào SELECT.
3. **Tên cột trùng**: hai cột cùng tên kết quả (vd hai `DKHOHANG_NAME`, hai `DNHANVIEN_NAME`). CONFIG mẫu cũng ghi trùng `DATAFIELD` (`DKHOHANG_NAME` "Kho xuất" rồi `DKHOHANG_NAME` "Kho nhập"). Quy tắc: cột kết quả thứ n mang tên gốc X ứng với dòng CONFIG thứ n có `DATAFIELD = X` (theo thứ tự xuất hiện). Tên thật trong DataTable có thể thêm hậu tố, nhưng tiêu đề, thứ tự, nhóm, tổng phải theo đúng dòng CONFIG tương ứng. B5 không có trùng nên không đổi kết quả B5.
4. **Nhóm theo ngày trên lưới/bản in (D1)**: cột `NHOM1`/`NHOM2` là cột Ngày (TIMESTAMP) thì khóa nhóm là **phần ngày** (vd danh sách phiếu chuyển kho 658e1891 nhóm theo `NGAY`: các phiếu cùng ngày chung một nhóm), cột vẫn hiện giờ.
5. **Ô lọc cột chữ của bảng nối** (vd `DKHOHANG.NAME` ở 380d3976, `TDONHANG.NAME` số phiếu ở 6f05434d): ô chọn từ danh sách giá trị như B5; ô `TDONHANG.NAME` (số phiếu) là ô nhập chữ, lọc `= @P` khi có giá trị.
6. Selftest B5 phải vẫn đạt (không đổi SQL dựng của 24 báo cáo B5).

## Điều kiện riêng giữ y hệt cấu hình

- Xuất bán (2e7fc029, 718fa999): `(LOAI = 0 AND DATHANHTOAN = 30)`, mặt hàng `(DLOAIMATHANGID = '0' OR DLOAIMATHANGID = '2')`, `THANHTIEN` thay bằng `SLXUATCHUAQUYDOI * TDONHANGCHITIET.GIAVON`.
- Định lượng (14273915): như trên nhưng chỉ dòng `XUATVATTU = 30`, không tổng.
- Tổng hợp mặt hàng nhập (cfded01e, 40f739fa, e91fe369): cấu hình có `SUM(DONGIA)` (cộng đơn giá). **Giữ y hệt** như quy tắc "giữ y hệt" đã chốt, ghi chú trên màn "Đơn giá là tổng đơn giá các dòng" giống cách B2 ghi chú.
- Chuyển kho mặt hàng (f139fd9c, 281af06c, d7c873b9): số lượng lấy `SLNHAPCHUAQUYDOI` như cấu hình.

## Tiêu chí nghiệm thu (tên ca "B6-<số>")

Ca tự tạo dữ liệu trên bản chép, tự dọn (năm riêng, ví dụ 1960–1965): phiếu nhập (1), xuất khác (2), chuyển kho (3) giữa hai kho, kiểm kê (4), bill bán có dòng xuất vật tư; mỗi loại có phiếu `STATUS = 0`, hai phiếu cùng ngày khác giờ, phiếu 15:00 ngày cuối kỳ; nhà cung cấp, nhân viên nhập/xuất khác nhau.

- B6-1: 28 mục lá mở báo cáo tự sinh; mục B1–B5 như cũ.
- B6-2: dạng cấu hình cũ: chuyển kho ra đúng "Kho xuất" và "Kho nhập", "NV xuất" và "NV nhập" (không đổ cùng một giá trị); danh sách phiếu nhập ra đúng nhà cung cấp, kho nhập, NV nhập.
- B6-3: mỗi nhóm chỉ đúng loại phiếu (`LOAI` 1/2/3/4, bill bán); phiếu `STATUS = 0` không có (D2).
- B6-4: D1: báo cáo tổng hợp theo ngày gom hai phiếu cùng ngày thành 1 dòng; danh sách phiếu nhóm theo ngày trên lưới; D3: phiếu 15:00 ngày cuối có.
- B6-5: điều kiện riêng ở mục trên (xuất bán, định lượng, `SUM(DONGIA)`, `SLNHAPCHUAQUYDOI`) ra đúng số tính tay.
- B6-6: ô lọc: kho nhập/xuất, NV nhập/xuất, nhà cung cấp, nhóm hàng, mặt hàng, kho (chi tiết), tên kho, số phiếu; báo cáo không có FILTERCONFIG không có ô lọc và vẫn chạy.
- B6-7: D4: không có quyền thì cột tiền 0 và ẩn ở lưới, DataSet in, Excel, sao chép; có quyền thì đủ.
- B6-8: xem trước, in, Excel của cả 28 (ít nhất 1 trang, tổng in = tổng lưới).
- B6-9: selftest B5 vẫn đạt; không SQL trong View; tiền `decimal`; tham số hóa; file `.cs` ≤ 500 dòng; không ghi DB; selftest toàn bộ không thêm ca lỗi.

## Không làm

Không sửa cấu hình báo cáo trong DB, không đối chiếu giao diện app gốc, không làm B7.
