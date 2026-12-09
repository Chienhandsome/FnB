# TV quảng cáo — nghiệp vụ

Mục lục spec: [`index.md`](index.md). Giao diện: [`giao-dien.md`](giao-dien.md).

## 1. Lưu trữ (không đổi `DATA.FDB`)

- Thư mục media: `tv-media\` cạnh `DATA.FDB`. Thêm media = **chép** file vào đây (đổi tên thành `<guid>.<đuôi>`), file gốc của người dùng giữ nguyên.
- Cấu hình: `tv-config.dat` (JSON) cạnh `DATA.FDB`, như `customer-display.dat`. Hỏng/thiếu → cấu hình rỗng, không chặn app; ghi bằng file tạm rồi đổi tên.
- Media trong thư mục mà không có trong cấu hình (chép tay) → không hiện; mục cấu hình mất file → đánh dấu "Thiếu file", bỏ qua khi phát.

## 2. Dữ liệu

**Media** — `Id`, `Tên hiển thị` (mặc định tên file gốc), `Loại` (Ảnh / Clip / Nhạc), `Tên file`, `Dung lượng`, `Thời lượng` (clip/nhạc, đọc được thì ghi, không thì để trống), `Ngày thêm`.

**Danh sách phát** — `Id`, `Tên` (duy nhất), danh sách **mục hình** theo thứ tự, danh sách **nhạc nền** theo thứ tự, `Ngừng nhạc khi phát clip có tiếng` (mặc định bật). Mỗi mục hình:

| Trường | Quy tắc |
|---|---|
| Media | Ảnh hoặc Clip |
| Thời gian (giây) | Chỉ ảnh, 3–60, mặc định 8 [mặc định Claude]; clip phát hết |
| Đang dùng | Tắt thì bỏ qua |
| Khung giờ | Trống = cả ngày; hoặc từ giờ–đến giờ (HH:mm, đến > từ) |
| Ngày trong tuần | Trống = mọi ngày; hoặc chọn T2…CN |

Có sẵn một danh sách **"Mặc định"** (rỗng), không xóa được.

**TV** — `Id`, `Tên` (duy nhất, ≤ 40 ký tự), `Khu vực` (chọn từ khu vực bàn có sẵn `DKHUVUC`, hoặc để trống), `Danh sách phát` (mặc định "Mặc định"), `Chữ chạy` (≤ 180 ký tự, trống = không có), `Âm lượng` (0–100, mặc định 60), `Hiệu ứng chuyển` (Không / Mờ dần, mặc định Mờ dần), token đã ghép (chỉ lưu băm SHA-256), `Lần cuối nối`, `IP lần cuối`, `Đang chiếu`.

Xóa media đang có trong danh sách phát → hỏi, đồng ý thì gỡ khỏi mọi danh sách rồi xóa file. Xóa danh sách phát đang gán cho TV → TV đó về "Mặc định".

## 3. Giới hạn media [mặc định Claude]

Tham khảo bộ số màn hình phụ KZPOS, nới cho TV vì media không chép xuống từng thiết bị:

| Loại | Đuôi nhận | Mỗi file | Số file |
|---|---|---|---|
| Ảnh | `.jpg .jpeg .png .webp` | ≤ 5 MB | ≤ 100 |
| Clip | `.mp4` (khuyên H.264 + AAC) | ≤ 500 MB | ≤ 30 |
| Nhạc | `.mp3 .m4a` | ≤ 20 MB | ≤ 50 |

Tổng thư mục ≤ 4 GB; ổ đĩa còn trống < 1 GB sau khi chép thì từ chối. Vượt giới hạn → báo rõ file nào, lý do; các file hợp lệ khác trong cùng lần chọn vẫn thêm.

## 4. Quy tắc phát (trên mỗi TV)

- Lấy danh sách phát của TV; lọc mục **Đang dùng**, còn file, và **khớp khung giờ + ngày trong tuần theo giờ máy quầy** (máy chủ trả giờ hiện tại, không dùng giờ của TV).
- Phát lần lượt theo thứ tự, hết thì lặp lại. Đổi khung giờ giữa chừng: mục đang phát chạy xong mới lọc lại.
- Không còn mục nào khớp → màn chờ: logo, tên quán (`CompanyName`, `LogoManHinhPhu`) + chữ chạy.
- Clip lỗi/không phát được (định dạng TV không hỗ trợ) → bỏ qua sau 5 giây, ghi lỗi vào trạng thái TV (§6); không dừng cả danh sách.
- **Nhạc nền:** phát lặp khi đang chiếu ảnh; tạm dừng khi phát clip nếu bật "Ngừng nhạc…", clip xong thì phát tiếp từ chỗ dừng. Trình duyệt chặn tự phát âm thanh → trang hiện nút **"Chạm để bật âm thanh"** một lần (xem [`giao-dien.md` §2](giao-dien.md#2-trang-chiếu-trên-tv)).
- **Cập nhật:** trang hỏi máy chủ mỗi **30 giây** (`/tv/api/state?v=`); cấu hình đổi (thứ tự, chữ chạy, danh sách mới) áp dụng sau mục đang phát. Lệnh **Tải lại** từ màn quản trị: TV tải lại trang ở lần hỏi kế.
- Mất kết nối: tiếp tục lặp các file đã tải được (bộ nhớ đệm trình duyệt); hiện chấm đỏ nhỏ ở góc; thử nối lại mỗi 10 giây.
- Máy chủ trả file media có hỗ trợ **tải từng đoạn (HTTP Range, 206)** để TV tua/phát clip lớn; đặt `Cache-Control` dài cho file media (tên theo guid nên không đổi nội dung).

## 5. Ghép TV và IP máy quầy đổi

- **Ghép:** thêm TV → màn quản trị hiện QR + link `http://<IP máy quầy>:<cổng>/tv/?pair=<mã ghép>` riêng cho TV đó (mã 1 lần, hết hạn 15 phút). TV mở link → nhận token (lưu `localStorage`), từ đó gửi header `X-Tv-Token`. Ghép lại TV đã có → token cũ hết hiệu lực (khác KDS: không sinh dòng thiết bị trùng). Thu hồi → TV về màn "Cần ghép lại". Sai token nhiều lần → `RemoteIpLockout` riêng của TV.
- Khóa và token của TV tách với Order từ xa, KDS, màn hình phụ.
- **IP đổi** (thay cho auto discovery của KZPOS, trình duyệt TV không dò LAN được):
  1. Link trong QR dùng IP hiện tại; máy quầy ghi IP lúc ghép.
  2. Khi app khởi động hoặc mạng đổi (`NetworkChange.NetworkAddressChanged`), nếu IP LAN khác IP đã ghép của TV nào → màn quản trị và thanh trạng thái máy chủ LAN hiện cảnh báo **"IP máy quầy đã đổi từ A sang B — TV cần quét lại QR, hoặc đặt IP cố định cho máy quầy"** kèm nút mở hướng dẫn ngắn.
  3. TV vẫn mở trang cũ và mất kết nối → màn TV hiện "Mất kết nối máy quầy <A>" + vẫn phát media đã đệm.
  - Đề xuất kèm: hướng dẫn trong màn quản trị về giữ IP cố định (DHCP reservation trên modem). Xem [Q1](nghiem-thu.md#4-câu-hỏi-mở).

## 6. Trạng thái TV

Máy chủ ghi mỗi lần TV hỏi: IP, giờ, mục đang chiếu, lỗi gần nhất. Hiển thị: **Đang mở** (hỏi trong 90 giây gần nhất), **Mất kết nối** (quá 90 giây), **Chưa ghép**. Không lưu lịch sử.

## 7. Màn hình phụ dùng chung danh sách phát

Hộp Màn hình phụ ([`../man-hinh-phu/giao-dien.md` §3](../man-hinh-phu/giao-dien.md#3-hộp-màn-hình-phụ-ở-máy-quầy)) thêm ô **"Lúc rảnh chiếu danh sách phát"** + combo danh sách phát (mặc định tắt) [mặc định Claude]. Bật thì trạng thái **Chờ** của màn hình phụ chiếu theo §4, có dải dưới giữ tên quán + câu chào; **không phát nhạc nền và tắt tiếng clip** ở màn hình phụ (quầy thu ngân).
- Trang web `/cd/`: chiếu cả ảnh và clip.
- Cửa sổ màn 2 (WinForms): **chỉ chiếu ảnh**, bỏ qua clip — .NET 4.8 không có trình phát mp4 sẵn dùng được mà không thêm thư viện (WMP/WebView2) [mặc định Claude], xem [Q3](nghiem-thu.md#4-câu-hỏi-mở). Bấm Thanh toán → Bill như hiện nay, không đổi luật của spec màn hình phụ.
