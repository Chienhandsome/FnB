# Spec: Cho trùng tên bàn giữa các khu vực

- Trạng thái: **CHỜ CHIẾN DUYỆT**. Chiến chốt 14/12/2026. Base `b227e5a`.
- Loại: vừa (đụng báo cáo doanh thu theo bàn, không đổi tiền).

## 1. Chốt
- Tên bàn **không trùng trong cùng khu vực**; khác khu vực thì được trùng (Tầng 1 có "Bàn 1", Tầng 2 vẫn có "Bàn 1").
- So trùng như cũ: cắt khoảng trắng, không phân biệt hoa thường.
- Tên **khu vực** vẫn không trùng toàn bảng (giữ).

## 2. Chỗ sửa
- Lưu bàn: `RoomRepository.Write.cs` (`RoomNameDuplicate`), hàm kiểm tồn tại tên bàn trong `RoomRepository`/`AreaRepository`: thêm điều kiện `DKHUVUCID = @khu vực của bàn`.
- **Thêm nhanh bàn** (`QuickAddRoomDialog`): kiểm trùng trong khu vực đích, và trùng trong chính lần sinh.
- **Đổi khu vực của bàn** (sửa bàn, kéo bàn sang khu vực khác nếu có): kiểm trùng ở khu vực mới.
- Câu báo: `"Khu vực '<khu vực>' đã có bàn '<tên>'"`.

## 3. Báo cáo và màn hiển thị tên bàn
- Mọi nơi **gộp nhóm theo tên bàn** phải gộp theo `DBAN.ID` và hiện tên kèm khu vực: **"Tầng 1 - Bàn 1"**. Rà: `RevenueReportRepository.cs`, `SqlReportB7Sql.cs`, `HomeStatsRepository.cs`, `TouchStatsRepository.cs`, các mẫu FastReport (`.frx`) có nhóm theo tên bàn, thống kê doanh thu theo bàn, chi tiết hoạt động ngày.
- Nơi chỉ **hiện** tên bàn của một bill (hóa đơn in, phiếu bếp, danh sách bill, chọn bàn khi chuyển/gộp): hiện kèm khu vực khi tên bàn đó trùng ở khu vực khác; đề xuất đơn giản hơn: luôn hiện "Khu vực - Bàn" ở các hộp chọn bàn (chuyển/gộp), còn bản in giữ như cũ (đã có dòng khu vực thì thôi). Người làm ghi danh sách chỗ đã đổi vào brief.
- Tìm bàn theo tên (ô tìm, order từ xa, AppFood ánh xạ bàn nếu có): kết quả có thể nhiều bàn → hiện kèm khu vực để chọn.

## 4. Nghiệm thu
- [ ] Tạo "Bàn 1" ở Tầng 1 và Tầng 2: lưu được; tạo "bàn 1" thứ hai ở Tầng 1: bị chặn.
- [ ] Bán ở cả hai "Bàn 1" rồi xem báo cáo doanh thu theo bàn: hai dòng riêng "Tầng 1 - Bàn 1", "Tầng 2 - Bàn 1", tổng đúng.
- [ ] Chuyển bàn: danh sách đích phân biệt được hai bàn.
- [ ] Cập nhật `docs/specs/danh-muc-ban-khu-vuc.md` §3.6 (Q5) và `docs/khac-app-goc.md`.
