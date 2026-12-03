# Nghiệm thu, kế hoạch, câu hỏi mở

Quay lại [`index.md`](index.md).

## 1. Acceptance criteria
Kiểm 03/12/2026 bằng build, script gọi thẳng tầng Data và dựng màn ngoài màn hình, trên bản copy CSDL.

- [x] Build MSBuild 0 lỗi, không thêm cảnh báo mới.
- [x] Mỗi màn ở [`giao-dien.md`](giao-dien.md) §2 có đúng số tab, đúng tên, đúng thứ tự. (Thẻ trả trước, Voucher chưa thấy trên app gốc.)
- [x] Tab bị `REFCONFIG` ẩn thì không hiện.
- [x] Nhà cung cấp có 1 phiếu nhập, 1 phiếu chi: đúng hai tab đó có 1 dòng, các tab còn lại rỗng.
- [x] Phiếu nhập trả một phần bằng phiếu chi: phiếu chi hiện đúng tab theo nguồn nối ([`nghiep-vu.md`](nghiep-vu.md) §2).
- [x] Tab của bảng con bảng khác hiện dòng bảng cha, một phiếu có nhiều dòng con chỉ hiện một lần.
- [x] Phiếu đã xóa (`STATUS` khác 30) không hiện.
- [x] Cột tham chiếu hiện tên, không hiện mã GUID.
- [ ] Tài khoản không có "Xem giá nhập": không cột nào và không chuỗi sao chép nào của tab chứa giá nhập. (Đạt ở tab Phiếu nhập kho; tab hóa đơn của Xuất, Chuyển, Kiểm kê vẫn hiện cột tiền, Chiến chốt 03/12 không sửa thêm; chưa thử sao chép.)
- [x] Tài khoản không phải admin: tab và cây không lộ chứng từ, kho ngoài cửa hàng của mình. (Mô phỏng phiên, chỉ thử tab Phiếu nhập kho; cây chưa thử.)
- [ ] Đổi dòng chủ nạp lại tab đang mở; lỗi đọc một tab không làm hỏng màn. (Có trong mã, chưa thử tay.)
- [ ] Cây: "Tất cả", "Chưa thiết lập", từng kho lọc đúng; kết hợp với ô lọc ngày. (Ba lựa chọn lọc đúng ở Nhập kho; chưa thử đổi ngày, chưa thử màn khác.)
- [ ] Ô lọc đúng thứ tự §4; Nhập kho mở ra đúng "Tháng này"; "Đến ngày" lấy trọn ngày cuối. (Thứ tự và "Tháng này" đạt; ngày cuối chưa thử.)
- [x] Đổi bảng màu lúc đang mở màn: pane và cây đổi theo.
- [ ] Ảnh `--render-screen` ở 1366×768: không chữ bị cắt, không cuộn dọc ở cột lọc. (Ảnh dựng bằng script ở 96 DPI đạt; màn thấp thì cột lọc cuộn dọc để cây còn 5 nút; 150% DPI chưa thử.)
- [x] Bàn và Đặt hàng vẫn đủ tab như trước.
- [x] Không file `.cs` mới nào quá 500 dòng; không SQL trong View.

Selftest: đề xuất thêm ca cho luật dòng (§2), quyền (§4) và cây, vì đây là chỗ build không bắt được và có dữ liệu tiền, giá nhập, lương. **Chỉ chạy khi Chiến đồng ý.**

## 2. Kế hoạch implement
| Bước | Việc | File chạm tới |
|---|---|---|
| P0 | **Xong 03/12**: xem tab, cây, ô lọc trên bản chép app gốc; sửa spec | `docs/specs/tab-duoi-cay-trai/` |
| P1 | Cơ chế tab theo siêu dữ liệu: tên, cột, SQL, quyền | `Kazuko_FnB.Data/DetailRepository*.cs` (tách: danh sách tab, cột, dòng), `Domain`, `Controls/DetailTabsHost.cs` |
| P2 | Gắn tab cho danh mục; chuyển Bàn, Đặt hàng | `CatalogView.Detail.cs` (mới), `BookingListView.cs` |
| P3 | Gắn tab cho 4 màn phiếu kho | `PurchaseListView`, `StockDocumentListView`, `StockTakeListView` |
| P4 | Cây và ô lọc | control cây dùng chung (mới), 4 màn phiếu, `VoucherListView` (cây và tab "Chi tiết thanh toán"), repository lọc tương ứng |

- Không migration.
- Mỗi bước build được và xem được riêng. P1 trước P2 và P3; P4 độc lập với P2, P3.

## 3. Rủi ro
- Mã app gốc bị làm rối: luật lọc dòng đọc từ mã; P0 mới kiểm được một số nhánh (tab nối trực tiếp, tab qua bảng chi tiết rỗng, cột của tab bảng cha).
- SQL dựng từ siêu dữ liệu: cột lạ (BLOB, công thức) có thể lỗi trên Firebird. Phải chạy thử mọi tab của mọi bảng chủ trên bản chép.
- Tab không lọc ngày: khách quen, nhân viên lâu năm có thể có hàng chục nghìn dòng. App gốc nạp hết; chưa đo bản mới.
- DB mẫu gần như không có phiếu: phải tự tạo dữ liệu thử.

## 4. Quyết định (Chiến duyệt 03/12/2026, kèm kết quả P0)
| # | Vấn đề | Chốt |
|---|---|---|
| Q1 | Tab của Kho hàng ghép hai cột kho | **Không còn**: app gốc mở Kho hàng bằng hộp thoại cây, không có tab |
| Q2 | Không có quyền xem Phiếu chi | Ẩn tab |
| Q3 | Phiếu của cửa hàng khác | Không thấy |
| Q4 | Cây Phiếu thu, chi | Lý do thu chi (P0) |
| Q5 | Ô lọc Nhà cung cấp ở Xuất kho | Bỏ ô lọc, giữ cột nếu đang có |
| Q6 | Tab của Mặt hàng | Chỉ "Khu vực" (P0) |
