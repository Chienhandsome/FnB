# Khảo sát: màn "Báo cáo" của app gốc (nút Báo cáo trên thanh nút)

- Ngày: 07/12/2026. Nguồn: bấm thử bản chép `fnb-agy-work\_tmp\pos-tap-goc` + đọc `SREPORT.FILTERCONFIG` trên bản sao trong thư mục tạm. DB gốc trong `POS TAP` cũng gần rỗng (1 bill chưa thanh toán 0đ; DEMO.FDB 4 hóa đơn 2019–2020) nên lượt 2 **chèn 8 hóa đơn thử vào bản chép** (ngày 06/11, 07/11, 08/11, 29/11 CN, 30/11, 01/12, 06/12 CN, 07/12; sao lưu trước ở `Database\DATA.truoc-seed-0712.fdb`).
- Đổi tạm "Giá trị ban đầu" của "Tổng hợp mặt hàng bán theo ngày" trên bản chép để đo, rồi trả lại nguyên nội dung blob cũ (app gốc khi Chấp nhận còn ghi lại `NAME` thành `NGAY` thay vì `TDONHANG.NGAY`).
- Màn này là **khung chung của engine No1Lib** (không có trong `POS_TAP_SRC_EXPORT`); nội dung từng báo cáo đã làm ở B0–B7.
- Bản mới hiện **không có màn này**: mở báo cáo từ menu Báo cáo (cây `SREPORT`), mỗi báo cáo một màn riêng (`AutoReportView`, `ReportSqlView`) gồm dải lọc, lưới, Xem trước/In/Excel.

## 1. Tab "Báo cáo" (bấm nút Báo cáo)

Mở một tab tài liệu "Báo cáo" cạnh "Sử dụng dịch vụ". Trái: 3 tab con; phải: khung tham số và khung hướng dẫn.

| Tab con | Hành vi đã thấy |
|---|---|
| **Tất cả** | Hai ô xếp dọc. Trên: cây thư mục (8 nhóm gốc, nhóm con lồng, chữ hoa). Dưới: các báo cáo **trực tiếp** của thư mục đang chọn. Chọn thư mục thì tự chọn báo cáo đầu và nạp tham số của nó. Mở tab lần đầu: chọn sẵn nhóm đầu (BÁO CÁO QUỸ). |
| **Thường dùng** | Danh sách phẳng 9 báo cáo có `SREPORT.THUONGDUNG = 30` (kèm biểu tượng riêng từng báo cáo). |
| **Tìm kiếm** | Ô "Tìm:" + chữ "(Click chuột để tải)" + lưới một cột "Tên báo cáo" (dòng xen màu). Lọc ngay khi gõ, **chứa chuỗi, không phân biệt dấu** ("ton" ra cả TỔNG lẫn TỒN). Bấm một dòng mới nạp tham số. |

Khung "Tham số báo cáo" (tên báo cáo in dưới tiêu đề):
- Báo cáo tự sinh (`SQLMODE = 0`): ô Ngày (Từ/Đến) trong khung riêng + các ô lọc theo `FILTERCONFIG` (thứ tự `SORTORDER`) + ô chọn mẫu có biểu tượng (vd "Mẫu 80 mm", "Mẫu A4", "Mẫu A4 đầy đủ"; dòng đầu rỗng) + nút **Hiển thị**.
- Báo cáo SQL: các ô theo `SREPORT.PARAMS` ("Từ ngày", "Đến ngày", lookup…) + ô mẫu + Hiển thị. Nút "Tùy chọn tham số báo cáo" bị mờ.
- Khung phải "Các bước xem báo cáo": 4 bước hướng dẫn tĩnh + câu "liên hệ với chúng tôi".

Thanh nút trên khung tham số:
- **Thiết kế mẫu**: báo cáo tự sinh mở hộp "MẪU IN" (Tên mẫu, Biểu tượng, Ghi chú, ô "Báo cáo tự động sinh theo mẫu", Mẫu cơ bản = Mẫu 80 / A4 nằm ngang / A4 thẳng đứng; lưới cột: Tiêu đề, Hiển thị, Nhóm 1, Tổng nhóm 1, Nhóm 2, Tổng nhóm 2, Tổng cộng, Căn lề, Định dạng…; xem trước Chi tiết/Nhóm 1/Nhóm 2; "Tiêu đề cột dạng cây", "Ghi dữ liệu", "Thoát"). Ghi vào `SREPORTTEMPLATE.CONFIG`.
- **Tùy chọn tham số báo cáo** (chỉ báo cáo tự sinh): hộp "THIẾT LẬP BỘ LỌC": trái "cột không sử dụng" (Trường (Bảng), lọc được), phải "cột đang sử dụng" kèm cột "Giá trị ban đầu"; Thêm >> / << Xóa / Chuyển lên / Chuyển xuống; Chấp nhận / Hủy. Ghi vào `FILTERCONFIG` (`<Data><NAME/><ID/><SORTORDER/><VALUE/>`). Giá trị ban đầu của ô ngày: (rỗng), Hôm nay, Tuần này, Tháng này, Năm nay, 7/15/30/45/90 ngày gần nhất, Tất cả.
- **Xem dữ liệu thô** (nút bật/tắt): hiện lưới dữ liệu chưa định dạng dưới khung tham số (vd Bán hàng theo ngày: Số phiếu, Ngày, Khách hàng, Tổng cộng, Phí vận chuyển, Tiền giảm giá, Tỉ lệ giảm giá, Tiền thuế, Tỉ lệ thuế, Tiền hàng, Kho xuất, Nhân viên bán…) và thêm nút **Xuất excel dữ liệu thô**.

## 2. Mũi tên xanh cạnh ô ngày (menu chọn nhanh)

Hôm nay, Hôm qua | Tuần này, Tuần trước | Tháng này, Tháng trước, Tháng ▸ (Tháng 1…12) | Quý này, Quý trước | Năm nay, Năm ngoái. Đã thử ngày 07/12/2026 (thứ Hai):

| Mục | Kết quả |
|---|---|
| Tuần trước | 29/11/2026 (CN) – 05/12/2026 (T7) |
| Tuần này | 06/12/2026 (CN) – 12/12/2026 (T7) |
| Quý trước | 01/07/2026 – 30/09/2026 |
| Hôm nay | 07/12/2026 – 07/12/2026 |

→ **Tuần của app gốc bắt đầu Chủ nhật.**

## 3. Mặc định ngày theo FILTERCONFIG (đã đối chiếu)

108 báo cáo bật chỉ dùng 3 giá trị: Tháng này (38), Hôm nay (14), 30 ngày gần nhất (4). Các giá trị khác đo bằng cách đổi tạm trên bản chép.

| `VALUE` | App gốc hiện (hôm nay 07/12/2026) |
|---|---|
| Tháng này | 01/12 – 31/12/2026 |
| Hôm nay | 07/12 – 07/12/2026 |
| 30 ngày gần nhất | **07/11 – 07/12/2026** (hôm nay − 30). Có dữ liệu: lấy hóa đơn 07/11, bỏ 06/11, tổng 181.872 |
| 7 ngày gần nhất | **30/11 – 07/12/2026** (hôm nay − 7) |
| Tuần này | **06/12 – 13/12/2026** (CN → CN tuần sau, 8 ngày; khác menu mũi tên 06/12–12/12) |
| Tất cả | hai ô ngày để trống `__/__/____`, không lọc ngày (ra đủ 8 hóa đơn, dòng "Ngày:" trên bản in để trống) |
| Báo cáo tồn quỹ (SQL, không có FILTERCONFIG) | 01/12 – 07/12/2026 (đầu tháng → hôm nay) |

## 4. Mở báo cáo

- **Hiển thị** hoặc **nháy đúp** báo cáo trong danh sách: mở **tab mới** mang tên báo cáo (nháy đúp dùng tham số mặc định). Mở lại báo cáo đang có tab thì **dùng lại tab đó**.
- Tab kết quả: dải lọc lặp lại tham số + "Tải dữ liệu (F5)"; thanh công cụ: nút vàng ẩn/hiện dải lọc, ô "Lọc (F3)", "Xem (Ctrl+Shift+P)", "In (Ctrl+P)", 3 chế độ xem (Chế độ chuẩn: trang có đầu công ty; Chế độ rộng: bỏ đầu trang; Chế độ đầy màn hình: bảng giãn hết bề ngang). Nội dung là bản xem FastReport nhúng.
- **F12**: xoay vòng chuẩn → rộng → đầy màn hình → chuẩn.
- **Lọc (F3)**: lọc dòng ngay khi gõ, tổng cộng tính lại theo dòng còn lại. So khớp một phần trên **giá trị thô** của mọi cột, không phải chữ in ra: số không có dấu phẩy ("5,0" ra 0 dòng; "15" ra 15.000 và 15.468), ngày dạng tháng/ngày/năm ("30/11" ra 0 dòng, "11/30" ra đúng ngày 30/11; "6" ra mọi dòng vì khớp "2026").
- **Xem (Ctrl+Shift+P)**: mở cửa sổ xem trước FastReport riêng, phóng to, tiêu đề "In danh sách": Print, Open, Save ▾ (Prepared report, PDF, RTF, HTML, XML Excel, Excel 2007, PowerPoint 2007, OpenOffice Calc, CSV, Text/Matrix printer, Image), Email, Find, thu phóng, chuyển trang, Close. Trang in có đường kẻ cam dưới đầu công ty.
- **Xem dữ liệu thô** khi có số: lưới có số thứ tự dòng, nhiều cột hơn bản in (Tổng hợp bán hàng theo ngày: Ngày, Tổng cộng, Tiền thuế, Tiền hàng, Tiền giờ, Phí dịch vụ, Tiền giảm giá tổng), số có dấu phẩy nghìn.
- **Thiết kế mẫu của báo cáo SQL** (thử Báo cáo tồn quỹ): mở tab "Thiết kế báo cáo" chứa trình thiết kế FastReport nhúng (band, Data/Report Tree/Properties, tab Code), thanh riêng: tên mẫu, Bảng biểu ▾, Format ▾, n0, n2, dd/MM/yyyy, Sinh total, Preview, "Cập nhật vào cơ sở dữ liệu". Đóng tab không hỏi lưu.

## 5. Lệch với bản mới (chờ Chiến quyết)

1. ~~Bản mới không có tab Báo cáo, không có nút "Báo cáo".~~ Đã làm 08/12: [`../tab-bao-cao/`](../tab-bao-cao/index.md).
2. **"N ngày gần nhất"**: gốc = hôm nay − N (đo N = 7 và 30), bản mới `AutoReportDatePresets.ComputeRange` = hôm nay − (N−1). Mặc định "30 ngày" của 4 báo cáo tổng hợp bán hàng sẽ thiếu đúng một ngày đầu.
3. **"Tuần này"**: gốc bắt đầu Chủ nhật; giá trị ban đầu ra CN → CN tuần sau (8 ngày), menu mũi tên ra CN → T7. Bản mới Thứ Hai → Chủ nhật. Không báo cáo nào đang dùng "Tuần này" làm mặc định.
4. Bản mới thiếu mục "Tất cả" trong giá trị ban đầu, và thiếu menu nhanh Hôm qua / Tuần trước / Tháng trước / Tháng 1–12 / Quý / Năm ngoái.
5. Bản mới hiện kết quả trên lưới, gốc hiện bản xem FastReport (lưới chỉ có ở "Xem dữ liệu thô").
6. Thiết kế mẫu và Thiết lập bộ lọc: spec B0 đã chốt **không làm** (không ghi `SREPORT*`).

7. Ô Lọc (F3) lọc trên chữ hiển thị hay giá trị thô: gốc dùng giá trị thô (khó dùng với ngày/số). Nếu làm, đề xuất lọc trên chữ hiển thị; cần Chiến chốt.

## Chưa kiểm

- Không bấm In / Print (chỉ xem trước). Chưa thử 15/45/90 ngày, Năm nay (đoán theo quy luật hôm nay − N).
- Hộp "Thiết lập bộ lọc" và "Mẫu in": bấm chuột vào Hủy/Thoát/Chấp nhận không có tác dụng (nút chỉ sáng lên); nhấn Space khi nút đang sáng thì chạy, nút X đóng hộp.
