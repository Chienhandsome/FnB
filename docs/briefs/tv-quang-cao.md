# Brief: TV quảng cáo (09/12/2026)

Spec: [`docs/specs/tv-quang-cao/`](../specs/tv-quang-cao/index.md), Chiến duyệt 09/12 (Q1–Q5 theo đề xuất), commit `e48d56a`. Cả 2 đợt đã push.

## Đã làm
- **tv-d1** (`0cecf7a`, issue #105; agy 1 vòng, 797 giây, 25 file):
  - Services `Tv/`: TvModels, TvConfigStore (`tv-config.dat` cạnh `DATA.FDB`), TvMediaLibrary (`tv-media\`), TvScheduleRules, TvService.
  - Màn Quản trị ▸ TV quảng cáo (`admin.tv`) có 3 tab: TV / Thư viện media / Danh sách phát.
  - Claude sửa 2 lỗi biên dịch vặt.
- **tv-d2** (`7a03b68`, issue #106; agy 1 vòng, 983 giây, 43 file, +5047 −88; Claude sửa 0):
  - Máy chủ:
    - `TvRouter` phục vụ `/tv/`, `/tv/api/pair|state|logo`, `/tv/media/<id>`.
    - `TvMediaStreamer` gửi theo đoạn 64 KB, hỗ trợ Range 200/206/416; dùng chung cho `/cd/media`.
    - Có lockout IP riêng cho `/tv/*`.
  - Ghép: `TvPairing` tạo mã 16 ký tự, dùng 1 lần, hết hạn 15 phút; token chỉ lưu SHA-256.
  - Trạng thái TV (`TvDeviceRuntime`) chỉ giữ trong bộ nhớ.
  - Trang `WebApp/tv/` viết bằng ES5: ảnh/clip, mờ dần, chữ chạy, nhạc nền, nút bật âm thanh, chỉ báo mất mạng, OK ×3 hiện thông tin.
  - UI:
    - Hộp ghép QR (`TvPairDialog`, đếm ngược).
    - Thu hồi, Tải lại.
    - Lưới làm mới 4 giây/lần.
    - Cảnh báo đổi IP và nút Hướng dẫn trên màn TV.
    - Ghi giữ nguyên TokenHash/PairedIp do máy chủ ghi.
  - Màn hình phụ lúc Chờ chiếu danh sách phát (mặc định tắt): web `/cd/` chiếu ảnh và clip không tiếng; cửa sổ màn 2 chỉ chiếu ảnh.
- Kiểm phạm vi lúc agy chạy tv-d2 bị chặn do Claude commit docs ở thư mục chính. Chiến cho publish.

## Còn lại
- Cảnh báo đổi IP chưa hiện ở tab Từ xa. Lý do: không có thanh trạng thái dùng chung (AGY-NOTES).

## Chưa kiểm
- Chưa F5 và chưa bấm tay cả 2 đợt. Chưa thử 125% DPI. Không chạy selftest.
- Chưa thử trên TV thật:
  - Android TV: ghép QR, Range/206 khi tua clip, codec mp4, chính sách tự phát âm thanh.
  - Tình huống mất mạng và đổi IP.
- Nit d1: ảnh thu nhỏ không tải lại khi lưới làm mới giữa chừng; `.webp` không có ảnh thu nhỏ.
- "Mở trên máy này" dùng hết mã ghép cho trình duyệt của máy quầy. Muốn ghép TV thật thì bấm "Tạo mã mới".
