# Spec: Menu Báo cáo y hệt app gốc

- Trạng thái: **ĐÃ DUYỆT 30/11/2026** (Chiến: "duyệt" theo mọi đề xuất trong `cau-hoi.md`: sửa bug tiền; Q3-Q6 giữ y hệt; Q8-Q10 theo đề xuất). Còn các việc CHỜ (thử app gốc) trước khi giao B5-B7. Chưa commit, chưa giao agy.
- Ngày: 2026-11-30. Base: `origin/main` @ `72517a9`.
- Yêu cầu: Chiến, "phần báo cáo nữa, làm lẹ cho tôi (y hệt app gốc)".
- Loại: **nặng** (tiền, giá vốn, công nợ, quỹ).
- Phiên viết: chỉ đọc file và `isql` trên bản chép `DATA.fdb` trong thư mục tạm. **Chưa mở app gốc, chưa build, chưa chạy selftest** (có phiên khác đang chạy selftest). Mọi chỗ cần bấm app gốc ghi là "CHỜ" ở cuối từng file.

## Các file

| File | Nội dung |
|---|---|
| [`doi-chieu.md`](doi-chieu.md) | Bảng đối chiếu menu hiện tại với cây `SREPORT` thật: 108 báo cáo, mục nào đã có, nguồn, tham số lọc |
| [`nghiep-vu.md`](nghiep-vu.md) | Công thức tiền/giá vốn/công nợ/quỹ đã đọc từ nguồn (file:dòng), bug của mã và mẫu gốc |
| [`dot-giao.md`](dot-giao.md) | Kiến trúc tái dùng, chia đợt giao `agy`, tiêu chí nghiệm thu |
| [`khung-man-bao-cao-goc.md`](khung-man-bao-cao-goc.md) | Khảo sát 07/12: tab "Báo cáo" của app gốc (Tất cả/Thường dùng/Tìm kiếm, tham số, mốc ngày, tab kết quả) và chỗ lệch với bản mới |
| [`moc-ngay.md`](moc-ngay.md) | Spec 07/12 (đã duyệt): menu chọn ngày đầy đủ như app gốc, mục "Tất cả", sửa "N ngày gần nhất" và tuần bắt đầu Chủ nhật |
| [`cau-hoi.md`](cau-hoi.md) | Câu hỏi cho Chiến (mỗi câu có ví dụ số và đề xuất), việc CHỜ bấm app gốc |

## Phát hiện chính (đã kiểm trên bản chép `POS TAP/Database/DATA.fdb`, 30/11)

1. **Menu hiện tại trong code (`MainMenuBuilder.cs:350-383`) là bản rút gọn, không phải menu thật.** Menu thật là **cây trong bảng `SREPORT`** (không nằm trong `SMENU`): 8 nhóm gốc, 11 nhóm con, **109 báo cáo lá** (108 `STATUS = 30` + 1 tắt "BÁO CÁO CHI TIẾT BÁN HÀNG THEO THU NGÂN"). Code đang liệt kê **49** mục (đều có thật trong DB, tên khớp) và thiếu: toàn bộ nhóm **Báo cáo kho hàng** (35 mục, gồm 6 nhóm con), 5 nhóm con của **Báo cáo bán hàng** (theo nhân viên phục vụ, khu vực, thu ngân, khách hàng, bán hàng khác: 23 mục), **Danh sách thẻ trả trước**.
2. **Trong 108 báo cáo bật:** 35 báo cáo có SQL viết tay (`SQLMODE = 30`; `query.sql` + `code.cs` trong `POS_TAP_SRC_EXPORT/SREPORT`) và **73 báo cáo tự sinh** (`SQLMODE = 0`, `SREPORT.SQL` rỗng; `SREPORTTEMPLATE.CONFIG` là XML cột; chỉ 1/118 mẫu tự sinh có `.frx`). 
3. **Trên `main` đã có 2/108**: "Chi tiết hoạt động trong ngày" (`DailyActivityView`, `ffc119b`) và "Báo cáo kết quả kinh doanh" (`BusinessResultView`, `c6c6c42`), cả hai có xem trước FastReport nhúng. Hai mục này trong menu Báo cáo vẫn đang mở tab trống: cần nối vào hai màn đó. Màn "Tồn quỹ" (`FundBalanceView`) **không** phải "Báo cáo tồn quỹ" (hai thứ khác nhau, xem `nghiep-vu.md` §3). Các màn Công nợ, Tồn kho là màn quản lý, không phải báo cáo.
4. **Nền in đã đủ để tái dùng**: `PrintTemplateRepository.LoadReportTemplate` (đọc `SREPORT.LASTTEMPLATEID` → `SREPORTTEMPLATE`), `EmbeddedReportPreviewController`, `FastReportEngine`, `GridExcelExporter`, các `*ReportDataBuilder` làm mẫu. Không cần thêm thư viện.
5. **Quyền xem báo cáo có sẵn trong DB**: `SREPORTROLE` (196 dòng, `MODE = 30` là được xem): Kế toán 83, Quản lý 83, Thủ kho 19, Thu ngân 4, Phục vụ 0 báo cáo. App mới hiện chưa dùng bảng này.
6. **DB mẫu không có hóa đơn** (`TDONHANG` 0 dòng): đối chiếu số với app gốc bắt buộc seed dữ liệu thử vào bản chép (xem `docs/kinh-nghiem.md` §4).

## Ý tưởng làm (tóm tắt, chi tiết ở `dot-giao.md`)

- Menu Báo cáo dựng **từ cây `SREPORT`** lúc chạy (đúng tên, đúng thứ tự `SORTORDER`, chỉ `STATUS = 30`, lọc theo `SREPORTROLE`), thay mảng cố định. Ghi nhớ thứ tự 8 nhóm gốc phải kiểm với app gốc (DB có 4 nhóm cùng `SORTORDER` rỗng).
- **Một khung màn báo cáo chung** cho mọi mục: dải bộ lọc dựng từ `SREPORT.PARAMS` (35 báo cáo SQL) hoặc `SREPORT.FILTERCONFIG` (73 báo cáo tự sinh) + trình xem FastReport nhúng + In/Xuất Excel/PDF. Giống quyết định Chiến đã chốt cho KQKD và Chi tiết hoạt động ngày ([`in-xuat-excel/index.md`](../in-xuat-excel/index.md), Q9).
- **8 đợt giao `agy`** (B0 nền, B1–B7), nhóm báo cáo cùng họ làm chung; chi tiết và tiêu chí nghiệm thu ở `dot-giao.md`.
- Phân quyền giá vốn: người không có quyền `XemGiaNhap` không thấy giá nhập/vốn/lãi; dữ liệu cấm không được đưa vào `DataSet` (quy tắc N3 của `in-xuat-excel`).

## Không làm (đề xuất)

- Không sửa mẫu in, không trình thiết kế mẫu, không ghi vào `SREPORT*`.
- Không làm báo cáo đã tắt ("Báo cáo chi tiết bán hàng theo thu ngân", `STATUS = 0`).
- Tính tiền theo giờ, karaoke: theo quyết định "bỏ" đã chốt; cột/tiền giờ chỉ hiện khi cấu hình `CoTienGio` bật như các màn đã có.
