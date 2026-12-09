# Brief: TV quảng cáo (09/12/2026)

Spec: [`docs/specs/tv-quang-cao/`](../specs/tv-quang-cao/index.md). Base `6c82e93`. Chỉ viết spec, chưa code, chưa commit.

## Đã làm
- Đọc khảo sát KAZUKO TV của KZPOS (`D:\DownLoad\kazuko-tv-quang-cao-kzpos-09-12.md`): Agent trên máy POS, media local, TV có tên + khu vực; phần playlist/lịch/giới hạn KZPOS chưa lộ (demo không có Agent/TV).
- Viết 4 file spec theo hướng "giống KZPOS": app FnB đóng vai Agent (máy chủ LAN có sẵn), media ở `tv-media\` + cấu hình `tv-config.dat` cạnh `DATA.FDB`; màn Quản trị ▸ TV quảng cáo (TV / Thư viện / Danh sách phát); trang `/tv/` ghép bằng QR, phát ảnh/clip/nhạc nền, chữ chạy, khung giờ; trạng thái TV; IP đổi thì cảnh báo + quét lại; màn hình phụ lúc Chờ chiếu được danh sách phát.
- Phần KZPOS không lộ ghi [mặc định Claude]; 5 câu hỏi mở Q1–Q5. Đề xuất agy 2 đợt `tv-d1`, `tv-d2`.

## Việc tiếp
- Chiến duyệt 09/12 (Q1–Q5 theo đề xuất). Khi Chiến bảo làm: giao agy 2 đợt `tv-d1`, `tv-d2`.

## Chưa kiểm
- Chưa thử Range/206 với `HttpListener`, codec mp4 trên TV thật, chính sách tự phát âm thanh của trình duyệt TV.
