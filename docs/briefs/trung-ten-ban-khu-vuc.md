# trung-ten-ban-khu-vuc — cho trùng tên bàn giữa các khu vực

Spec: `docs/specs/trung-ten-ban-khu-vuc.md` (ĐÃ DUYỆT 14/12). Patch `trung-ten-ban-khu-vuc.patch`, base `64d0144`. Chưa commit.

## Đã làm
- Kiểm trùng tên bàn chỉ trong khu vực của bàn (`RoomRepository.IsNameTakenIn` thêm `DKHUVUCID = @A`). Lưu bàn (thêm, sửa, đổi khu vực khi sửa) và Thêm nhanh (trùng trong lần sinh xét theo khu vực + tên) đều dùng luật này.
- Câu báo mới `RoomText.RoomNameDuplicateInArea`: "Khu vực '<khu vực>' đã có bàn '<tên>'". Tên khu vực vẫn không trùng toàn bảng (không đổi).
- Báo cáo: `RevenueReportRepository` (TENBAN) và `TouchStatsRepository` (DBAN_NAME) trả "Khu vực - Bàn", nên mẫu .frx nhóm theo tên bàn tự tách hai bàn trùng tên.
- `ServiceTableInfo.NameWithArea`; câu xác nhận chuyển/gộp bàn (desktop, cảm ứng, order từ xa) hiện "Khu vực - Bàn".

## Chỗ đã xem, không đổi
- Hộp chọn bàn chuyển/gộp (`MoveMergeTableDialog`, `TouchTablePickerDialog`): đã chia theo khu vực và nhãn bàn đang chọn đã có khu vực.
- Bản in hóa đơn, phiếu bếp: giữ như cũ (phiếu bếp đã có dòng khu vực).
- `SqlReportB7Sql.cs`, `HomeStatsRepository.cs`: không có chỗ gộp theo tên bàn.

## Chưa kiểm
- Chỉ build + Test-Rules. Chưa bấm tay; chưa chạy SQL báo cáo trên CSDL thật (cú pháp `||`, `CASE` là của Firebird 2.5).
- Selftest phòng/bàn có ca "trùng toàn bảng" (nếu có) sẽ phải sửa: chưa chạy theo lệnh Chiến.
- Kéo bàn sang khu vực khác trên sơ đồ: không thấy chức năng này trong bản viết lại.
- `docs/khac-app-goc.md` (file chưa track ở thư mục chính): chưa ghi dòng mới, chờ agy rảnh.