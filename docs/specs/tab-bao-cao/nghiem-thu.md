# Nghiệm thu, kế hoạch, rủi ro

## Acceptance criteria

1. Thanh nút có "Báo cáo" giữa "Ghi chú" và "Thoát" với mọi tài khoản; hộp Tùy chỉnh không có mục này,
   bỏ hết nút rồi Lưu vẫn còn Ghi chú · Báo cáo · Thoát · Tùy chỉnh.
2. Bấm "Báo cáo": mở tab "Báo cáo", tab con Tất cả, chọn sẵn BÁO CÁO QUỸ, ô dưới có báo cáo đầu được chọn
   và khung tham số hiện tên + ô tham số của nó. Bấm lần nữa: không mở tab thứ hai.
3. Cây chỉ có thư mục; chọn một thư mục có thư mục con: ô dưới chỉ có báo cáo trực tiếp.
4. Thường dùng (admin, DB mẫu): đúng 9 báo cáo `THUONGDUNG = 30`.
5. Tìm kiếm: gõ "ton" ra cả báo cáo có TỔNG và TỒN; gõ "TON KHO" ra như "tồn kho"; gõ không tự nạp tham số,
   bấm dòng mới nạp.
6. Tài khoản bị giới hạn quyền: báo cáo không được phép không hiện ở cả 3 tab con; nhóm rỗng bị ẩn.
7. Một báo cáo tự sinh có giá trị ban đầu "Tháng này" trong `FILTERCONFIG`: khung tham số ra 01/mm – cuối tháng,
   ô lọc và ô mẫu giống dải lọc của màn kết quả.
8. Đổi Từ/Đến + một ô lọc + mẫu rồi Hiển thị: tab kết quả mở, dải lọc mang đúng các giá trị đó, số liệu đã tải.
9. Nháy đúp một báo cáo chưa mở: tab mở với tham số mặc định, đã tải.
10. Báo cáo đã có tab (mở từ menu): Hiển thị gán tham số mới và tải lại trong tab cũ, không thêm tab;
    nháy đúp chỉ chuyển sang tab cũ.
11. Báo cáo SQL (vd Báo cáo tồn quỹ): khung tham số có ô theo `PARAMS`; Hiển thị mở đúng tham số.
12. BÁO CÁO KẾT QUẢ KINH DOANH và CHI TIẾT HOẠT ĐỘNG TRONG NGÀY mở đúng màn riêng với tham số đã chọn.
13. Từ ngày > Đến ngày: báo lỗi, không mở tab.
14. Đổi bảng màu khi tab đang mở: tab đổi màu theo, không còn màu cứng.
15. 1366×768 ở 100% và 125%: không cuộn dọc cả tab, nút Hiển thị luôn thấy.
16. Build đạt, `Test-Rules.ps1` ĐẠT. Selftest mới (nếu Chiến đồng ý chạy): mục 1–13 không cần UI tay.

## Kế hoạch implement

1. **Dữ liệu**: `ReportMenuRepository` đọc thêm `THUONGDUNG` vào `ReportMenuNode.IsFavorite` (Domain).
2. **Dựng cây cho tab**: hàm trong Services/Shell lọc cây theo quyền (dùng lại logic của `ReportMenuTreeBuilder`),
   bỏ nhóm rỗng, trả danh sách thường dùng và danh sách lá phẳng. Hàm bỏ dấu dùng lại hàm sẵn có nếu đã có
   (tìm trước `RemoveDiacritics`/tương tự), không có thì thêm vào Services.
3. **Tách dải tham số dùng chung**: định nghĩa `IReportParameterHost` gồm
   `ReportParameterSnapshot CaptureParameters()` và `void ApplyParametersAndLoad(ReportParameterSnapshot)`;
   `AutoReportView`, `ReportSqlView`, `BusinessResultView`, `DailyActivityView` cài đặt. Khung tham số của tab
   Báo cáo tạo view của báo cáo ở **chế độ chỉ tham số** (ẩn nội dung kết quả, nút Hiển thị thay cho Tải dữ liệu)
   để không viết lại phần dựng ô lọc. Hai file `AutoReportView.cs` (418) và `ReportSqlView.cs` (484) gần 500 dòng:
   phần mới đặt trong file partial mới.
4. **`ReportBrowserView`** (UI/Reports/, chia partial: cây, thường dùng, tìm kiếm, khung tham số), mỗi file ≤ 500 dòng.
5. **Mở tab**: `MainForm` thêm hàm mở báo cáo theo `ReportId` + snapshot, dùng chung khóa tab với menu
   (`ScreenFactory.CreateView` + `OpenTab`), có tab rồi thì `ApplyParametersAndLoad`.
6. **Thanh nút**: `MainMenuBuilder.Toolbar.cs` thêm `"@report"` vào cụm cố định giữa `@note` và `@exit`;
   `ToolbarLayout` coi `tb.report` là cố định; `ScreenFactory`/`MainForm` mở `ReportBrowserView` cho `tb.report`.
7. Sửa `docs/specs/thanh-cong-cu.md` (T1, bố cục, nghiệm thu 1) và `bao-cao/khung-man-bao-cao-goc.md` §5 mục 1.
8. Selftest đề xuất (chạy khi Chiến đồng ý): cây/quyền/thường dùng/tìm không dấu, snapshot qua lại cho
   4 loại view, dùng lại tab.

## Rủi ro / câu hỏi mở

- R1. Chế độ "chỉ tham số" của view tạo thêm một bản view mỗi lần chọn báo cáo (nạp lookup, đọc FILTERCONFIG).
  Nếu chậm khi bấm nhanh qua nhiều báo cáo: nạp trễ ~200 ms sau lần chọn cuối.
- R2. `BusinessResultView`/`DailyActivityView` có bố cục lọc riêng; nếu tách chế độ chỉ tham số khó,
  phương án lùi: khung tham số chỉ có ô ngày cho hai báo cáo này (cần Chiến chốt nếu gặp).
- R3. Khóa tab hiện tại khi mở từ menu là `MenuNode.Id` của nút menu; cần xác nhận cùng một báo cáo mở từ
  menu, thanh nút tùy chỉnh và tab Báo cáo ra cùng khóa, nếu không sẽ có hai tab trùng.
- R4. Chữ hướng dẫn 4 bước: Claude viết, Chiến sửa khi duyệt nếu muốn.
