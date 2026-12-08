# Nút Báo cáo + tab Báo cáo (08/12/2026)

Spec: `docs/specs/tab-bao-cao/` (Chiến duyệt 08/12). Base `15acbcc`. Chưa commit (giao patch).

## Đã làm
- Thanh nút: thêm lại "Báo cáo" cố định giữa Ghi chú và Thoát (`MainMenuBuilder.Toolbar.cs` `@report`,
  `ToolbarLayout.IsFixed`). Đã sửa T1/nghiệm thu của `thanh-cong-cu.md`.
- `ReportBrowserView` (thư mục `UI/ReportBrowser/`): Tất cả (cây chỉ thư mục + báo cáo trực tiếp), Thường dùng
  (`ReportMenuRepository.LoadFavoriteReportIds`, THUONGDUNG = 30), Tìm kiếm (`CatalogRepository.Fold`, bấm dòng mới nạp).
- Khung tham số = chính màn báo cáo dựng ở chế độ chỉ tham số (`IReportParameterView.ShowParametersOnly`),
  4 loại màn: AutoReportView, ReportSqlView, BusinessResultView, DailyActivityView (`*.Parameters.cs`).
  Ctor thêm `autoLoad`; `ReloadAll` bỏ qua khi chỉ tham số hoặc đang gán tham số.
- `ReportParameterSnapshot`: chụp/gán giá trị ô (DateBox, ComboBox theo chữ, ô chữ, CheckBox) theo thứ tự control;
  kiểm Từ > Đến trước khi mở.
- `MainForm.ReportBrowser.cs`: Hiển thị mở tab (khóa = ID báo cáo, trùng khóa với menu) rồi tải một lần;
  tab đã có thì gán tham số mới và tải lại; nháy đúp = `OpenTab` như menu.
- `ScreenFactory.CreateReportView(node, session, autoLoad)` tách từ `CreateView`.

## Đã kiểm
- Build MSBuild đạt, Test-Rules ĐẠT.
- Chạy tạm bằng reflection trên bản sao `Kazuko_FnB/Database/DATA.fdb`, admin, 1366×768 (không phải selftest):
  thanh nút đúng thứ tự; 108 báo cáo, 8 nhóm, 9 thường dùng; "ton" ra 49, "TON KHO" ra 2; Hiển thị mở tab và
  tải 1 lần; đổi ngày 01–30/11 Hiển thị lại: cùng tab, tải lần 2, dải lọc nhận đúng ngày; Từ > Đến bị chặn;
  nháy đúp mở tab mới; Tồn quỹ/KQKD/Chi tiết HĐ ngày ra đúng loại màn. Ảnh chụp: khung tham số, tab kết quả.

## Chưa kiểm
- Tài khoản bị giới hạn quyền (nghiệm thu 6), đổi bảng màu lúc tab đang mở (14), 125% DPI và màn hẹp ẩn
  khung hướng dẫn (15). Không viết selftest mới (chờ Chiến đồng ý).
- Chọn nhanh nhiều báo cáo liên tiếp: mỗi lần dựng một màn tham số, chưa đo độ trễ (rủi ro R1).
