# Brief: Menu Báo cáo B5 (máy báo cáo tự sinh, 24 báo cáo bán hàng)

- Spec: [`docs/specs/bao-cao/b5-ban-hang-tu-sinh.md`](../specs/bao-cao/b5-ban-hang-tu-sinh.md).
- **Đã push `df5f5a9` lên main** (agy 1 vòng ~1466 s; Claude tự sửa 2 ca selftest).
- Làm: máy báo cáo tự sinh (`AutoReport*`: đọc MASTERVIEW/FILTERCONFIG/CONFIG mẫu + SCOLUMN/STABLEDESC lúc chạy, dựng SQL thuần, ô lọc tham số hóa, lưới/in/Excel theo CONFIG); nối 24 mục lá bán hàng tự sinh. Quyết định Chiến chốt 02/12: D1 gom theo ngày, D2 chỉ `STATUS = 30`, D3 trọn ngày cuối (cố ý khác app gốc).
- Bản in tự sinh: app gốc không có `.frx` cho các báo cáo này; app mới dựng FastReport bằng code theo CONFIG (cột, nhóm, tổng giống gốc, hình thức tự dựng). Chiến chọn giữ cách này 02/12.
- Kiểm: build 0 lỗi; selftest mốc 1656/0 → 1666/0 (10 ca B5). Claude sửa ca B5-6 (lọc nhóm khách phải dùng 28671197, cột THANHTIEN) và B5-7 (dòng KM nhận theo tên mặt hàng, báo cáo hiện tên DMATHANG chứ không phải TENHANG).
- Mốc selftest B5 cho thấy 3 ca lỗi lúc B4 (B1-1, B3-1, B4-1) là do Claude đóng nhầm cửa sổ, code B4 không lỗi.
- Còn: chưa đối chiếu số với app gốc bằng giao diện (app gốc chạy quyền Admin, Claude không bấm được); ca Payroll UI vẫn bật hộp thoại chặn selftest (đang dùng bộ canh đóng theo tiêu đề).
- Máy tự sinh cần bổ sung cho cấu hình dạng cũ (không PARENTID, tên cột trùng): làm ở B6.