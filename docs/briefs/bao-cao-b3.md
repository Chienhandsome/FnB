# Brief: Menu Báo cáo B3 (bán hàng SQL và biểu đồ)

- Spec: [`docs/specs/bao-cao/b3-ban-hang-bieu-do.md`](../specs/bao-cao/b3-ban-hang-bieu-do.md).
- **Đã push `69c72f9` lên main** (agy 1 vòng 1069 s; Claude tự sửa 1 lần).
- Làm: báo cáo bán hàng SQL chi tiết theo ngày/hóa đơn, theo loại đồ, theo tháng và 4 biểu đồ vào khung `ReportSqlView`; SQL nguyên văn gốc; ngày mặc định giữ như app gốc (Chiến chốt 01/12).
- Kiểm: build 0 lỗi; selftest 1637 → 1647 đạt, 0 lỗi.
- Còn: câu chữ Quy tắc 4 trong spec B3 chưa sửa theo quyết định "giữ ngày mặc định như app gốc"; bấm thử trên bản sao CSDL; so số với app gốc.
