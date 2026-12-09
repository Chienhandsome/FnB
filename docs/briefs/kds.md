# KDS — màn hình bếp theo trạm

Spec: `docs/specs/kds/`. Chia 2 đợt agy.

## Đợt 1 — kds-d1 (xong 09/12/2026)
- Commit `f32e9b9` (base `c6f6bda`), issue #102. 32 file, +2421 −140. Tiêu đề commit bị lặp "feat: feat:" (lỗi Claude truyền -Title có sẵn "feat:"); không sửa lịch sử.
- Đã làm:
  - Dữ liệu:
    - `DATA_TRAM.FDB` lên schema v2: thêm `TR_TRAM.HIENTHI`, bảng `TR_KDS_MON` và `GEN_TR_KDS_MON` làm PHIENBAN.
    - Nâng cấp chạy cả khi chỉ đọc, mỗi phiên một lần; đọc không tạo file mới.
    - Khôi phục sao lưu thì xóa bộ nhớ đã nâng cấp (`ResetUpgradeCache`).
  - Luật và dịch vụ: `KdsRules` (+ `.Cancel`) là hàm thuần, `KdsService`, `KdsRepository` (+ `.Ops`).
  - F10 (`KitchenPrintCoordinator.Kds.cs`):
    - Trạm Màn hình ghi KDS trước rồi mới ghi TINCHEBIEN.
    - Trạm In + Màn hình in lỗi vẫn gửi KDS.
    - Lỗi KDS báo một lần.
  - Đồng bộ KDS:
    - Hook AppFood: Nhận → gửi, Hủy hoặc hãng hủy → hủy.
    - Hook bàn: chuyển bàn, gộp bàn, chuyển món, hủy bill. Chạy sau khi commit, lỗi chỉ ghi Trace.
  - UI:
    - Ô và cột "Nhận món" ở trạm, cột "Gửi tới" ở hộp F10.
    - Dọn dữ liệu khi mở app và mỗi giờ (`MainForm.Kds.cs`).
- Claude sửa 2 chỗ:
  1. Bỏ truy vấn con tra DMATHANGID theo tên trong `LoadKitchenPrintedLinesIn`. Khi thiếu mã hàng, món khớp theo tên + ĐVT + ghi chú.
  2. Đổi thứ tự ghi KDS/TINCHEBIEN cho trạm chỉ dùng màn hình.
- Chưa kiểm: chưa chạy app thật, chưa chạy selftest. Cần thử:
  - nâng cấp một file `_TRAM.FDB` cũ;
  - F10 với trạm Màn hình;
  - giảm hoặc hủy món sau khi bếp đã bấm Chuẩn bị.
- Điểm yếu: máy nào cũng chạy dọn dẹp; KDS có thể lệch mà không ai biết khi hook lỗi; hủy đơn AppFood đánh dấu cả món đã Xong.

## Đợt 2 — kds-d2 (chưa làm)
- Server `/kds/` dùng chung `RemoteOrderServer`, khóa KDS riêng, phiên thiết bị, `RemoteIpLockout`, hỏi lại mỗi 2 giây.
- Trang web nhúng (kiểu `RemoteWebAssets`); hộp "Màn hình bếp" ở máy quầy (QR, danh sách thiết bị, thu hồi, mở trên máy này).
- Đọc/đổi trạng thái đã có sẵn ở `KdsService` (LoadStationDisplayItems, AdvanceStatus, CompleteImmediately, ReturnToCooking, UndoStatus, ConfirmCancel).
