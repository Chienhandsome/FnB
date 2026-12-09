# TV quảng cáo — nghiệm thu, kế hoạch, rủi ro

Mục lục spec: [`index.md`](index.md).

## 1. Acceptance criteria

Kiểm mặc định bằng build; mục dưới là kiểm tay (selftest chỉ khi Chiến đồng ý).

**Thư viện media**
- [ ] A1. Thêm 3 ảnh + 1 clip mp4 + 1 mp3: file được chép vào `tv-media\` (tên guid), lưới hiện đúng loại, dung lượng, thời lượng; file gốc còn nguyên.
- [ ] A2. Thêm ảnh 8 MB, file `.avi`, clip 600 MB cùng 1 lần với 2 ảnh hợp lệ: báo rõ 3 file bị từ chối và lý do; 2 ảnh hợp lệ vẫn vào.
- [ ] A3. Xóa ảnh đang nằm trong 2 danh sách phát: hỏi, đồng ý → gỡ khỏi cả 2, file bị xóa khỏi thư mục.
- [ ] A4. Xóa tay một file trong `tv-media\`: lưới hiện "Thiếu file"; TV bỏ qua mục đó, không dừng.
- [ ] A5. `tv-config.dat` hỏng → màn mở được với cấu hình rỗng, app không lỗi.

**Danh sách phát**
- [ ] B1. Tạo "Khuyến mãi" gồm ảnh A (5 s), clip B, ảnh C (10 s) + 2 bài nhạc; đổi thứ tự bằng Lên/Xuống và kéo thả; Ghi → mở lại đúng thứ tự.
- [ ] B2. Không xóa/đổi tên được "Mặc định". Xóa danh sách đang gán cho TV → TV về "Mặc định".

**Ghép TV, chiếu**
- [ ] C1. Thêm "TV Sân vườn" (khu vực Sân vườn, danh sách Khuyến mãi), Ghép → quét QR trên Android TV/box → TV hiện "Đã ghép" rồi chiếu A 5 s → B hết clip → C 10 s → lặp lại.
- [ ] C2. Nhạc nền phát khi chiếu ảnh, dừng khi clip có tiếng, phát tiếp sau clip. Trình duyệt chặn âm thanh → có nút "Chạm để bật âm thanh".
- [ ] C3. Đổi thứ tự/chữ chạy ở máy quầy rồi Ghi → TV áp dụng trong ≤ 30 giây + hết mục đang phát.
- [ ] C4. Mục C khung giờ 06:00–10:00: lúc 14:00 TV không chiếu C; đổi giờ máy quầy sang 07:00 → C xuất hiện ở vòng kế.
- [ ] C5. Mọi mục đều ngoài khung giờ → màn chờ logo + tên quán + chữ chạy.
- [ ] C6. Clip 400 MB tua/phát được, không phải tải hết mới chạy (máy chủ trả 206).
- [ ] C7. Hai TV gán 2 danh sách khác nhau chiếu đúng danh sách của mình.

**Trạng thái, thu hồi, IP**
- [ ] D1. Lưới TV hiện Đang mở + mục đang chiếu; tắt TV → sau ~90 giây thành Mất kết nối.
- [ ] D2. Tải lại TV → TV tải lại trang ở lần hỏi kế (≤ 30 giây).
- [ ] D3. Thu hồi → TV hiện "đã bị thu hồi"; Ghép lại TV đã có → token cũ hết hiệu lực, lưới không sinh dòng trùng.
- [ ] D4. Rút mạng máy quầy: TV vẫn lặp các mục đã tải, chấm đỏ; cắm lại tự nối.
- [ ] D5. Đổi IP máy quầy rồi mở app: màn TV quảng cáo cảnh báo IP đổi, nêu IP cũ/mới.
- [ ] D6. Token TV không vào được `/kds/`, `/cd/`, Order từ xa và ngược lại; sai token nhiều lần bị khóa IP tạm.

**Màn hình phụ**
- [ ] E1. Bật "Lúc rảnh chiếu danh sách phát": `/cd/` Chờ chiếu ảnh + clip không tiếng, dải tên quán + câu chào; cửa sổ màn 2 chỉ chiếu ảnh. F11 → Bill như cũ; trả xong → Cảm ơn → về chiếu tiếp.
- [ ] E2. Tắt ô đó → màn hình phụ y như trước khi có spec này.

**Chung**
- [ ] F1. Không mở màn TV quảng cáo, không ghép TV: app, KDS, màn hình phụ, Order từ xa chạy như cũ.
- [ ] F2. Build đạt, `Test-Rules.ps1` ĐẠT, file `.cs` mới ≤ 500 dòng, JS ES5, không SQL trong View, không hard-code màu.

## 2. Kế hoạch implement

Đề xuất giao `agy` **2 đợt**:
- **tv-d1 — dữ liệu + quản trị:** Services `Tv/` (`TvConfig` + `TvConfigStore` file `.dat`, `TvMediaLibrary` chép/xóa/kiểm giới hạn/đọc thời lượng, `TvScheduleRules` lọc khung giờ — hàm thuần), UI `Tv/TvAdminView` (+ `.Devices.cs`, `.Library.cs`, `.Playlists.cs`, hộp sửa TV, hộp khung giờ), mục menu Quản trị + quyền.
- **tv-d2 — máy chủ + trang chiếu + màn hình phụ:** `TvRouter` (`/tv/`, `/tv/api/pair`, `/tv/api/state`, `/tv/media/<id>` có Range 206 + cache), `TvDeviceStore`, `RemoteOrderServer.Tv.cs` (khóa + lockout riêng), `TvWebAssets` + `WebApp/tv/` (`tv.html`, `tv.css`, `tv.js`, có thể tách `tv-player.js`), theo dõi IP đổi, nối màn hình phụ (`/cd/` + cửa sổ chỉ ảnh), ô chọn danh sách phát trong hộp Màn hình phụ.
- Không đổi `DATA.FDB`, không thêm khóa `SCONFIG`. Thêm `EmbeddedResource` web như KDS (đã cho phép trong `Test-AgyScope`).

## 3. Rủi ro

- **R1.** `HttpListener` gửi file lớn + Range: phải stream theo đoạn, không đọc cả file vào bộ nhớ; nhiều TV cùng tải clip lúc mở máy có thể làm chậm máy quầy — giới hạn tốc độ đọc đĩa không làm ở đợt này, ghi nhận.
- **R2.** Trình duyệt TV khác nhau về mp4/codec và tự phát âm thanh: không kiểm hết được; khuyên H.264/AAC, bỏ qua clip lỗi.
- **R3.** IP máy quầy đổi thì TV phải quét lại — kém KZPOS (tự dò). Giảm bằng cảnh báo + hướng dẫn IP cố định (Q1).
- **R4.** Bộ nhớ đệm trình duyệt TV nhỏ: mất mạng lâu có thể chỉ còn vài mục phát được.
- **R5.** Máy quầy tắt/ngủ → mọi TV mất nguồn media. Ghi rõ trong hướng dẫn.

## 4. Câu hỏi mở

- **Q1.** IP đổi: chấp nhận cảnh báo + quét lại + hướng dẫn đặt IP cố định (đề xuất), hay muốn làm thêm cổng/tên máy cố định (vd dùng tên máy Windows thay IP — nhiều TV Android không phân giải được)? [mặc định Claude]
- **Q2.** Giới hạn media ở §3 nghiệp vụ (ảnh 5 MB×100, clip 500 MB×30, nhạc 20 MB×50, tổng 4 GB) có hợp không? [mặc định Claude]
- **Q3.** Cửa sổ màn hình phụ (màn 2) chỉ chiếu ảnh, không chiếu clip (đề xuất), hay chấp nhận thêm thư viện phát video (Windows Media Player COM) để chiếu cả clip?
- **Q4.** TV gắn khu vực bàn chỉ để ghi nhận/lọc (đề xuất), hay muốn sau này nội dung tự đổi theo khu vực (vd khi khu vực có khách)? Đợt này không làm.
- **Q5.** Lịch chiếu theo khung giờ + ngày trong tuần cho từng mục (đề xuất), hay bỏ để đợt đầu gọn hơn?
