# Nghiệp vụ: lưu vết mở rộng

Xem [index.md](index.md) cho bối cảnh và phạm vi. Spec gốc: [`../luu-vet-hoat-dong.md`](../luu-vet-hoat-dong.md).

## 1. Chế độ "Tất cả thao tác" (đợt 1)

### 1.1 Nạp dữ liệu

Truy vấn mới ở `ActivityLogRepository`, dùng tham số, không nối chuỗi:

- Lấy `TLUUVET` có `NGAY` trong khoảng **Từ – Đến**. Ngày **Đến** tính trọn ngày, giống chế độ hóa đơn.
- Chọn **Tài khoản** thì thêm điều kiện `TAIKHOAN` (so tên đăng nhập và tên hiển thị như spec gốc §2.2).
- Chọn **Chức năng** thì thêm `CHUCNANG = <giá trị>`. Danh sách chức năng lấy bằng `SELECT DISTINCT CHUCNANG` trong khoảng ngày, không hard-code.
- Cột "Số đơn hàng": giữ như spec gốc, lấy tên bill từ `TDONHANG` / `TDONHANGHUY`. Dòng không gắn hóa đơn (lưu vết danh mục) thì để trống.
- Sắp **mới nhất lên trên**: `NGAY DESC, GIO DESC`. Chế độ hóa đơn vẫn sắp tăng dần như gốc.
- **Giới hạn 5.000 dòng** mỗi lần tải (`FIRST 5000`). Chạm giới hạn thì chân lưới báo: "Đang hiện 5.000 dòng mới nhất. Thu hẹp khoảng ngày hoặc lọc thêm để xem đủ." Không thêm chỉ mục DB (cấm đổi cấu trúc).
- Lọc theo **mức độ** và ô **Lọc dữ liệu** làm trên danh sách đã tải (phía Services/ViewModel), không thêm điều kiện SQL.

### 1.2 Cột "Bàn" ở chế độ Tất cả

Các điểm ghi danh mục đang để **tên đối tượng** vào cột `BAN` (ví dụ tên nhà cung cấp). Ở chế độ Tất cả, tiêu đề cột đổi thành **"Bàn / đối tượng"**. Chế độ hóa đơn giữ tên "Bàn".

### 1.3 Chuyển qua lại hai chế độ

- Chế độ **mặc định khi mở màn là "Tất cả thao tác"** (Q3).
- Ở chế độ Tất cả, nhấp đúp một dòng có hóa đơn thì chuyển sang chế độ "Theo hóa đơn" và chọn đúng bill đó. Nếu bill nằm ngoài khoảng ngày thì nạp theo Số HĐ, như khi gõ Số HĐ.

## 2. Mức độ (đợt 1)

### 2.1 Bốn mức

| Mức | Hiển thị (token) | Ý nghĩa |
|---|---|---|
| **Nghiêm trọng** | nền `Danger` pha nhạt, chữ `Danger` **đậm** | Mất dữ liệu hoặc tiền đã chốt |
| **Cảnh báo** | chữ `Danger` | Làm giảm doanh thu của bill đang mở |
| **Lưu ý** | chữ `Accent` (cam) | Thay đổi cần biết, không mất tiền |
| **Bình thường** | mặc định | Còn lại |

Cột **"Mức độ"** mới nằm ở đầu lưới phải, hiện chấm màu và tên mức. Nhờ vậy người mù màu vẫn đọc được.

### 2.2 Quy tắc xếp mức

Một hàm thuần ở Services: `ActivityRiskRules.Classify(phanLoai, chucNang, note) → mức`. Xét lần lượt, gặp luật đầu tiên khớp thì dừng.

1. **Nghiêm trọng:**
   - `PHANLOAI = HuyBill` (13);
   - `NOTE` bắt đầu bằng `Xóa` / `Hủy` (không phân biệt hoa thường, bỏ khoảng trắng đầu) và `PHANLOAI = Khac` (xóa danh mục, phiếu kho, phiếu thu chi...);
   - `CHUCNANG = "Điều chỉnh hóa đơn"` (sửa bill đã thanh toán);
   - `NOTE` bắt đầu bằng `Xóa toàn bộ lưu vết`.
2. **Cảnh báo:** `PHANLOAI` thuộc {`XoaMon` 5, `GiamMon` 6, `DoiGiaBan` 11, `DatGiamGiaMatHang` 12}.
3. **Lưu ý:**
   - `PHANLOAI` thuộc {`ChuyenBan` 7, `GopBan` 8, `ChuyenMatHang` 15, `TraDo` 16};
   - `NOTE` bắt đầu bằng `Sửa` / `Cập nhật` / `Đổi` và `PHANLOAI = Khac`;
   - `CHUCNANG` thuộc nhóm cấu hình và quyền: "Cấu hình", "Phân quyền", "Tài khoản", "Đăng nhập". Tên chính xác chốt khi làm, lấy theo hằng `FunctionName` có trong code.
4. **Bình thường:** mọi dòng còn lại, kể cả `PHANLOAI` ngoài 0–16.

**Khác spec gốc §2.3:** gốc tô chuyển bàn xanh dương, gộp bàn xanh lá đậm. Spec này gom cả hai vào mức **Lưu ý (cam)** để một màu chỉ mang một nghĩa (Q1). Cả hai chế độ dùng chung quy tắc mới, thay cho `ActivityKindInfo.ToneOf`. Hàm cũ bỏ hoặc gọi sang hàm mới.

### 2.3 Nút "Chỉ dòng cảnh báo"

Bật thì chỉ giữ các dòng mức **Nghiêm trọng, Cảnh báo, Lưu ý**. Lọc theo mức (ô chọn) và nút này cộng dồn với nhau.

## 3. Quy ước khi ghi (cho đợt 2 và mọi chỗ ghi mới)

Quy tắc mức độ đọc đầu câu `NOTE`, nên mọi điểm ghi **thuộc loại `Khac`** phải mở đầu nội dung bằng động từ cố định:

| Động từ đầu câu | Dùng khi |
|---|---|
| `Thêm mới …` | tạo bản ghi |
| `Cập nhật …` / `Sửa …` | sửa bản ghi |
| `Xóa …` | xóa bản ghi, phiếu |
| `Hủy …` | hủy phiếu, hủy hóa đơn điện tử |
| `Đăng nhập …` | đăng nhập thành công hoặc sai mật khẩu |

Sau động từ là tên loại đối tượng và tên hoặc số của nó, ví dụ `Xóa khách hàng: Nguyễn Văn A`. Cột `BAN` ghi tên đối tượng, `SODONHANG` ghi ID bản ghi (giữ cách đang làm). Ghi **trong cùng transaction** với thao tác: thao tác lỗi thì không có dòng lưu vết. Không ghi mật khẩu, mã bí mật hay số tài khoản ngân hàng đầy đủ vào `NOTE`.

Đợt 1 kiểm lại các điểm ghi `Khac` hiện có. Câu nào không theo quy ước thì sửa đầu câu. Chỉ đổi chữ, không đổi luật.

## 4. Điểm còn thiếu lưu vết (đợt 2)

Danh sách sơ bộ, Claude lập ngày 09/12 bằng cách tìm nơi ghi DB mà không gọi `ActivityLogger`. Đợt 2 kiểm lại đủ trước khi làm, và ghi bảng kết quả vào brief.

| Ưu tiên | Thao tác | Chỗ ghi DB hiện tại |
|---|---|---|
| 1 | Tài khoản người dùng: thêm, sửa, xóa, đổi mật khẩu | `UserEditDialog` |
| 1 | Phân quyền: đổi quyền của nhóm hoặc tài khoản | `RolesPanel` |
| 1 | Đăng nhập: thành công, sai mật khẩu, tài khoản bị khóa | `LoginService` |
| 1 | Hóa đơn điện tử: phát hành, thay thế, hủy | `EInvoiceService*` |
| 1 | Mặt hàng: thêm, sửa, xóa, đổi giá bán | `ProductEditDialog`, `ProductQuickAddService`, `RecipeImportService` |
| 2 | Khách hàng, nhóm khách | `CustomerEditDialog`, `CustomerGroupEditDialog` |
| 2 | Tài khoản ngân hàng, lý do thu chi | `BankAccountEditDialog`, `CashReasonEditDialog` |
| 2 | Khu vực, bàn, phòng, nhóm hàng | `AreaEditDialog`, `RoomEditDialog`, `GroupEditDialog`, `ProductGroupEditDialog` |
| 2 | Đơn từ app giao đồ ăn (nhận, hủy) | `AppFoodService` |
| 3 | Đặt bàn, cách đặt bàn | `BookingEditDialog`, `BookingListView`, `BookingMethodEditDialog` |
| 3 | Trạm bếp, ghi chú nhanh, ghi chú dòng, thư viện ảnh, báo cáo SQL | `KitchenStationService`, `QuickNoteService`, `LineNoteService`, `ImageLibraryDialog`, `SqlReportService` |

Chỗ đang ghi DB thẳng từ dialog UI thì đợt 2 gọi `ActivityLogger` từ chính lớp đang ghi. Không chuyển SQL lên UI. Nếu không cùng transaction được thì ghi ngay sau khi lưu thành công, và chú thích lý do trong code.

## 5. Xóa toàn bộ lưu vết (đợt 1)

`ActivityLogger.DeleteAll` xóa xong thì ghi **ngay trong cùng transaction** một dòng: `CHUCNANG = "Lưu vết hoạt động"`, `PHANLOAI = Khac`, `NOTE = "Xóa toàn bộ lưu vết: <n> dòng"`, tài khoản và thiết bị của người xóa. Dòng này luôn được ghi, kể cả khi cấu hình đang tắt lưu vết (Q5).
