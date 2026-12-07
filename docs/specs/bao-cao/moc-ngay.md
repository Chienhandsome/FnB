# Spec: Mốc ngày báo cáo (menu chọn ngày đầy đủ, "Tất cả")

- Trạng thái: **ĐÃ DUYỆT** (Chiến bảo làm 07/12/2026: "làm luôn mục Tất cả và menu chọn ngày đầy đủ (giao agy làm)"; hành vi lấy đúng như app gốc đã đo, loại nhẹ theo workflow-agy §10.1: chỉ đổi khoảng ngày lọc, không ghi dữ liệu, không tính tiền).
- Ngày: 07/12/2026. Base: `origin/main` @ `29574ac`.
- Nguồn: bấm app gốc (bản chép, hôm nay 07/12/2026, thứ Hai) và `SREPORT.FILTERCONFIG`; chi tiết ở [`khung-man-bao-cao-goc.md`](khung-man-bao-cao-goc.md) §2–3.
- Thay cho patch `moc-ngay-bao-cao.patch` (chưa apply): phần "N ngày" và "Tuần" nằm trong spec này.

## 1. Phạm vi

- Báo cáo tự sinh: `AutoReportView` (ô lọc ngày dựng từ `FILTERCONFIG`).
- Báo cáo SQL: `ReportSqlView`, khi báo cáo có cả hai tham số ngày `@FromDate` và `@ToDate`.
- Tính khoảng ngày nằm ở `Kazuko_FnB.Services` (`AutoReportDatePresets` hoặc lớp mới cùng chỗ), không đặt trong View.
- Không đổi SQL lọc ngày: `AutoReportSqlBuilder` đã bỏ điều kiện khi ngày rỗng.

## 2. Giao diện (như app gốc)

- Bỏ ô chọn nhanh dạng ComboBox hiện có ở `AutoReportView`. Thay bằng **nút mũi tên ▼ nhỏ** đặt ngay sau hai ô ngày (Từ, Đến). Bấm nút mở menu (dùng `ThemedContextMenu`, màu theo theme). Chọn một mục thì điền hai ô ngày; người dùng vẫn sửa tay được hai ô.
- Menu báo cáo tự sinh, theo đúng thứ tự, có vạch ngăn giữa các nhóm:
  1. Từ trước ngày hôm nay
  2. Hôm nay, Hôm qua
  3. Tuần này, Tuần trước
  4. Tháng này, Tháng trước, Tháng ▸ (Tháng 1 … Tháng <tháng hiện tại − 1>)
  5. Quý này, Quý trước, Quý ▸ (Quý 1 … Quý 4)
  6. Năm nay, Năm ngoái
  7. Tất cả
- Menu báo cáo SQL (nút đặt sau ô "Đến ngày"): như trên nhưng **không có** "Từ trước ngày hôm nay", "Quý ▸" và "Tất cả" (app gốc như vậy; tham số SQL có thể bắt buộc nhập).
- Tháng hiện tại là tháng 1 thì không hiện mục "Tháng ▸" (danh sách rỗng).
- Không thêm mục 7/15/30/45/90 ngày vào menu (app gốc không có); các mốc này chỉ dùng làm giá trị mặc định (§4).

## 3. Cách tính (T = ngày máy chủ, `ServerDate`; tuần bắt đầu Chủ nhật)

| Mục | Từ | Đến | Đã đo ở gốc (T = 07/12/2026) |
|---|---|---|---|
| Từ trước ngày hôm nay | rỗng | T | rỗng – 07/12 |
| Hôm nay | T | T | 07/12 – 07/12 |
| Hôm qua | T−1 | T−1 | 06/12 – 06/12 |
| Tuần này | Chủ nhật của tuần chứa T | Chủ nhật + 6 (Thứ Bảy) | 06/12 – 12/12 |
| Tuần trước | Tuần này − 7 | Thứ Bảy liền trước | 29/11 – 05/12 |
| Tháng này | ngày 1 | ngày cuối tháng | 01/12 – 31/12 |
| Tháng trước | ngày 1 tháng trước | ngày cuối tháng trước | 01/11 – 30/11 |
| Tháng N | 01/N/năm của T | ngày cuối tháng N | Tháng 3: 01/03 – 31/03/2026 |
| Quý này | ngày đầu quý chứa T | ngày cuối quý | 01/10 – 31/12 |
| Quý trước | quý liền trước (qua năm nếu cần) | | 01/07 – 30/09 |
| Quý N | đầu quý N năm của T | cuối quý N | chưa đo (submenu không bấm được bằng công cụ), suy theo Quý này |
| Năm nay | 01/01 | 31/12 | đã có |
| Năm ngoái | 01/01 năm trước | 31/12 năm trước | 01/01/2025 – 31/12/2025 |
| Tất cả | rỗng | rỗng | rỗng – rỗng; ra đủ mọi hóa đơn |

## 4. Giá trị mặc định từ `FILTERCONFIG.VALUE`

| VALUE | Từ | Đến |
|---|---|---|
| Hôm nay, Tuần này, Tháng này, Năm nay | như §3 | |
| N ngày gần nhất (N = 7, 15, 30, 45, 90) | **T − N** (sửa từ T − (N−1)) | T |
| Tất cả (mới) | rỗng | rỗng |
| rỗng hoặc không nhận ra | Tháng này | |

Đã đo: 30 ngày → 07/11 – 07/12 (hóa đơn 07/11 có, 06/11 không); 7 ngày → 30/11 – 07/12; Tất cả → hai ô rỗng.

**Khác gốc có chủ đích:** ở gốc, "Tuần này" làm giá trị mặc định ra Chủ nhật → Chủ nhật tuần sau (06/12 – 13/12, 8 ngày), còn chọn từ menu ra Chủ nhật → Thứ Bảy. Bản mới dùng Chủ nhật → Thứ Bảy cho cả hai. Không báo cáo nào trong DB dùng "Tuần này" làm mặc định.

## 5. Tiêu chí nghiệm thu

- MN-1: Hàm tính khoảng ngày (Services) cho đúng mọi dòng bảng §3 với T = 07/12/2026, và thêm T = 15/01/2026 (Tháng trước = 01/12/2025 – 31/12/2025; Quý trước = 01/10/2025 – 31/12/2025; menu Tháng rỗng), T = 01/03/2026 (Chủ nhật: Tuần này = 01/03 – 07/03).
- MN-2: Giá trị mặc định §4: "30 ngày gần nhất" với T = 07/12/2026 ra 07/11 – 07/12; "Tất cả" ra hai ô rỗng; chuỗi rỗng ra Tháng này.
- MN-3: `AutoReportView`: có nút ▼, menu đủ mục đúng thứ tự §2; chọn "Tất cả" rồi tải thì truy vấn không có điều kiện ngày (đủ dữ liệu cả ngoài tháng này); chọn "Hôm qua" thì hai ô ra T−1.
- MN-4: `ReportSqlView` có `@FromDate` và `@ToDate`: có nút ▼, menu không có 3 mục loại trừ ở §2; chọn "Tháng trước" điền đúng hai tham số. Báo cáo SQL không có cặp này thì không có nút.
- MN-5: Không còn ComboBox chọn nhanh cũ; không màu cứng; file `.cs` mới ≤ 500 dòng (`AutoReportView.Filters.cs` 458 dòng, `ReportSqlView.cs` 482 dòng: phần mới tách file riêng).

## 6. Không làm

- Tab "Báo cáo" (Tất cả / Thường dùng / Tìm kiếm), ô Lọc F3, chế độ xem F12: để spec khác.
- Không sửa `FILTERCONFIG`, không trình "Thiết lập bộ lọc".
