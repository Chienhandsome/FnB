# Lưu vết mở rộng

Spec: `docs/specs/luu-vet-mo-rong/`. Chiến duyệt ngày 09/12, Q1–Q6 theo đề xuất. Spec commit `f232cdb`.

## Đợt 1: đã push `caf11dc` (agy 1 vòng, issue #95)

**Đã làm:**
- Chế độ "Tất cả thao tác", mặc định khi mở màn.
- Phân 4 mức độ bằng `Services/ActivityRiskRules.cs`.
- Cột Mức độ, màu lấy theo token, chú thích ở chân màn.
- Lọc theo chức năng và mức độ, nút "Chỉ dòng cảnh báo".
- Mỗi lần tải tối đa 5.000 dòng, xếp mới nhất lên đầu.
- Nhấp đúp vào dòng thì chuyển sang xem theo hóa đơn.
- `DeleteAll` ghi lại một dòng sau khi xóa.
- `ActivityLogView` tách thành 5 file partial.
- Sửa đầu câu ghi chú ở 11 chỗ ghi lưu vết loại Khác. Bảng chi tiết nằm trong AGY-NOTES của worktree, tóm tắt ở issue #95.

**Claude sửa thêm:**
- Thêm một dòng `using` còn thiếu.
- Dựng lại csproj UI.

**Ngoài lề:** script kiểm phạm vi đọc nhầm dòng cảnh báo LF/CRLF của git thành tên file. Cần sửa `tools/agy/Test-AgyScope.ps1`, nhưng file này phải trình diff cho Chiến trước khi sửa.

**Selftest:** chưa chạy. Khi bật lại thì phải cập nhật các ca:
- MaterialRegen, vì chữ "Xuất lại định lượng" đã đổi;
- màu chuyển bàn và gộp bàn;
- số dòng còn lại sau `DeleteAll` (nay là 1);
- số cột của lưới.

**Chưa kiểm:**
- Màn 1366×768.
- Đổi bảng màu.
- Nhấp đúp chuyển chế độ.
- Xóa toàn bộ lưu vết còn đúng 1 dòng.
- Tốc độ tải khi bảng lớn.

## Đợt 2a: đã push `8a5806d` (agy 1 vòng, issue #96)

Làm phần ưu tiên 1 ở nghiep-vu.md §4, tức thêm ghi lưu vết cho:
- tài khoản người dùng và đổi mật khẩu;
- phân quyền;
- đăng nhập, ghi cả thành công lẫn thất bại;
- hóa đơn điện tử;
- mặt hàng và đổi giá bán.

Cách ghi:
- Các thao tác trên ghi trong cùng transaction qua overload mới của repository.
- Riêng đăng nhập và HĐĐT ghi sau khi xong. HĐĐT ghi riêng vì dữ liệu nằm ở file CSDL riêng.
- Câu ghi chú dựng trong `Services/AuditText.cs`.

Claude chỉ đọc diff, không sửa gì. `ProductEditDialog.cs` dài thêm 14 dòng, chưa tách file.

**Chưa kiểm tay:** từng thao tác hiện đúng mức độ trên màn Lưu vết.

## Đợt 2b: đã push `8b3220f` (agy 1 vòng, issue #97)

Thêm ghi lưu vết cho ưu tiên 2–3:
- khách hàng, nhóm khách;
- tài khoản ngân hàng, gồm cả VietQR (chỉ ghi 4 số cuối của số tài khoản);
- lý do thu chi;
- khu vực, bàn, nhóm hàng, nhóm người dùng;
- đơn giao đồ ăn;
- đặt bàn, cách đặt bàn;
- trạm bếp;
- ghi chú nhanh, ghi chú món;
- thư viện ảnh.

Báo cáo SQL chỉ đọc nên không cần ghi. Lượt đầu agy dừng vì một lệnh Bash bị chặn; đã cho chạy tiếp trong cùng hội thoại. Area, Customer và Room tách phần ghi sang file `.Write.cs`; câu SQL giữ nguyên.

## Còn lại

- **Kiểm tay cả 3 đợt trên màn Lưu vết:** mức độ và màu từng thao tác, đăng nhập sai mật khẩu, xóa toàn bộ lưu vết.
- **Khi bật lại selftest:** cập nhật các ca đã nêu ở đợt 1.
- **Tách file đã quá 500 dòng nay dài thêm,** khi có dịp chạm tới: ProductEditDialog, CatalogView, BookingEditDialog, BookingListView, BookingCalendarView.

## Chỉnh màu sau khi Chiến xem: `1854bf5`

Màu theo mức độ:
- Nghiêm trọng: đỏ (Danger).
- Cảnh báo: cam. Dùng token mới `ThemeTokens.Warning` (178,92,0), có ở cả 4 bảng màu và đã đưa vào ContrastChecker.
- Lưu ý: xanh dương (Info).

Các dòng thêm mới hoặc đăng nhập thành công tô chữ xanh lá (Success), xác định bằng `ActivityRiskRules.IsPositive`. Mức độ của các dòng này không đổi.

Chưa xem trên màn có dòng Cảnh báo và Lưu ý thật.

## Việc chờ làm (Chiến dặn note 09/12)

- **Đưa dòng "Đổi giá bán mặt hàng" trong danh mục lên mức Cảnh báo.** Dòng này ghi loại Khác, câu bắt đầu bằng "Đổi giá bán mặt hàng: …", nên hiện đang rơi vào mức Lưu ý vì luật "Khác + đổi…".
  - Cách sửa: thêm vào `ActivityRiskRules.Classify` điều kiện "Khác + câu bắt đầu bằng 'đổi giá bán'" thì trả Warning. Điều kiện này phải đặt trước luật Lưu ý.
  - Đã làm: commit `18b33e3`. Còn một chỗ chưa kiểm: câu ghi lưu vết của màn cập nhật nhanh mặt hàng (ProductQuickUpdate) khi đổi giá.
