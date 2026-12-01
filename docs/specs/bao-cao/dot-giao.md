# Kiến trúc tái dùng, chia đợt giao `agy`, tiêu chí nghiệm thu

Quy trình giao việc theo [`../../workflow-agy.md`](../../workflow-agy.md); nhắc agy các bẫy ở [`../../kinh-nghiem.md`](../../kinh-nghiem.md) (tên cột thật, Firebird -804 với `@param`, `public` giữa các project, mỗi file `.cs` ≤ 500 dòng, chỉ lọc menu mới).

## 1. Kiến trúc đề xuất (tái dùng, không thêm thư viện)

| Việc | Tái dùng | Việc mới |
|---|---|---|
| Menu Báo cáo | `MainMenuBuilder.BuildReportMenu`, `MenuNode`, `FunctionPermissions` | Đọc cây `SREPORT` (`STATUS = 30`, `PARENTID`, `SORTORDER`, `ITEMTYPE`) qua repository mới ở `Kazuko_FnB.Data`; thay mảng `ReportGroups` (`MainMenuBuilder.cs:350-383`). Lọc theo `SREPORTROLE` (`MODE = 30`) của nhóm người dùng; quản trị xem hết. |
| Mở tab | `ScreenFactory` (đã có chỗ cho `FundBalanceView`, `DailyActivityView`, `BusinessResultView`) | Mỗi mục `SREPORT.ID` → một màn. Hai ID đã có màn (`5b986bf4…`, `9c30f012…`) nối vào màn cũ; mục chưa làm trong đợt hiện tại mở tab báo "Báo cáo này chưa làm" (không tab trống). |
| Khung màn báo cáo | `EmbeddedReportPreviewController` (xem trước nhúng, chạy nền), mẫu `BusinessResultView`/`DailyActivityView` | `ReportScreenBase`: dải lọc dựng từ `PARAMS` (DATE, LOOKUP, INT, CHECKBOX; `MUSTINPUT`) hoặc `FILTERCONFIG`; nút **Xem**, **In**, **Xuất Excel**, **Xuất PDF**; ô chọn mẫu khi báo cáo có nhiều `SREPORTTEMPLATE` (mặc định `LASTTEMPLATEID`). Lookup dùng lại các repository danh mục sẵn có. |
| Dữ liệu cho mẫu | `*ReportDataBuilder` (dựng `DataSet "Data"`, `Table0..`, tham số `@FromDate`, `@ToDate`, `CompanyName`…) | Mỗi báo cáo SQL một repository + một builder (SQL tham số hóa, ở tầng Data; luật ở Services; View không có SQL). Số trên bản in = số trên màn (quy tắc N2 của `in-xuat-excel`). |
| Mẫu in | `PrintTemplateRepository.LoadReportTemplate`, `FastReportEngine`, `FastReportFunctions`, gỡ `Total` trùng tham số (N-quy tắc `in-xuat-excel/nghiep-vu.md`) | Không sửa mẫu. Chạy mẫu có `StartReportEvent` phải đọc chữ trên trang (bẫy % của KQKD). |
| Báo cáo tự sinh (73) | `GridExcelExporter` cho Excel | **Máy báo cáo tự sinh** (đợt B5): đọc `SREPORTTEMPLATE.CONFIG` (cột, nhóm 1-2, tổng nhóm, tổng cộng, định dạng, độ rộng, `VisibleByConfigID`), dựng truy vấn theo bảng nguồn + cột tra tên, lọc theo `FILTERCONFIG`; in bằng một mẫu FastReport dựng lúc chạy từ chính `CONFIG` (vì chỉ 1/118 có `.frx`). Mỗi báo cáo kèm một bảng khai báo trong code: bảng nguồn, điều kiện nền (`LOAI`, `DATHANHTOAN`, `STATUS`), tên cột tra. Điều kiện nền lấy từ thử app gốc (CHỜ-1) và ghi vào `nghiep-vu.md` trước khi giao đợt B5. |
| Biểu đồ (4) | FastReport có `MSChart` trong `.frx`; **đã kiểm 01/12**: `FastReport.DLL` 1.2.47 dựng được cả 4 mẫu biểu đồ (xem [`b3-ban-hang-bieu-do.md`](b3-ban-hang-bieu-do.md)) | Đầu đợt B3 thử dựng 4 mẫu biểu đồ bằng PowerShell 32-bit (cách ở `in-xuat-excel/nghiep-vu.md`); không dựng được thì hỏi Chiến, không tự đổi sang vẽ tay. |
| Quyền giá vốn | `XemGiaNhap` (`docs/pos-tap-nghiep-vu-bao-cao.md` §0), N3 | Báo cáo lãi gộp, XNT, tồn kho, KQKD: người không có quyền không nhận cột giá vốn/nhập/lãi trong `DataSet`, kể cả file Excel và tab nhúng. |

## 2. Các đợt

Mỗi đợt là một lần giao `agy`, một patch, build và selftest trên đúng base (theo `kazuko-patch`), một dòng `docs/hieu-qua.md`. Đề xuất thứ tự B0 → B7 (tiền trước); Chiến đổi được.

| Đợt | Phạm vi | Số mục | Phụ thuộc |
|---|---|---|---|
| **B0 Nền** | Cây menu từ `SREPORT`, quyền `SREPORTROLE`, `ReportScreenBase`, mục chưa làm báo rõ, nối KQKD và Chi tiết hoạt động | 2 nối | Chiến chốt Q8 (tên hiển thị) và Q9 (quyền), thứ tự nhóm (CHỜ-2) |
| **B1 Tiền: công nợ và quỹ** | 6 báo cáo công nợ (KH, NCC: theo kỳ, đối chiếu, tổng hợp) + Báo cáo tồn quỹ | 7 | B0; Q2 (B-NCC), Q3 (B-QUY2), CHỜ-4 |
| **B2 Quản trị** | 4 báo cáo lãi gộp, 20 mặt hàng bán chạy, Phân tích tình hình bán hàng, Bán hàng theo giờ | 7 | B0; Q4, Q5 |
| **B3 Bán hàng SQL + biểu đồ** | Chi tiết bán hàng theo ngày, theo hóa đơn, Doanh thu theo loại đồ, Giá trị/Số lượng bán theo tháng, 4 biểu đồ | 9 | B0; Q7 (bug biểu đồ, Total), thử FastReport biểu đồ |
| **B4 Kho SQL** | Hàng tồn kho, Tổng hợp XNT, XNT chi tiết, Thẻ kho, 3 báo cáo hạn dùng | 7 | B0; Q6 |
| **B5 Máy tự sinh + Bán hàng tự sinh** | Máy báo cáo tự sinh; 24 báo cáo bán hàng (theo ngày, nhân viên, khu vực/bàn/nhóm hiển thị, thu ngân, khách hàng, hoa hồng, hàng khuyến mại, chưa thanh toán) | 24 | B0; CHỜ-1, CHỜ-3 |
| **B6 Kho tự sinh** | 28 báo cáo nhập, xuất khác, chuyển kho, kiểm kê, xuất bán hàng (xuất vật tư) | 28 | B5 |
| **B7 Danh mục, đặt hàng, quỹ, món xóa** | 8 danh mục TS + 3 SQL (cấu hình bàn, công thức định lượng, phân quyền), 6 đặt hàng, 6 danh sách/tổng hợp thu chi, món xóa/giảm/trả | 24 | B5 |

Có thể giao B1–B4 song song sau B0 nếu chạm file khác nhau (mỗi đợt thêm file mới, chỉ B0 sửa menu/ScreenFactory; từng đợt chỉ thêm một dòng đăng ký vào bảng ID → màn).

## 3. Tiêu chí nghiệm thu chung (mọi đợt)

1. Seed một bộ dữ liệu thử vào **bản chép** `DATA.fdb` (không đụng file gốc; chèn thẳng `TDONHANG` + `TDONHANGCHITIET`, phiếu thu chi, phiếu nhập, khách/NCC có nợ, có giảm giá, trả đồ, đơn vị chẵn, hạn dùng). Cùng bộ dữ liệu cho app gốc và app mới.
2. Mỗi báo cáo trong đợt: chạy trên app gốc và app mới với **cùng tham số**, so từng dòng và dòng tổng; lệch là lỗi. Chụp ảnh cả hai. Báo cáo có bug đã chốt "y hệt" phải ra đúng số sai của gốc; đã chốt "sửa" phải ra số đúng và có ca selftest cho ca sai.
3. Chạy ca biên: kỳ trùng ngày đầu/cuối, `Đến ngày` là ngày cuối tháng, kỳ dài hơn 1 tháng, bill ngay mốc 23:59, kho/nhóm lọc rỗng và có giá trị, khách vãng lai, dữ liệu rỗng (báo "không có dữ liệu", không văng).
4. Xem trước nhúng, In (A4, theo mẫu chọn), Xuất Excel, Xuất PDF mở được; đổi theme, 125% DPI, ≤ 1366×768 không cuộn dọc ngoài lưới.
5. Quyền: người dùng không có `SREPORTROLE` của báo cáo không thấy mục; không có `XemGiaNhap` không thấy cột giá vốn/nhập/lãi (kể cả sao chép, Excel).
6. Selftest toàn bộ **0 lỗi** (theo `kinh-nghiem.md` §4), build 0 lỗi, không cảnh báo mới.
7. Báo cáo SQL: số liệu đọc lại đúng dòng nguồn đã ghi trong `nghiep-vu.md`; báo cáo tự sinh: cột, thứ tự, nhóm, tổng khớp `CONFIG` và khớp bản in của app gốc.

## 4. Rủi ro

- **Báo cáo tự sinh là 69% khối lượng nhưng WHERE gốc chưa biết.** Nếu không thử được app gốc cho từng họ báo cáo thì B5–B7 chỉ làm được "gần đúng". Đề xuất: sau khi Chiến duyệt, dành một buổi thử app gốc (CHỜ-1) cho đúng một báo cáo mỗi họ rồi mới giao B5.
- DB mẫu rỗng nên lỗi chỉ lộ khi seed; seed là một phần việc của mỗi đợt, không phải việc thêm.
- Mẫu `.frx` có script chạy lúc in (N6 của `in-xuat-excel`): giữ nguyên hành vi, không nạp mẫu từ file ngoài.
- Báo cáo kho (B6) liên quan Kiểm kê và Chuyển kho (`LOAI` 3, 4, 97…): đọc lại `docs/pos-tap-nghiep-vu-kho.md` trước khi giao.
