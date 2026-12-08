# Spec: Nút "Báo cáo" và tab Báo cáo (như app gốc)

- Trạng thái: **ĐÃ DUYỆT 08/12/2026**, đã làm (xem `docs/briefs/tab-bao-cao.md`)
- Base: `origin/main` @ `15acbcc`
- Loại: nhẹ về dữ liệu (chỉ đọc `SREPORT`, `SREPORTROLE`; không ghi DB, không đổi tiền/kho), vừa về UI.
- Nguồn khảo sát: [`../bao-cao/khung-man-bao-cao-goc.md`](../bao-cao/khung-man-bao-cao-goc.md) §1, §4, §5 mục 1.

## Bối cảnh

App gốc có nút "Báo cáo" cố định trên thanh nút, mở tab "Báo cáo" để duyệt và mở mọi báo cáo:
trái là 3 tab con Tất cả / Thường dùng / Tìm kiếm, phải là khung tham số của báo cáo đang chọn.
Bản mới đã bỏ nút này (T1 của [`../thanh-cong-cu.md`](../thanh-cong-cu.md), 03/12) và chỉ mở báo cáo
qua menu Báo cáo, mỗi báo cáo một tab (`AutoReportView`, `ReportSqlView`, `BusinessResultView`,
`DailyActivityView`).

## Quyết định của Chiến (08/12/2026)

| # | Quyết định |
|---|---|
| Q1 | Nút "Báo cáo" **cố định như gốc**, nằm giữa "Ghi chú" và "Thoát"; không bỏ được qua Tùy chỉnh. Đảo T1 của `thanh-cong-cu.md`. |
| Q2 | Khung phải **như gốc**: khung tham số đủ ô (ngày, lọc, mẫu) + nút **Hiển thị**; Hiển thị mở tab kết quả với đúng tham số đã chọn. |

## Mục tiêu

1. Có lại lối vào "Báo cáo" trên thanh nút như gốc.
2. Tab Báo cáo cho duyệt cây, xem nhanh báo cáo thường dùng, tìm theo tên không dấu.
3. Chọn tham số ngay trong tab Báo cáo rồi mở kết quả, không phải mở tab rồi mới chỉnh lọc.

## Phạm vi

Làm:
- Nút "Báo cáo" cố định trên thanh nút.
- Tab "Báo cáo": 3 tab con, khung tham số, khung hướng dẫn tĩnh.
- Mở báo cáo bằng Hiển thị hoặc nháy đúp; dùng lại tab đã mở.
- Sửa `thanh-cong-cu.md` (T1, bố cục, nghiệm thu 1) cho khớp Q1.

KHÔNG làm (giữ quyết định B0 và các spec trước):
- Thiết kế mẫu, Tùy chọn tham số báo cáo (Thiết lập bộ lọc), Xem dữ liệu thô: không có nút.
- Ô Lọc (F3), F12 xoay chế độ xem, 3 chế độ xem: không làm trong spec này.
- Không đổi màn kết quả hiện có (dải lọc, lưới, Xem trước/In/Excel giữ nguyên).
- Không đổi cây menu Báo cáo, không đổi phân quyền.
- Biểu tượng riêng từng báo cáo ở "Thường dùng": dùng chung một biểu tượng báo cáo.

## Các file

| File | Nội dung |
|---|---|
| [nghiep-vu.md](nghiep-vu.md) | Nguồn dữ liệu, quyền, quy tắc từng tab con, khung tham số, mở/dùng lại tab |
| [giao-dien.md](giao-dien.md) | Bố cục, nút trên thanh, theme, cảm ứng, DPI |
| [nghiem-thu.md](nghiem-thu.md) | Acceptance criteria, kế hoạch implement, rủi ro / câu hỏi mở |
