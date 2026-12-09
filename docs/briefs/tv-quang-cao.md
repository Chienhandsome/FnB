# Brief: TV quảng cáo (09/12/2026)

Spec: [`docs/specs/tv-quang-cao/`](../specs/tv-quang-cao/index.md), Chiến duyệt 09/12 (Q1–Q5 theo đề xuất), commit `e48d56a`.

## Đã làm
- Spec 4 file theo hướng "giống KZPOS": app FnB làm Agent (máy chủ LAN có sẵn), media ở `tv-media\`, cấu hình ở `tv-config.dat` cạnh `DATA.FDB`.
- **tv-d1** (`0cecf7a`, base `e48d56a`, issue #105; agy 1 vòng, 797 giây, 25 file, +5616 −3) gồm:
  - Services `Tv/`: TvModels, TvConfigStore, TvMediaRules, TvMp4DurationReader, TvMediaLibrary, TvScheduleRules (khung giờ nửa mở [từ, đến), chọn đủ 7 ngày coi như mọi ngày), TvService.
  - UI `Tv/`: màn Quản trị ▸ TV quảng cáo (`admin.tv`, quyền "Cấu hình toàn hệ thống") có 3 tab TV / Thư viện media / Danh sách phát; hộp sửa TV, hộp khung giờ, hộp chọn media, xem ảnh.
  - Nút Ghép / Thu hồi / Tải lại đang tắt, có chú thích "Có ở đợt 2".
  - Thêm/xóa media ghi ngay vào file; đổi tên media, danh sách phát và TV phải bấm Ghi mới lưu.
- Claude sửa 2 lần, đều là lỗi biên dịch vặt:
  - `JValue.CreateNull()` không có trong bản Newtonsoft của repo, thay bằng `new JValue((object)null)`.
  - Thêm `using System.Drawing`; khởi tạo `toTs`.

## Việc tiếp
- **tv-d2**:
  - Máy chủ: `TvRouter` cho `/tv/`, `/tv/api/pair`, `/tv/api/state`, `/tv/media/<id>` (trả 206 theo Range), khóa và lockout riêng.
  - Trang web `WebApp/tv/` viết bằng ES5.
  - Ghép QR, thu hồi, tải lại, trạng thái TV; cảnh báo khi IP đổi.
  - Màn hình phụ lúc Chờ chiếu danh sách phát (`/cd/` cả ảnh lẫn clip không tiếng; cửa sổ màn 2 chỉ ảnh).

## Chưa kiểm
- Chưa mở màn trong app (F5), chưa thử 125% DPI, không chạy selftest.
- Nit ở d1 (chỉ ảnh hưởng hiển thị):
  - Nếu lưới làm mới lần nữa trong lúc đang tải ảnh thu nhỏ, các ảnh còn lại của lượt đó không được tải lại.
  - `.webp` không có ảnh thu nhỏ; hộp xem ảnh .webp có thể hiện nhãn trống.
- Chưa thử Range/206 với `HttpListener`, codec mp4 trên TV thật, chính sách tự phát âm thanh của trình duyệt TV.
