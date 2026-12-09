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

## Đợt 2 — kds-d2 (xong 09/12/2026)
- Commit `f23c66a` (base `d238942`), issue #103. 23 file, +4246 −15. Claude chỉ đổi 14 file mới sang CRLF.
- Đã làm:
  - Máy chủ: nhánh `/kds` trong `RemoteOrderRouter.Handle` chuyển cho `KdsRouter`. Có trang, file tĩnh và API: pair, stations, items theo `since`, advance, complete, return, undo, confirm-cancel, image.
  - Khóa và thiết bị:
    - Khóa `KdsAccessKey` lưu trong `remote-order.dat`, độc lập với khóa Order từ xa.
    - `KdsDeviceStore` ghi `kds-devices.dat`, chỉ lưu băm SHA-256 của token. Thu hồi hoặc đổi khóa thì xóa thiết bị.
    - Lockout theo IP riêng cho KDS.
  - Trang web `Remote/WebApp/kds/`: JS ES5, hỏi máy chủ mỗi 2 giây, Hoàn tác 10 giây, danh sách Đã xong, thẻ hủy nhấp nháy với chuông lặp, đọc tiếng Việt, cài đặt lưu trên thiết bị.
  - Máy quầy: nút "Màn hình bếp…" ở tab trạm mở `KdsScreenDialog` (QR, Chép đường dẫn, Đổi khóa, danh sách thiết bị và Thu hồi, Bật máy chủ, Mở trên máy này). Phần KDS của host đặt ở `RemoteOrderHost.Kds.cs`.
  - Công cụ: `Test-AgyScope.ps1` cho phép `<EmbeddedResource>` file web trong `Remote\WebApp\` (Chiến "go").
- Chưa kiểm: chưa chạy app thật hay thiết bị thật, chưa chụp màn hộp máy quầy, không chạy selftest. Cần thử: ghép bằng QR, 2 thiết bị cùng trạm, mất mạng, âm báo trên TV Android (AC15).
- Điểm yếu:
  - Quét lại QR tạo thêm dòng thiết bị.
  - CSS dùng `var()`, TV rất cũ có thể sai màu.
  - Mỗi lần hỏi 2 giây đọc toàn bộ thẻ của trạm.
