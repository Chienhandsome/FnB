# Nghiệp vụ: tab Báo cáo

Xem [index.md](index.md) cho phạm vi và quyết định.

## 1. Nguồn dữ liệu (chỉ đọc)

- Cây: `SREPORT` với `STATUS = 30`, dựng như menu Báo cáo hiện có (`ReportMenuRepository.LoadTree`):
  8 nhóm gốc theo thứ tự cố định, nhóm con/lá theo `SORTORDER`, tên giữ chữ hoa như DB.
- Thường dùng: các báo cáo lá có `SREPORT.THUONGDUNG = 30` (DB mẫu: 9 báo cáo), thứ tự như trong cây
  (duyệt cây theo chiều sâu). Đọc `THUONGDUNG` bằng một câu truy vấn riêng (`LoadFavoriteReportIds`); không đổi schema.
- Quyền: giống menu Báo cáo hiện có (`LoadAllowedReportIdsForUser`, `SREPORTROLE MODE = 30`;
  admin thấy hết). Báo cáo không có quyền **không hiện** ở cả 3 tab con.
  Nhóm không còn báo cáo nào thấy được (kể cả trong nhóm con) thì ẩn nhóm.
- Nạp khi mở tab Báo cáo (cây lấy từ menu Báo cáo dựng lúc đăng nhập; đổi quyền thì đăng nhập lại như menu).

## 2. Tab con "Tất cả"

Chiến duyệt phương án B (16/12/2026), thay cặp cây thư mục / danh sách:

- Một cây duy nhất: nhóm có mũi xổ và số báo cáo (cả nhóm con); báo cáo nằm ngay dưới nhóm, giữ thứ tự cây gốc.
- Bấm dòng nhóm chỉ xổ/thu, không đổi báo cáo đang chọn. Bấm báo cáo: nạp tham số. Nháy đúp hoặc Enter: mở.
- Lần đầu mở tab: xổ nhóm gốc đầu và chọn báo cáo đầu của nó.
- Cột trái (cả 3 tab con) hiện chữ thường thay IN HOA, tên nhóm bỏ chữ "Báo cáo" ở đầu, "HSD" viết đủ. Chỉ đổi cách hiện.

## 3. Tab con "Thường dùng"

- Danh sách phẳng các báo cáo ở §1. Bấm một dòng: nạp tham số.
- Không có báo cáo thường dùng nào thấy được: dòng chữ "Chưa có báo cáo thường dùng".

## 4. Tab con "Tìm kiếm"

- Ô "Tìm:" + lưới một cột "Tên báo cáo" (dòng xen màu), chỉ gồm báo cáo lá thấy được.
- Lọc ngay khi gõ: **chứa chuỗi, không phân biệt hoa thường và dấu** (đ = d); "ton" ra cả TỔNG và TỒN.
  Ô rỗng: hiện tất cả, xếp theo thứ tự cây.
- Bấm một dòng mới nạp tham số (gõ không tự nạp).

## 5. Khung tham số

- Tiêu đề "Tham số báo cáo", tên báo cáo đang chọn in ngay dưới.
- Các ô tham số **giống hệt dải lọc** của màn kết quả của báo cáo đó (dùng chung phần dựng, không viết lại):
  - Báo cáo tự sinh (`AutoReportView`): ô ngày Từ/Đến + menu mũi tên, ô lọc theo `FILTERCONFIG`
    (thứ tự `SORTORDER`), ô chọn mẫu. Giá trị ban đầu theo `FILTERCONFIG` như màn kết quả.
  - Báo cáo SQL (`ReportSqlView`): ô theo `SREPORT.PARAMS` + ô chọn mẫu.
  - Báo cáo màn riêng (`BusinessResultView`, `DailyActivityView`): ô ngày/lọc mà màn đó đang có.
  - Báo cáo chưa làm (`ReportNotImplementedView`): không có ô; nút Hiển thị vẫn mở tab báo "chưa làm".
- Nút **Hiển thị** dưới các ô.
- Không có quyền xem (trường hợp hiếm, vd quyền đổi sau khi nạp): khung báo "Không có quyền xem báo cáo này",
  Hiển thị khóa.
- Đổi sang báo cáo khác thì tham số đang nhập của báo cáo trước bị bỏ (như gốc).

## 6. Mở báo cáo

- **Hiển thị**: mở tab kết quả của báo cáo (tên tab = tên báo cáo, khóa tab giống khi mở từ menu, để menu
  và tab Báo cáo dùng chung một tab), gán **đúng tham số đang có trong khung** rồi tải dữ liệu ngay.
- **Nháy đúp** một báo cáo ở bất kỳ tab con nào: mở tab kết quả với **tham số mặc định** và tải ngay
  (không lấy tham số đang nhập).
- Báo cáo đã có tab: chuyển sang tab đó. Hiển thị thì gán tham số mới vào tab đó rồi tải lại;
  nháy đúp thì chỉ chuyển tab, không đổi tham số (việc nạp lại khi chuyển tab theo quy tắc chung của app).
- Từ ngày > Đến ngày: báo "Từ ngày không được lớn hơn Đến ngày.", không mở tab. Kiểm khác (thiếu tham số bắt buộc của
  báo cáo SQL, thiếu ngày): tab vẫn mở và báo như màn kết quả đang báo.
- Tab Báo cáo vẫn mở sau khi mở kết quả; tab kết quả đóng được độc lập.

## 7. Nút "Báo cáo" trên thanh nút

- Bấm: mở tab "Báo cáo" (đóng được, ghim được như tab thường); đã mở thì chuyển sang.
- Mở lại sau khi đóng: chọn lại nhóm gốc đầu, tab con "Tất cả".
- Luôn hiện với mọi tài khoản đăng nhập; tài khoản không có quyền báo cáo nào: tab mở ra với cây rỗng và dòng
  "Không có báo cáo được phép xem".
- Không xuất hiện trong cây của hộp "Tùy chỉnh thanh công cụ" và không tính vào giới hạn 12 nút.
