# Brief: trạm chế biến mặc định + check box "Trạm in"

Spec: `docs/specs/tram-mac-dinh.md` (ĐÃ DUYỆT 16/12; §6 thêm cùng ngày). Code: `385a712` trên main (agy 2 vòng, Claude kiểm).

## Đã làm
- Trạm `TRAM_MAC_DINH` tự tạo; không xóa, không tắt được; để trống máy in thì dùng máy in mặc định của Windows.
- Món chưa gán, gán trạm tắt hoặc không còn → trạm mặc định (định tuyến ở `KitchenStationCache`).
- Cảnh báo không có trạm: hộp theo theme, "Mở cấu hình" + "Đóng" (không quyền chỉ "Đóng"): `KitchenNoStationAlert`.
- Nhóm mặt hàng có check box "Trạm in" (tắt = `KHONG_IN` ở `TR_NHOM.TRAMID`, con theo cha): `ProductGroupEditDialog.Station.cs`.
- Mục đầu combobox trạm ở hộp nhóm đổi nhãn thành "(Theo mặc định)".

## Đã kiểm
Đọc hết diff, build 0 lỗi, `Test-Rules` đạt, ảnh: 4 hộp cảnh báo, tab theo trạm, hộp sửa trạm, hộp nhóm bật/tắt.

## Chưa kiểm
- **Selftest chưa chạy** (ca mới và ca cũ đã sửa kỳ vọng).
- Chưa bấm thử trên app, chưa in thật.

## Còn lại
- Phiếu báo hủy của nhóm đã tắt cũng không in (theo spec §6).
- Tab theo trạm: tiêu đề cột "Số liên", "Đang dùng" bị cắt chữ.
