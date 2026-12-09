# Spec: TV quảng cáo (chiếu ảnh/clip/nhạc trên TV trong quán)

- Trạng thái: **ĐÃ DUYỆT 09/12/2026** (Chiến: "Duyệt theo đề xuất"; Q1–Q5 và mọi mục [mặc định Claude] theo đề xuất). Chưa code.
- Base: `origin/main` @ `6c82e93`
- Loại: **nặng** (màn quản trị mới, máy chủ media trong LAN, trang chiếu cho TV; không đụng tiền/kho/công nợ, không đổi `DATA.FDB`).
- Nguồn: khảo sát KAZUKO TV trên KZPOS tối 09/12/2026 (`D:\DownLoad\kazuko-tv-quang-cao-kzpos-09-12.md`), đối chiếu KZPOS (`D:\DownLoad\doi-chieu-kzpos-flow-09-12.md` §3 mục 3). Chiến muốn làm **giống flow KZPOS**.
- Dựa trên: [`../man-hinh-phu/`](../man-hinh-phu/index.md) (trang web LAN `/cd/`, ghép thiết bị bằng QR, trạng thái Chờ), [`../kds/`](../kds/index.md), [`../order-tu-xa/`](../order-tu-xa/) (máy chủ `RemoteOrderServer`).
- Ký hiệu **[mặc định Claude]**: KZPOS chưa lộ giao diện phần này (demo không có Agent/TV), Claude tự thiết kế; Chiến duyệt hoặc sửa.

## Bối cảnh

KZPOS có "KAZUKO TV": cài **Agent** một lần trên máy POS; media (clip, slide, nhạc) để **local trên máy POS**, không đưa lên máy chủ internet; Agent tự nhận mạng LAN, IP đổi thì tự cập nhật; quản trị thêm từng **TV có tên + khu vực** (TV Sân vườn, Tầng 1, VIP…). Phần sau khi kết nối (danh sách phát, lịch chiếu, giới hạn, trạng thái TV) chưa xem được trên demo.

FnB là app desktop chạy Firebird embedded, đã có máy chủ HTTP trong LAN (`RemoteOrderServer`) phục vụ Order từ xa, KDS (`/kds/`), màn hình phụ (`/cd/`). Vai **Agent** của KZPOS thu gọn thành **chính app FnB** trên máy quầy: không cài thêm phần mềm, TV chỉ cần trình duyệt.

## Mục tiêu

1. Quản trị thêm TV (tên, khu vực), ghép TV bằng quét QR/mở link, không nhập IP tay.
2. Quản lý thư viện ảnh/clip/nhạc nằm trên máy quầy; soạn danh sách phát, gán cho từng TV.
3. TV chiếu toàn màn hình, lặp liên tục, có chữ chạy; nhạc nền khi chiếu ảnh.
4. Máy quầy đổi IP hoặc khởi động lại: TV tự nối lại khi có thể; không được thì máy quầy báo rõ để quét lại.
5. Lúc rảnh, màn hình phụ cho khách chiếu được cùng danh sách phát (tùy chọn).
6. Không dùng TV thì app y như hiện nay.

## Phạm vi

- **Làm:** màn **Quản trị ▸ TV quảng cáo** (thư viện media, danh sách phát, TV); thư mục media + file cấu hình cạnh `DATA.FDB`; trang chiếu `/tv/` trên máy chủ LAN (ghép từng TV, phát ảnh/clip/nhạc, chữ chạy, lịch theo khung giờ); trạng thái TV (đang mở, lần cuối, đang chiếu gì) và lệnh Tải lại; dùng danh sách phát cho trạng thái Chờ của màn hình phụ.
- **Không làm:**
  - Agent/tiến trình riêng; máy chủ internet; đồng bộ media lên mây; truy cập ngoài LAN.
  - Tự dò máy quầy kiểu broadcast/mDNS từ TV (trình duyệt TV không làm được) — thay bằng cách ở [`nghiep-vu.md` §5](nghiep-vu.md#5-ip-máy-quầy-đổi).
  - Chuyển mã/nén video, cắt clip; chỉnh ảnh; phát YouTube/link ngoài; livestream.
  - Bảng menu tự dựng từ danh mục món, giá động (việc sau nếu cần).
  - App Android TV riêng, điều khiển tắt/mở nguồn TV.
  - Báo cáo số lần chiếu.

## Các file phần

| File | Nội dung |
|---|---|
| [`nghiep-vu.md`](nghiep-vu.md) | Dữ liệu (TV, danh sách phát, media), giới hạn file, quy tắc phát, lịch chiếu, ghép TV, IP đổi, màn hình phụ dùng chung |
| [`giao-dien.md`](giao-dien.md) | Màn Quản trị ▸ TV quảng cáo (3 tab), trang chiếu trên TV |
| [`nghiem-thu.md`](nghiem-thu.md) | Acceptance criteria, kế hoạch implement, rủi ro, câu hỏi mở |
