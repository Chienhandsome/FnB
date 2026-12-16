# Thẻ bàn kiểu mới (16/12/2026)

Chiến chọn phương án C trong 3 ảnh đề xuất, thêm đơn vị tiền. Không giao agy. Base `385a712`. Chưa commit.

## Đã làm
- `TableTileButton.cs`: dải màu đáy (tổng tiền kèm "đ", giờ vào, ghi chú bill), nhãn trạng thái góc trên phải, bàn trống nền trắng; ô nhỏ bỏ bớt dòng phụ, đẩy ảnh sang trái.
- Cỡ ô (`TileSizeFor`), màu trạng thái (`ResolveTileColors`, `StatusTone`) không đổi.

## Đã kiểm
- Build Debug, `Test-Rules.ps1`; dựng ô ở 7 trạng thái, 3 cỡ.

## Chưa kiểm
- Chưa chạy selftest (ca "Màu thật ô bàn" kiểm `BackColor`, không kiểm điểm ảnh vẽ ra).
- Chưa xem trong app thật, bảng màu khác, khi bật ghi chú bill, khi không có quyền xem giá.
