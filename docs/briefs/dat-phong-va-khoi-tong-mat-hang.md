# Làm đẹp màn Theo dõi đặt phòng và khối tổng Thống kê mặt hàng bán (16/12/2026)

Chiến duyệt ảnh đề xuất: lịch phương án A, khối tổng phương án A. Không giao agy. Base `385a712`. Chưa commit.

## Đã làm
- Lịch: theo ghi chú ở `specs/theo-doi-dat-phong.md` §1.1; tách `BookingCalendarView` thành Toolbar, Grid, GridMouse, GridPaint, GridBars.
- Lịch: chữ trong lưới nay theo đúng ô khi cuộn (trước đó `TextRenderer` thiếu cờ giữ phép dịch).
- Khối tổng: `ItemSalesView.Summary.cs` (dải thẻ), số tự thu chữ khi thẻ hẹp.
- Selftest `SelfTest.cs`: màu chữ "Tổng tiền lãi" kỳ vọng đổi từ Danger sang OnPrimary.

## Đã kiểm
- Build Debug, `Test-Rules.ps1`.
- Ảnh trên bản chép DB: lịch 7 ngày, 30 ngày, cuộn dọc; khối tổng rộng 1400 và 1000, số 11 chữ số.

## Chưa kiểm
- Chưa chạy selftest. Chưa bấm thử: kéo/co giãn thanh, chuột phải, menu "Số ngày xem", ô lọc loại phòng (thêm loại mới từ popup), đổi bảng màu.
- Ảnh chưa chụp ở bảng màu khác và khi không có quyền "Xem giá nhập".
