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

## Còn lại

- Đợt 2: ghi lưu vết cho các thao tác còn thiếu (nghiep-vu.md §4). Ưu tiên 1 gồm tài khoản, phân quyền, đăng nhập, HĐĐT, mặt hàng.
