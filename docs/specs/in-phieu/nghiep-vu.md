# Mẫu và dữ liệu

## Đã kiểm (03/12, đọc `STEMPLATE` trên bản copy CSDL)
Mẫu gắn theo `STEMPLATE.SFORMID`, lấy mẫu `STATUS = 30` có `TEMPLATE`. Không mẫu nào có script.

| Phiếu | SFORM (8 ký tự đầu) | Mẫu |
|---|---|---|
| Thu | `6a447203` | 54 1 liên, 80 1 liên, A5 1 liên, A5 2 liên |
| Chi | `9f094553` | 54, 80, A5 1 liên, A5 2 liên |
| Nhập kho | `24399cd6` | 54 mm, 80mm, A4, A5 |
| Xuất kho | `1f13b546` | 54 mm, 80mm, A4, A5 |
| Chuyển kho | `cc92bb29` | A4 |
| Kiểm kê | `93d9d7d4` | A4 (A5 không có nội dung, bỏ qua) |

## Dữ liệu mẫu cần
- Chung: `CompanyName`, `CompanyAddress`, `CompanyPhone`, `CompanyEmail`, `In bởi`; hàm `ToVndWords` đã đăng ký như báo giá.
- Thu, chi: tham số theo cột phiếu: `NAME`, `NGAY` (DateTime), `THU` hoặc `CHI` (decimal), `TENDOITUONG`, `DIACHI`, `DIENGIAI`, `CHUNGTUGOC`. Từ điển có `DataSet` (`SOTIEN`, `SOPHIEU`, `GIATRIDONHANG`) nhưng không ô chữ nào đọc.
- Kho: `Table0` gồm `ID, NOTE, DMATHANGID, DMATHANG_NAME, DDONVITINH_NAME, DMATHANG_CODE, BAOHANH, TILEGIAMGIA, THANHTIEN, DONGIA, SLNHAP, SLXUAT, SLTHUCTE, SLHETHONG, DDONVITINHID, SLNHAPCHUAQUYDOI, SLXUATCHUAQUYDOI`.
- Tham số đầu phiếu kho: `NAME`, `NGAY`, `NOTE`, `DIENGIAI`, `TIENHANG`, `TILEGIAMGIA`, `TIENGIAMGIA`, `TILETHUE`, `TIENTHUE`, `TONGCONG`; tên kho và người (`DKHOHANG_NAME`, `DKHOHANG2_NAME`, `DNHANVIEN_NAME`, `DNHANVIEN2_NAME`, `DNHACUNGCAP_NAME/_DIACHI/_DIENTHOAI`).
- Kiểm kê: mẫu có `Total` `SUMSLHT`, `SUMSLTT`, tự cộng.
- Kho: `DKHOHANG2` là kho nhập (đã thấy trên bản in phiếu nhập: "Nhập vào kho: KHO BÁN HÀNG"); `DKHOHANG` là kho xuất (theo mẫu xuất, chưa in thử).

## Quy tắc (giữ N1–N6 của `../in-xuat-excel/nghiep-vu.md`)
- Chỉ in phiếu **đã lưu**; đọc lại từ CSDL, không tính lại tiền, không ghi CSDL.
- Số lượng in là số theo đơn vị đã chọn trên phiếu (`...CHUAQUYDOI`), không phải số đã quy đổi.
- Người không có quyền "Xem giá nhập": vẫn in được phiếu kho, nhưng đơn giá, thành tiền, tiền hàng, giảm giá, thuế, tổng và tiền bằng chữ để trống; giá không được đưa vào `DataSet` hay tham số (Q2).
- Tiền bằng chữ chỉ có một lần "đồng chẵn" (Q3, khác gốc); không sửa `STEMPLATE` trong CSDL, không đổi bản in báo giá, đặt hàng đang có.

## In thử trên app gốc (03/12, bản chép)
- Phiếu thu PT26/00001, 123.456: ngày chữ, tên khách, lý do (`DIENGIAI`), số tiền, tiền bằng chữ. Khớp trường đã liệt kê.
- Phiếu nhập PN26/00001, 13 × 12.500 = 162.500: Tiền hàng, Chiết khấu 0%, Thuế 0%, Tổng; "Người in", "In lúc". Chữ bằng tiền in "đồng chẵn đồng chẵn" (lỗi của mẫu cộng với hàm đọc số): giữ như gốc hay sửa, xem Q3.
- Thông tin công ty in "(TÊN CÔNG TY)" theo cấu hình của bản chép.
