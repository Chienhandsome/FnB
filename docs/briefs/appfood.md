# Brief: AppFood P1, khung dùng chung nhận đơn (06/12/2026)

Spec [`specs/appfood/`](../specs/appfood/index.md) (Chiến duyệt 06/12). Base `3525aad`. Chưa commit (đợi Chiến bảo).

## Đã làm
- Domain `AppFoodModels`; Data `AppFoodStore` (file `<CSDL>_APPFOOD.FDB`, 5 bảng `AF_*`), `AppFoodRepository` (+`.Support`), `AppFoodProductReader` (chỉ đọc DATA.FDB).
- Services `AppFoodRules` (bảng chuyển trạng thái, quá hạn), `AppFoodService`, `ManualProvider`/`SimulatedProvider`, `AppFoodBackupCompanion` (nối vào sao lưu/phục hồi/dọn bản cũ).
- UI `AppFoodView` 3 tab (Đơn hàng, Ánh xạ món, Cấu hình admin), hộp Nhập đơn, in chế biến (`KitchenPrintCoordinator.PrintExternal`, không ghi TINCHEBIEN), báo đơn Mới trên menu (`MainForm.AppFood.cs`), preview `preview.appfood`, `preview.appfoodorder`.
- Không tạo bill, không đổi kho, không ghi thu chi/công nợ.

## Đã kiểm
- Build MSBuild: đạt, không cảnh báo CS. Bộ kiểm tạm ngoài repo (PowerShell x86, bản chép DB): 38 mục đạt cho AC2–AC8, AC11, AC12, AC16, quyền admin, đếm đơn Mới, sao lưu/phục hồi kèm file. Chưa chạy selftest của dự án.
- Chụp màn: 3 tab và hộp Nhập đơn (Cam Nắng), đã sửa chữ cắt nhãn, cột lưới.

## Còn lại / chưa kiểm
- Chưa thử: in phiếu bếp với máy in thật (AC9), nhấp nháy menu bằng mắt (AC10), 3 bảng màu còn lại và 125% DPI (AC15), sao lưu tự động chạy riêng (AC14).
- Chưa làm: bên hủy chỉ ghi "Quán" (chưa chọn hãng/khách); chưa có ô "Mã cửa hàng trên hãng" (P2).
- Bước 2 (nối thật từng hãng) chờ tài khoản đối tác của quán và tài liệu API; Q2–Q6 trong [`nghiem-thu.md`](../specs/appfood/nghiem-thu.md) §4.
