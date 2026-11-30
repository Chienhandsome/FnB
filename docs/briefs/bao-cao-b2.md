# Brief: Menu Báo cáo B2 (quản trị)

- Spec: [`docs/specs/bao-cao/b2-quan-tri.md`](../specs/bao-cao/b2-quan-tri.md).
- **Đã push `1983065` lên main** (agy 2 vòng + 1 lần nối tiếp do Bash bị từ chối; Claude không sửa code).
- Làm: 7 báo cáo vào khung `ReportSqlView` của B1: tổng hợp lãi gộp (giá vốn, giá nhập), chi tiết lãi theo hóa đơn (giá vốn, giá nhập), 20 mặt hàng bán chạy, phân tích tình hình bán hàng, bán hàng theo giờ. SQL nguyên văn gốc; chú thích trên màn về GIẢM GIÁ TỔNG BILL và nhóm cha/cháu (Q4, CHỜ-5); quyền "Xem giá nhập" (lãi gộp trả bảng rỗng và thông báo khi không có quyền); sửa nhỏ dùng chung `FastReportEngine` (tham số theo chỉ số cho PHÂN TÍCH, chỉ cộng thêm).
- Kiểm: build 0 lỗi; selftest mốc 1625 đạt, 1 lỗi → 1637 đạt, 0 lỗi (12 ca B2). Claude đọc SQL (so bản gốc), service (so `code.cs` gốc), quyền, view, chỗ sửa engine.
- Còn: bấm thử trên bản sao CSDL (Chiến); số lãi gộp trên màn mới chưa đo so với app gốc bằng giao diện (SQL nguyên văn nên khớp); chưa kiểm 125% DPI.
- Điều chưa kiểm: cột `ADD` của báo cáo theo giờ (tên cột Firebird sinh từ `EXTRACT + 1`) khớp mẫu in LASTTEMPLATEID đã được ca xem trước kiểm.
