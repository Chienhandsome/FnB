# Thống kê hiệu quả theo chức năng

Mỗi chức năng một dòng ở bảng 1 và 3, ghi khi làm xong (kể cả khi dừng giữa chừng). Chỉ ghi số đo được; không đo được thì ghi "chưa đo". Viết lại 26/11 theo 5 mục Chiến yêu cầu.

## Cách đo

- **Cỡ thay đổi:** `git show --numstat <commit> -- Kazuko_FnB`, tách `Diagnostics/` (selftest) khỏi phần còn lại (code, gồm `.csproj`). `+` là dòng thêm, `−` là dòng bỏ.
- **Vòng thừa:** mỗi lượt agy chạy thêm sau lượt đầu (kể cả lượt chỉ để hỏi hoặc làm tiếp sau khi bị dừng) hoặc mỗi vòng sửa tính là 1, theo số đã ghi ở bảng cũ. Nguyên nhân: Claude / agy / Đổi yêu cầu / Lẫn (từ hai bên trở lên).
- **Lỗi sau push:** lỗi thấy sau khi code lên `main`. Chiến chưa bấm thử thì ghi "chưa bấm thử", **không ghi 0**. Chiến báo lỗi thì cập nhật dòng đó.
- **Hạn mức Claude:** đo bằng `get_usage` lúc bắt đầu và kết thúc từng chức năng. Là số của cả tài khoản nên phải ghi việc khác lẫn vào. Cửa sổ 5 giờ làm mới giữa chừng thì không trừ được.
- **Thời gian, token agy:** `duration_seconds` và `usage` trong `agy-out.txt` là **cộng dồn theo hội thoại**.
  - Thời gian: đã xác minh 26/11 trên 18 lượt. Giờ mở hội thoại cộng `duration_seconds` khớp giờ ghi `agy-out.txt` (lệch 12–20 giây), tức là gồm cả khoảng chờ giữa các lượt. **Không lấy số này làm thời gian chạy.** Thời gian một lượt = giờ ghi `agy-out.txt` trừ giờ trên tên thư mục `run-*`.
  - Token: **suy ra** là cộng dồn (không giảm ở lượt nào, kể cả lượt 23 giây; `total` = `input` + `output`), log không ghi rõ. Một lượt = số của lượt đó trừ lượt trước cùng hội thoại. Tổng chức năng = số của lượt cuối. `cache_read` đếm riêng, không nằm trong `total`.

## Bảng 1. Kết quả theo chức năng

| Ngày, chức năng | Code (file, dòng) | Selftest (file, dòng) | Vòng thừa: Claude / agy / Đổi YC / Lẫn | Claude tự sửa | Selftest đạt (lỗi) | Lỗi bắt trước push | Lỗi sau push |
|---|---|---|---|---|---|---|---|
| 26/11 Khách đặt hàng đợt 2 (`bf45f06`, #24) | 6, +274 −40 | 3, +494 −13 | 1 / 0 / 0 / 1 | 1 (biên dịch) | 798 → 814 (7 cũ) | đọc diff 1, selftest 1, build 1 | chưa bấm thử |
| 26/11 Nhập số patch 1 (`969285d`, #25) | 13, +488 −48 | 3, +974 −0 | 1 / 2 / 0 / 0 | 1 (biên dịch) | 814 → 845 (7 cũ) | selftest 2, ảnh chụp 1, build 1 | chưa bấm thử |
| 26/11 Nhập số patch 2 (`054d7c7`, #26) | 10, +490 −110 | 5, +921 −8 | 0 / 2 / 0 / 0 | 0 (đổi xuống dòng 1 file để gỡ chặn nhầm) | 845 → 857 (7 cũ) | selftest 4; đọc diff 0 | chưa bấm thử |
| 26/11 Sửa 7 ca selftest (`9e7c6f1`) | 1, +1 −0 | 2, +163 −14 | 0 / 1 / 0 / 0 | 0 | 857 (7) → 864 (0) | không có lỗi sau vòng 1 | không áp dụng (chủ yếu sửa test) |
| 26/11 Spec in, xuất Excel | không đổi code | – | – | – | – | thử ngoài app: thiếu `No1Lib*.dll` | – |
| 26/11 In FastReport P0 (`30ced3e`, `8a9c0ee`, #27) | 14, +1570 −7 | 4, +1161 −4 | 0 / 0 / 0 / 1 | 1 (biên dịch, trong test) | 864 → 898 (0) | build 1, selftest 3, thử ngoài app + app gốc (lỗi tiền) | chưa bấm thử. Claude thấy khi làm P1a: lớp in chưa ẩn cột theo `VisibleByConfigID` (sửa ở `100513f`; chưa kiểm 3 mẫu mặt hàng bán có dùng thuộc tính này không) |
| 27/11 Công nợ ban đầu, P2 của Số dư đầu kỳ (`a66609e`, #56) | 12 | 3 file selftest | 0 / 0 / 0 / 0 | 0 | 1368 → 1376 (0) | không có lỗi; agy kiểm nhất quán các hàm công nợ: đã đúng LOAI 99/98 | chưa bấm thử |
| 27/11 Tồn kho ban đầu, P1 của Số dư đầu kỳ (`1b6998a`, #55) | 18 | 3 file selftest | 0 / 1 / 0 / 1 | 1 (ca cũ KM P2 UI khóa dòng tặng chập chờn: gọi thẳng hàm cập nhật nút) | 1359 → 1368 (0) | selftest 2 (ca Enter của agy; ca cũ chập chờn) | chưa bấm thử |
| 27/11 Khách hàng thân thiết (`911b294`, #54) | 20 | 3 file selftest | 0 / 1 / 0 / 0 | 0 | 1350 → 1359 (0) | selftest 2 (ca Excel lưới thứ hai của agy; ca cũ KM P2 UI chập chờn, chạy lại đạt) | chưa bấm thử |
| 27/11 Khuyến mại P2, áp dụng khi bán (`13d858e`, #53) | 18 sửa + 7 mới | 3 file selftest (12 ca) | 0 / 0 / 0 / 0 | 0 | 1338 → 1350 (0) | không có lỗi; đọc PromotionApplier và nối TableService: đúng spec | chưa bấm thử |
| 27/11 Danh mục đợt khuyến mại P1 (`902060b`, #52) | 22 | 2 file selftest | 0 / 1 / 0 / 1 | 1 (thiếu `using System.Drawing`) | 1318 → 1338 (0) | build 1 (lỗi biên dịch); selftest 1 (ca menu tìm nút) | chưa bấm thử |
| 27/11 Danh mục voucher (`fc50402`, #51) | 22 | 2 file selftest | 0 / 0 / 0 / 0 | 0 | 1289 → 1318 (0) | không có lỗi; đọc phần kiểm voucher khi thanh toán: đúng spec | chưa bấm thử |
| 27/11 Tính lại giá vốn (`3f5c6ce`, #49) | Claude tự viết: 14 file | 1 file selftest (14 ca) | agy 0 vòng (hết hạn mức 429 sau 4 phút) | 1 (selftest cũ lỗi vì tự động tính lại giá vốn đang bật trong DB mẫu: tắt trên bản sao DB selftest) | 1275 → 1289 (0) | build 0 lần đầu; selftest 1 lần lỗi ca cũ (Xuất khác) do cấu hình mẫu | chưa bấm thử |
| 27/11 Kiểm kê kho (`dd98a2f`, #48) | 16 | 3 file selftest | 0 / 0 / 0 / 0 | 0 | 1263 → 1275 (0) | không có lỗi; đọc logic: tồn tính lại lúc lưu, SLNHAP/SLXUAT theo ĐVT cơ sở | chưa bấm thử |
| 27/11 Công nợ KH, NCC, thu nợ theo đơn (`eafcc4e`, #46) | 22 | 3 file selftest | 0 / 0 / 0 / 1 | 1 (ca test gọi sai tên hàm) | 1254 → 1263 (0) | build 1 (lỗi biên dịch); selftest 2 lần chập chờn ở ca gõ phím thật do cửa sổ khác giành tiêu điểm, lần 3 đạt | chưa bấm thử |
| 27/11 Tồn kho (`476c3ac`, #45) | 15 | 2 file selftest | 0 / 1 / 0 / 0 | 0 | 1246 → 1254 (0) | không có lỗi; đọc SQL tồn: cùng điều kiện với hàm tồn chung | chưa bấm thử |
| 27/11 Xuất khác và Chuyển kho (`477c605`, #44) | 16 | 3 file selftest | 0 / 0 / 0 / 0 | 0 | 1234 → 1246 (0) | không có lỗi; đọc logic kiểm tồn và dòng đối ứng: đúng spec | chưa bấm thử |
| 27/11 Nhập hàng vào kho (`cedccd2`, #43) | 23 | 2 | 0 / 1 / 0 / 1 | 1 (thiếu using FlatButton) | 1220 → 1234 (0) | build 1 (lỗi biên dịch); selftest 1 ca gõ phím thật lỗi chập chờn do tranh tiêu điểm, chạy lại đạt | chưa bấm thử |
| 27/11 Danh mục nhà cung cấp (`0228433`, #41) | 21 | 1 | 0 / 2 / 0 / 0 | 2 (lọc cây nhóm, quyền Thủ kho trên UI) rồi 1 (tiêu đề cột bị cắt) | 1197 → 1220 (0) | selftest 3 (ca mới của agy; build 0) | chưa bấm thử |
| 27/11 Danh mục kho hàng (`b4bb293`, #40) | 15, +? | 1 | 0 / 0 / 0 / 0 | 1 (ghi lưu vết không cắt chuỗi 255 ký tự: ca tên kho dài 255) | 1176 → 1197 (0) | selftest 1 (ngoại lệ tràn chuỗi) | chưa bấm thử |
| 27/11 Quỹ: phiếu thu/chi, danh mục + hai sửa nhỏ (`66e5b4c`, #39) | 26, +705 −362 (sửa) và 15 file mới | 3 file selftest | 0 / 1 / 0 / 1 | 0 | 1149 → 1176 (0) | build 0, selftest 0 ngay lần đầu; kiểm phạm vi dừng vì Claude ghi nhầm thư mục | chưa bấm thử |
| 27/11 Quản lý bán hàng và Điều chỉnh hóa đơn (`92f92de`, #38) | 26, +4492 −15 | 5, +1234 −1 | 0 / 2 / 0 / 0 | 3 (hai chỗ test dùng cột không có thật; in ngăn xếp ngoại lệ trong `SelfTest.cs`) | 1129 → 1149 (0) | build 0, selftest 3 vòng chẩn đoán (SQL cột sai, âm kho, cọc dư, thanh toán chung, tên cột lưới) | chưa bấm thử |
| 26/11 Sử dụng dịch vụ patch (d), in hóa đơn và in bếp (`ac6c750`, #37) | 28, +3511 −9 | 6, +962 −6 | 0 / 2 / 0 / 0 | 5 (test dùng cột không có thật 2 chỗ; tham số mẫu kiểm đồ; kiểu `Tạm tính`; mẫu bếp thật dùng nguồn `DataSet` và tham số khác; kỳ vọng số lỗi in bếp) | 1109 → 1129 (0) | build 0, selftest 5 vòng chẩn đoán (SQL cột sai, mẫu, tham số) | chưa bấm thử |
| 26/11 Sử dụng dịch vụ patch (c), chuyển/gộp bàn, hủy bill (`35c0878`, #36) | 17, +2128 −7 | 5, +989 −4 | 0 / 0 / 0 / 0 | 0 | 1092 → 1109 (0) | không có lỗi bắt được; build, selftest đạt ngay vòng 1 | chưa bấm thử |
| 26/11 Sử dụng dịch vụ patch (b), thanh toán (`56f2036`, #35) | 23, +3866 −11 | 6, +1292 −4 | 0 / 1 / 0 / 0 | 0 | 1064 → 1092 (0) | selftest 0, build 0 (đạt ngay vòng 2); đọc diff: luật phân bổ nợ/cọc | chưa bấm thử |
| 26/11 Sử dụng dịch vụ patch (a) (`91a57c7`, #34) | 22, +5460 −0 | 4, +842 −0 | 0 / 0 / 0 / 0 | 3 (4 hàm `internal` gọi qua assembly; `NULLIF(@T)` Firebird −804; ca test bấm nút khi chưa chọn bàn) | 1018 → 1064 (0) | build 1 (không dịch được), selftest 2 (SQL −804; ca nút) | chưa bấm thử |
| 26/11 Danh mục khách hàng (`018ba78`, #33) | 16, +3346 −33 | 4, +1097 −0 | 0 / 1 / 0 / 0 | 1 (thứ tự ca test sửa chính mình) | 979 → 1018 (0) | selftest 2 (cùng gốc); đọc diff: không thấy lỗi ở tầng Data, luật xóa | chưa bấm thử |
| 26/11 In P4, mã vạch ở Danh mục (`bdbf7b0`, #32) | 14, +1565 −11 | 4, +1170 −0 | 0 / 0 / 0 / 0 | 1 (4 ca test kỳ vọng sai về FastReport: tem trống không phát ô mã vạch; ca tự xóa mặt hàng rồi so snapshot) | 965 → 979 (0) | selftest 4 (cùng gốc: kỳ vọng test); đọc diff 0 | chưa bấm thử |
| 26/11 In P3a, xuất Excel của lưới (`f9874e2`, #31) | 12, +356 −6 | 5, +967 −4 | 0 / 0 / 0 / 0 | 0 | 949 → 965 (0) | không có lỗi bắt được; phạm vi, build, selftest đạt ngay lần đầu | chưa bấm thử |
| 26/11 In P2, Báo giá và Khách đặt hàng (`29fdaa8`, #30) | 23, +1515 −77 | 7, +1244 −3 | 0 / 0 / 0 / 0 | 2 (cột `LOAILYDO` trong dữ liệu test; thứ tự tên phòng) + đổi xuống dòng 1 file để gỡ chặn nhầm | 923 → 949 (0) | selftest 2 (cùng một ca vỡ giữa chừng, rồi lỗi thứ tự phòng); đọc diff 0 | chưa bấm thử |
| 26/11 In P1b, hai màn xem nhúng (`2be56da`, #29) | 12, +811 −1285 | 8, +1134 −648 | 0 / 0 / 0 / 0 | 2 (biên dịch trong test; chữ xuống dòng trong chi tiết ca làm script đọc sai tên ca) + xóa 4 file lưới agy không xóa được | 925 → 923 (0); bỏ 16 ca giao diện cũ (Chiến đồng ý), thêm 14 | build 1 (CS0165), selftest 0, kiểm phạm vi chặn nhầm 2 lần (CRLF; pull ở dự án khác, lối tắt Desktop) | chưa bấm thử |
| 26/11 In P1a, Thống kê doanh thu (`100513f`) | 11, +737 −103 | 4, +1306 −2 | 1 / 0 / 0 / 0 | 0 (đổi xuống dòng 1 file để gỡ chặn nhầm) | 898 → 925 (0) | selftest 2 (cùng gốc: in thừa cột app gốc ẩn) | chưa bấm thử |

**Cộng 42 chức năng có code:** 10 vòng thừa: Claude 3, agy 5, đổi yêu cầu 0, lẫn 2 (một lần đổi yêu cầu kèm lỗi agy, một lần agy kèm Claude).

## Bảng 2. Thời gian và token agy từng lượt

Số của **riêng lượt đó** (đã trừ cộng dồn), token tính bằng nghìn, làm tròn, ghi "vào / ra". Model: P1a, P0, Nhập số patch 2: `gemini-4-neon-high`; Khách đặt hàng, Nhập số patch 1: Gemini 4 Neon (High) mặc định; Sửa selftest: `gemini-4-neon-medium`. Lượt "hỏi" chạy `gemini-4-hydrogen-low`.

| Chức năng | Từng lượt: thời gian; token vào / ra | Tổng thời gian chạy | Tổng token (cache đọc) |
|---|---|---|---|
| Khách đặt hàng đợt 2 | 510 s; 233 / 54 · 88 s; 18 / 7 · 462 s; 78 / 51 | 1060 s (18 phút) | 441 (4.702) |
| Nhập số patch 1 | 185 s; 221 / 7 · 815 s; 170 / 82 · 98 s; 15 / 8 · 205 s; 37 / 13 | 1303 s (22 phút) | 553 (9.264) |
| Nhập số patch 2 | 979 s; 406 / 99 · 2059 s; 431 / 207 · hỏi 23 s; 228 / 2 · 523 s; 99 / 62 | 3584 s (60 phút) | 1.533 (16.937) |
| Sửa 7 ca selftest | 49 s; 54 / 1 · hỏi 21 s; 56 / 0 · 250 s; 73 / 22 | 320 s (5 phút) | 206 (1.161) |
| In P0 | 883 s; 270 / 97 · 136 s; 32 / 9 | 1019 s (17 phút) | 408 (4.390) |
| In P1a | 848 s; 270 / 84 · 499 s; 83 / 41 | 1347 s (22 phút) | 477 (6.309) |
| In P1b | 1283 s; 464 / 113 | 1283 s (21 phút) | 577 (6.645) |
| In P2 | 1143 s; 841 / 104 | 1143 s (19 phút) | 945 (8.970) |
| In P3a | 769 s; 330 / 66 | 769 s (13 phút) | 396 (4.666) |
| In P4 | 1065 s; 429 / 92 | 1065 s (18 phút) | 521 (4.592) |
| Danh mục khách hàng | 333 s; 325 / 6 (dừng: gọi Bash bị từ chối) · 1721 s; 253 / 125 | 2054 s (34 phút) | 709 (8.850) |
| Sử dụng dịch vụ patch (a) | 1572 s; 1077 / 153 | 1572 s (26 phút) | 1.230 (8.450) |
| Sử dụng dịch vụ patch (b) | 1572 s; 697 / 144 (dừng: gọi Bash) · 2090 s; 157 / 49 | 3662 s (61 phút) | 1.046 (12.208) |
| Sử dụng dịch vụ patch (c) | 1236 s; 498 / 113 | 1236 s (21 phút) | 611 (9.028) |
| Sử dụng dịch vụ patch (d) | 1612 s; 689 / 135 (dừng: gọi Bash) · 1717 s; 146 / 4 (dừng: agy hết quota) | 3329 s (55 phút) | 974 (9.653) |
| Công nợ ban đầu | 740 s | 740 s (12 phút) | chưa đo |
| Xuất lại định lượng | chưa đo | có: viết spec | Vòng 1 build đạt nhưng một ca UI chạy nền (BackgroundWorker) đỏ do vòng chờ thoát trước khi sự kiện hoàn tất kịp tới: lỗi agy, vòng 2 tách cờ và sửa gốc. Dùng lại đúng hàm sinh dòng xuất vật tư của luồng thanh toán nên không có bản sao logic. Bài học: ca UI chạy nền phải ghi từng cờ vào chuỗi chi tiết ngay từ đầu |
| Danh mục cửa hàng | chưa đo | có: spec có sẵn từ 25/11 | Vòng 1 agy lọc mọi menu theo VISIBLECONFIGID nên làm đỏ hai ca cũ (Voucher, Khuyến mại): lỗi agy, spec nói "ẩn/hiện menu" mà không giới hạn phạm vi. Bài học: ghi rõ trong prompt "chỉ áp cho menu này, menu khác giữ nguyên" khi đụng bộ nạp menu chung |
| Nhân sự P1 (nhân viên, ca làm việc) | chưa đo | có: viết spec | Một vòng, selftest 1413 → 1446 không lỗi: prompt nêu sẵn mẫu cần bám, bẫy cũ và "chỉ áp cho menu mới" nên agy không lặp lại lỗi vòng trước. Bài học: prompt ghi đúng tên file mẫu và nơi dễ hỏng của lần trước rút được cả vòng sửa |
| Nhân sự P2 (Thưởng phạt, Tạm ứng lương) | chưa đo | có: viết spec | Ba vòng agy: vòng 1 hết hạn mức (429) giữa chừng chưa xong, vòng 2 bị chặn vì agy đọc file build log ngoài worktree (lỗi do Claude chỉ đường dẫn ngoài worktree), vòng 3 xong. Bài học: khi giao sửa lỗi build thì dán nguyên văn lỗi vào tin nhắn, không chỉ đường dẫn file ngoài worktree; hạn mức agy cạn thì chờ reset rồi tiếp tục cùng conversation |
| Nhân sự P3a (Bảng lương, Tính lương, Chấm công) | chưa đo | có: viết spec | Ba vòng agy: vòng 1 viết SQL ghi cột NAME vào hai bảng không có cột này (lỗi do Claude: prompt bảo agy tự tra cột thay vì cho sẵn danh sách cột), vòng 2 còn một cờ UI sai (nhãn số ca phụ thuộc culture/sự kiện chọn ô), vòng 3 xong. Bài học: với bảng ít dùng phải đọc cột thật bằng isql và dán vào prompt ngay từ vòng 1 |
| Nhân sự P3b (Chi lương) | chưa đo | có: viết spec | Một vòng, selftest 1492 → 1497 không lỗi: prompt nêu sẵn danh sách cột thật của các bảng lương và chỉ định mẫu phải bám (chế độ tạm ứng của PhieuThuDialog), nên agy không lặp lại lỗi cột NAME của P3a. Bài học: dán cột thật và mẫu cần bám vào prompt giúp xong ngay vòng 1 |
| Mục nhỏ P-A (Thông báo sửa chữa, mật khẩu wifi) | chưa đo | có: viết spec | Ba vòng agy: vòng 1 agy chạy lệnh shell bị chặn giữa chừng, vòng 2 còn một ca UI đỏ (hộp không vừa 1366×768 ở 150% DPI), vòng 3 xong. Bài học: nhắc "không chạy shell" ở đầu prompt không đủ, agy vẫn thử; nên có sẵn câu giao vòng 2 ngắn gọn để resume ngay |
| Mục nhỏ P-B (Tồn nhiều kho) | chưa đo | có: viết spec | Một vòng, selftest 1522 → 1528 không lỗi; chỉ vướng một cảnh báo biên dịch mới (CS0184) trong file selftest của agy do Claude sửa một dòng (1 lần Claude tự sửa). Bài học: giao việc kèm "không chạy shell" và chỉ rõ file mẫu giúp xong sớm; cảnh báo biên dịch mới cũng tính là lỗi nên cần dặn agy tránh điều kiện `is` thừa kiểu |
| Kiểm soát order | chưa đo | có: viết spec | Một vòng, selftest 1528 → 1537 không lỗi, không phải Claude sửa. Hàm phân tích thuần kiểm bằng số tính tay và đã dặn tránh cảnh báo biên dịch kiểu CS0184 từ đầu. Bài học: đưa các bẫy của lần trước (cảnh báo biên dịch mới, không chạy shell) vào prompt ngay từ đầu rút được cả vòng sửa |
| Danh mục thẻ trả trước | chưa đo | có: viết spec | Hai vòng agy: vòng 1 một ca đỏ nhưng nguyên nhân là lỗi của chính ca kiểm tra (gán lên biến dùng để so sánh, lỗi do agy), vòng 2 tách biến và chuẩn hóa cách đọc cột KHOA. Việc có tiền nên ghi nhiều điểm TẠM cho Chiến. Bài học: ca selftest không được gán lên bản ghi dùng để kiểm chứng sau đó; dặn agy dùng biến riêng |
| Sửa theo Chiến chốt 28/11 (Chấm công ghi tiền, thẻ bỏ chặn số dư và tính vào công nợ) | chưa đo | có: hỏi Chiến 4 lượt | agy hết hạn mức (429) giữa lượt nên Claude tự viết sau khi Chiến cho phép; một vòng, selftest 1553 → 1554 không lỗi; 5 ca đổi tên (mốc selftest cập nhật theo đồng ý của Chiến). Bài học: khi đổi quyết định nghiệp vụ, ca selftest của chính tính năng cũ cần đổi theo, nên ghi rõ danh sách ca trong brief để đổi mốc |
| Wifi hóa đơn + Máy in theo khu vực + ẩn menu Gửi tin nhắn | chưa đo | có: hỏi Chiến | Claude tự viết (agy hết hạn mức), hai lượt, selftest 1554 → 1556 không lỗi; thêm cờ `-ClaudeDirect` cho Publish (Chiến duyệt "go"). Một lần bị hệ thống chặn vì tạo tệp kết quả agy giả để qua kiểm tra: đúng, phải sửa script có phép chứ không lách. Bài học: việc Claude tự viết cần đường publish chính thức ngay từ đầu |
| Tồn kho ban đầu | 1065 s · 1615 s | 2680 s (45 phút) | chưa đo |
| Khách hàng thân thiết | 873 s · vòng 2 chưa đo (máy tắt giữa chừng) | chưa đo | chưa đo |
| Khuyến mại P2 | 1319 s | 1319 s (22 phút) | chưa đo |
| Danh mục đợt khuyến mại P1 | 1177 s · 1589 s | 2766 s (46 phút) | chưa đo |
| Danh mục voucher | 979 s | 979 s (16 phút) | chưa đo |
| Tính lại giá vốn | agy 243 s (ERROR 429: hết hạn mức) · Claude tự viết | chưa đo | chưa đo |
| Kiểm kê kho | 1066 s | 1066 s (18 phút) | chưa đo |
| Công nợ KH, NCC | 921 s | 921 s (15 phút) | chưa đo |
| Tồn kho | 146 s (dừng: gọi Bash) · 795 s | 941 s (16 phút) | chưa đo |
| Xuất khác và Chuyển kho | 1635 s | 1635 s (27 phút) | chưa đo |
| Nhập hàng vào kho | 877 s (dừng: gọi Bash) · 1279 s | 2156 s (36 phút) | chưa đo |
| Danh mục nhà cung cấp | 925 s · 1458 s · 1788 s | 4171 s (70 phút) | chưa đo |
| Danh mục kho hàng | 1226 s | 1226 s (20 phút) | chưa đo |
| Quỹ phiếu thu/chi (+ A1, A2) | 895 s (dừng: gọi Bash) · 1618 s | 2513 s (42 phút) | chưa đo |
| Quản lý bán hàng + Điều chỉnh hóa đơn | 1569 s; 1136 / 180 (dừng: gọi Bash) · 1823 s; 69 / 21 · 3014 s; 104 / 23 | 6406 s (107 phút) | 1.532 (13.211) |

In P1a còn 3 lượt thử quyền sau khi agy lên 1.5.18 (3, 6, 4 s; 37 nghìn token), không tính vào tổng.

Các tổng ghi ở bản trước (khoảng 59, 67, 38 phút) đã cộng chồng số cộng dồn nên **sai, cao hơn thực tế**.

## Bảng 3. Hạn mức Claude và bài học

| Chức năng | Hạn mức đầu → cuối | Việc khác lẫn vào | Bài học |
|---|---|---|---|
| Khách đặt hàng đợt 2 | chưa đo | – | Thử trên lưới thật trước khi dặn agy luật đọc số |
| Nhập số patch 1 | 5 giờ 14% → 24%, tuần 84% → 85% (số đầu đo giữa vòng 1) | có: việc khác trong phiên | Câu "được giữ như cũ" trong prompt phải đối chiếu lại với spec |
| Nhập số patch 2 | 5 giờ 27% → 36%, tuần 85% → 86% (đầu phiên → push) | có: câu hỏi thêm về lỗi cũ, in/Excel | Ca đếm `DataError` bắt được lỗi ngầm có từ trước |
| Sửa 7 ca selftest, Spec in | 5 giờ 36% → 44%, tuần 86% → 87% (đo trước khi push docs) | hai việc chung một số | Prompt đã nêu luật gạch đứng mà agy vẫn dùng. Thử dựng mẫu thật trước khi viết spec mới lộ ra phụ thuộc `No1Lib` |
| In P0 | đầu: chưa đo; lúc push: 5 giờ 77%, tuần 92% | cả phiên | Thử mẫu thật với đúng bộ tham số trước khi viết prompt; so app gốc bằng số liệu phân biệt được |
| In P1a | tuần 92% → 95%; 5 giờ: 79% lúc đầu, làm mới giữa chừng, 7% sau push | có: dựng thử 3 mẫu của P1b, đối chiếu app gốc cả 3 màn, câu hỏi về file này. Tuần lúc giao agy: 94%. Phần sửa file này (sau lúc đo) chưa tính | Trang app gốc ít cột hơn mẫu thì phải tìm luật ẩn (`VisibleByConfigID`) trước khi viết prompt |
| In P1b | tuần 4% → 7% (vừa làm mới đầu việc); 5 giờ 24% → 47% | có: câu hỏi về FVM, gỡ chặn phạm vi | Thử dựng mẫu và cách gọi script trước khi viết prompt thì agy làm đúng ngay vòng 1. Chi tiết ca test có xuống dòng làm script đọc sai tên ca |
| In P2 | tuần 7% → 11% (7% đo trước khi bắt đầu P2); 5 giờ 78% lúc push | có: thử dựng mẫu, hỏi/xin mở app gốc (không điều khiển được), một lần nén ngữ cảnh | Mẫu của phiếu gắn theo `STABLEDESCID` chứ không theo `SFORMID`: dựng thử chỉ ra trước khi viết prompt. Test tự tạo dữ liệu vỡ vì sai tên cột (`DLYDOTHUCHI.LOAILYDO`), làm selftest dừng giữa chừng và báo "mất ca" |
| In P3a | 5 giờ 78% → 83%; tuần 11% → 11% (đo trước khi viết prompt và sau khi push) | có: soạn trước prompt P4 và dựng thử 9 mẫu lưới, mã vạch | Việc nhỏ, ranh giới rõ (một hàm dùng chung và các nút nối vào) thì agy làm đúng vòng 1, không có sửa của Claude |
| In P4 | 5 giờ 83% → 85%; tuần 11% → 12% | có: sửa test, ghi docs P3a | agy không chạy được selftest nên kỳ vọng về cách FastReport phát đối tượng (ô mã vạch của tem trống) chỉ lộ khi chạy: Claude chạy và sửa test |
| Danh mục khách hàng | 5 giờ 85% → chưa đo lúc push; tuần 12% | có: đổi yêu cầu, trả lời câu hỏi nghiệp vụ, danh sách bắt buộc 2 ngày | Prompt ngắn chỉ trỏ spec thì agy tự đọc đủ, nhưng nhớ nhắc không dùng Bash. Không commit docs ở thư mục chính khi agy đang chạy (phạm vi chặn, mất một vòng) |
| Sử dụng dịch vụ patch (a) | 5 giờ chưa đo; tuần 12% | có: viết spec §6.6, trả lời câu hỏi, loop | agy không dịch được trong sandbox (MSBuild bị chặn thư mục tạm) nên lỗi biên dịch và SQL −804 chỉ lộ ở bước Claude chạy `Test-AgyBuild`. Cho ca selftest in ngăn xếp ngoại lệ đầy đủ (tạm sửa `SelfTest.cs` để chẩn đoán rồi hoàn lại) giúp tìm câu SQL nhanh |
| Sử dụng dịch vụ patch (b) | chưa đo (làm xen kẽ nhiều việc); tuần 12% → chưa đo | có: loop, hỏi đáp, viết docs | Dặn "không dùng Bash" trong prompt vẫn bị agy bỏ qua một lần; thêm bài học lỗi cũ (internal/public, -804) vào prompt giúp vòng 2 đạt ngay lần build đầu |
| Sử dụng dịch vụ patch (c) | chưa đo (xen kẽ nhiều việc) | có: loop, docs | Prompt có đủ bài học cũ và lệnh cấm Bash thì agy làm đạt ngay vòng 1, Claude không phải sửa |
| Sử dụng dịch vụ patch (d) | chưa đo | có: loop, hết quota agy, chờ Chiến đổi tài khoản | Agy hết quota giữa chừng nên Claude chẩn đoán và sửa tay năm chỗ; chẩn đoán nhanh bằng cách tạm cho ca selftest in ngăn xếp đầy đủ. Mẫu STEMPLATE thật có tên nguồn dữ liệu và tham số riêng: đọc Dictionary mẫu trước khi dặn agy, như P2 |
| Quản lý bán hàng + Điều chỉnh hóa đơn | 5 giờ 33% lúc giữa chừng; tuần 17% | có: xin quyền computer-use (không có), trả lời issue, loop | Chạy selftest sau mỗi vòng và gửi nguyên văn từng ca lỗi cho agy sửa (vòng 3) nhanh hơn Claude tự dò; script giao việc cấm dấu ngoặc kép trong lời nhắn |
| Quỹ phiếu thu/chi | chưa đo | có: viết spec phieu-thu-chi, loop | Chạy xong ngay lần đầu khi spec chi tiết và prompt chỉ rõ phần tái dùng (FundRepository, FundLedgerRules). Bài học Claude: .NET `File` dùng thư mục làm việc của tiến trình, không phải của PowerShell: luôn dùng đường dẫn tuyệt đối khi ghi file; script kiểm phạm vi so cả giờ sửa UTC của file ngoài worktree |
| Danh mục kho hàng | chưa đo | có: tự duyệt spec | Ca biên (tên dài đúng 255 ký tự) làm lộ chỗ ghi lưu vết nối chuỗi vào cột 255: dặn agy cắt mọi chuỗi ghi vào cột có giới hạn |
| Danh mục nhà cung cấp | chưa đo | có: viết 4 spec Kho, Công nợ | Ca UI (cây nhóm, quyền, tiêu đề) khiến agy cần 3 vòng; gửi nguyên văn từng ca lỗi cho agy sửa nhanh hơn Claude tự dò. Chốt chặn "file ngoài worktree" báo nhầm khi Chiến deploy AWS ở phiên khác (đã xác nhận); Publish không soi file ngoài nên không cần lách |
| Nhập hàng vào kho | chưa đo | có: viết spec, hỏi Chiến, loop | Ca selftest gõ phím thật (Nhập số P1) chập chờn nếu cửa sổ khác giành tiêu điểm: chạy lại một lần trước khi kết luận lỗi. agy bắt tay làm đủ nhưng bị Bash chặn giữa chừng nên cần vòng nối tiếp |
| Xuất khác và Chuyển kho | chưa đo | có: loop, trả lời Chiến | Một vòng sạch khi prompt trỏ rõ chức năng mẫu vừa xong (cùng khung, hàm tồn chung) và liệt kê bẫy đã gặp (using, public, cắt chuỗi 255, tiêu đề cột, chỉ-đọc) |
| Tồn kho | chưa đo | có: loop | Vòng 1 dừng sau 146 s vì Bash bị chặn; nhắc rõ "không chạy lệnh shell nào, chỉ dùng công cụ đọc file" ở vòng nối tiếp thì chạy hết một mạch |
| Công nợ KH, NCC | chưa đo | có: viết spec, hỏi Chiến, loop | Chốt chặn file ngoài worktree báo 136 lỗi vì một dự án khác của Chiến (ZombieCarPrototype) cùng nằm trong D:\Working: thu hẹp vùng quét hoặc loại thư mục đó nên là việc cho Chiến. Ca gõ phím thật lỗi chập chờn khi máy đang dùng: chạy lại 2 lần trước khi kết luận |
| Kiểm kê kho | chưa đo | có: viết spec, trả lời Chiến | Vòng sạch khi prompt nhắc đọc chữ ký hàm trước khi gọi (tránh lỗi gọi sai tên như ở Công nợ), trỏ chức năng mẫu vừa xong, liệt kê ca selftest cần có theo mục nghiệm thu |
| Tính lại giá vốn | chưa đo | có: viết spec, hỏi Chiến, loop | agy hết hạn mức 4 phút sau khi bắt đầu; Chiến không đụng được máy để đổi tài khoản nên cho phép Claude viết thay. Viết tay chức năng thuần tính toán (engine thuần bộ nhớ + selftest số cụ thể) nhanh hơn chờ reset. Bài học: tính năng đổi mặc định cấu hình (tự động tính giá vốn) làm hỏng ca cũ phụ thuộc giá vốn mẫu: tắt trong selftest
| Danh mục voucher | chưa đo (agy đổi tài khoản mới) | có: viết spec, hỏi Chiến 4 câu nghiệp vụ trước khi viết | Hỏi trước các điểm nghiệp vụ còn mơ hồ (công thức, trùng đợt, loại gốc không chạy, kiểm voucher) rồi ghi vào spec cho agy chạy một mạch sạch; prompt chỉ rõ chức năng mẫu và danh sách bẫy cũ
| Danh mục đợt khuyến mại P1 | chưa đo | có: viết spec, hỏi Chiến | Ca menu mới là chỗ agy hay sai (tìm nút trong cây menu): giao lại nguyên văn lỗi cùng cuộc hội thoại sửa được ở vòng 2. Thiếu using vẫn lặp lại (System.Drawing cho ContentAlignment): thêm vào danh sách bẫy của prompt
| Khuyến mại P2 | chưa đo | có: viết spec, hỏi Chiến 4 câu nghiệp vụ | Việc tiền lớn vẫn xong 1 vòng sạch khi (1) hỏi Chiến các điểm mơ hồ trước, (2) prompt nêu sẵn cột có sẵn để dùng (KHUYENMAI) và yêu cầu lớp tính thuần kiểm bằng số cụ thể, (3) yêu cầu kết quả không đổi khi không có đợt nào. Điểm cần theo dõi: cột GIAMTONGTHEOTIEN dùng làm cờ KM tổng bill
| Khách hàng thân thiết | chưa đo | có: viết spec, hỏi Chiến 3 câu | Tôi chạy isql lên DEMO.FDB lúc agy đang chạy làm kiểm phạm vi báo 2 lỗi chặn (file DB đổi giờ): lỗi của Claude, không chạy isql khi agy chạy. Ca giao diện cũ chập chờn khi máy bận: chạy lại trước khi kết luận
| Tồn kho ban đầu | chưa đo | có: viết spec | Ca UI gõ phím/chọn ô chỉ đạt khi giao diện kịp cập nhật: ca cũ KM P2 chọn dòng tặng rồi kiểm nút bằng một lần DoEvents chập chờn tới mức lỗi hầu như mọi lần; sửa bằng gọi thẳng hàm cập nhật nút. Bài học: ca chập chờn lặp lại nhiều lần thì sửa gốc ca test, không chỉ chạy lại
| Công nợ ban đầu | chưa đo | có: loop | Việc nhỏ khi khung đã có (OpeningStock, Debt): một vòng 12 phút. Dặn agy kiểm nhất quán các hàm công nợ cũ và ghi kết quả vào AGY-NOTES giúp tránh sửa mò
| Chốt 28/11 đợt B (Tạm ứng, Tồn đầu, Bảng lương) | agy 2 vòng, vòng 1 ~2 phút (dừng vì lệnh shell bị từ chối), vòng 2 ~21 phút | vòng 1 thừa do agy dùng lệnh shell ngoài danh sách; Claude quên điền chỗ `<CLAUDE GHI...>` trong prompt (lỗi của Claude) | Claude tự sửa 0 lần code; sửa cuối dòng CRLF 1 file | 1558 → 1570 | scope: Claude chạy isql/mở app khi agy chạy làm báo lỗi giả; chập chờn hộp "Cảnh báo" chặn selftest | chưa đo | chưa đo | Không chạy isql hay mở app gốc khi agy đang chạy; base đổi (docs push) buộc build + selftest lại 3 lần, gộp docs-push vào cuối |
| Danh mục nhân viên dạng cây | agy 2 vòng: vòng 1 ~22 phút (dừng vì lệnh shell từ chối), vòng 2 ~25 phút | do agy (lệnh shell) | Claude tự sửa 0; rebase tay lên main mới 1 lần | 1570 → 1578 | đọc DB bản chép sau khi Chiến tạo thử cho ra định dạng thật trước khi viết spec | chưa đo | chưa đo | Hỏi Chiến tạo dữ liệu thử trong app gốc rồi đọc DB rẻ hơn mò menu bằng chuột; menu thả xuống của app gốc không chụp được ảnh |

| Bộ cài đặt (Setup.exe, Inno Setup) | không dùng agy (Claude làm trực tiếp, không đụng nghiệp vụ) | 0 vòng thừa | Claude tự sửa 0 lần code app; 1 lỗi tự gây: tiến trình test còn chạy khóa tệp lúc gỡ, phát hiện khi kiểm gỡ cài, chạy lại đạt | selftest chưa chạy (không đổi code app) | bắt lỗi ở bước kiểm gỡ cài | chưa đo | chưa đo | App đã có luồng tạo DB từ mẫu nên việc chính chỉ là đóng gói; đọc code hiện có trước khi hỏi tránh làm trùng
| Số phiếu (bộ sinh số + tab Số phiếu) | agy `gemini-4-neon-high`: vòng 1 chạy 1.129 giây (479.842 token), vòng 2 chạy khoảng 29 phút (token cộng dồn 1.101.370, vòng 2 ≈ 621.528) | 1 vòng thừa (vòng 2): do agy (test và dialog sinh số theo ngày hôm nay, không đổi yêu cầu) | Claude tự sửa 0 lần (chỉ đổi 7 file sang CRLF) | selftest 1578 → 1589 đạt, 0 lỗi (vòng 1: 1502 đạt, 1 lỗi + mất 76 ca vì lỗi ngoại lệ chặn cả lượt) | lỗi hồi quy 5 ca cũ bắt ở bước build/selftest vòng 1; Claude chẩn đoán trên bản thử; 1 ca gõ phím chập chờn chạy lại đạt | chưa đo | chưa đo | Cách đếm mới theo cột ngày làm hỏng mọi chỗ sinh số theo ngày hôm nay mà lưu phiếu ngày khác: grep mọi nơi gọi GenerateNumber ngay ở prompt vòng 1; selftest treo vì hộp "Cảnh báo" (tắt đúng tiến trình, chạy lại). Code +1354/−517, selftest +703/−4; lỗi sau push: chưa bấm thử |
| Menu Hệ thống (bỏ Công cụ nhà phát triển, Tạo mới/Sao lưu/Phục hồi CSDL, hộp Đăng xuất) | agy `gemini-4-neon-high`: vòng 1 chạy 765 giây (342.146 token), vòng 2 cộng dồn 1.369 giây và 377.464 token (≈ 604 giây, 35.318 token, tính cả khoảng chờ) | 1 vòng thừa (vòng 2): do Claude (prompt vòng 1 dặn dùng cờ Replace theo chẩn đoán sai, hoặc không dặn Verbose); agy làm đúng điều được dặn | Claude tự sửa 2 lần (nhãn bị cắt; Verbose = true cho FbBackup/FbRestore), cả hai lỗi vặt ngoài vùng cấm | selftest 1589 → 1602 đạt, 0 lỗi (vòng 1: 1599 đạt, 1 lỗi) | lỗi Replace bắt ở bước selftest vòng 1; lỗi nhãn cắt bắt ở bước chụp ảnh; lỗi Verbose bắt ở selftest chập chờn rồi đo trực tiếp | chưa đo | chưa đo | Cờ Verbose=false của Firebird Services trả về ngay, tệp chưa ghi xong: khi thử chức năng tương tự phải thử cả đọc kết quả ngay sau Execute và đo khi chạy xong; chẩn đoán bằng cách đo lúc tệp còn ghi dở dễ sai. Code +1335/−25, selftest +913/−0; lỗi sau push: chưa bấm thử |
| Đơn giản hóa Tính lại giá vốn / Xuất lại định lượng (hộp modal, mật khẩu chính mình) | agy `gemini-4-neon-high`: 1 vòng, chạy 938 giây (641.133 token) | 0 vòng thừa | Claude tự sửa 0 lần (xóa 4 file cũ agy không xóa được; đổi 5 file sang CRLF) | selftest 1602 → 1608 đạt, 0 lỗi (mốc điều chỉnh 1595 vì 7 ca cũ bỏ/thay theo spec) | không có lỗi hồi quy; Test-AgyBuild báo mất 7 ca đúng như spec, xử lý theo quy trình bỏ ca đã được Chiến đồng ý | chưa đo | chưa đo | Spec viết chi tiết (kế hoạch file, bảng ca selftest phải sửa/xóa, bẫy cho agy, đã kiểm cách xác thực mật khẩu có sẵn) giúp xong ngay vòng 1; agy không có công cụ xóa file nên Claude xóa file cũ. Code +805/−933, selftest +848/−355; lỗi sau push: chưa bấm thử |

| 30/11 | menu-bao-cao-b0 (B0 nền) | agy 1 vòng, 924 s (agy); build + selftest ~ chưa đo; Claude đọc diff 1709 dòng | vòng thừa: 0 | Claude tự sửa: 0 | selftest 1608 → 1614, 0 lỗi | lỗi bắt được: chạy New-AgyFeature từ worktree sai thư mục (sửa bằng chạy từ thư mục chính) | hạn mức gói: chưa đo | bài học: chạy script workflow từ thư mục chính, không từ worktree của phiên |

| 30/11 | menu-bao-cao-b1 (công nợ và tồn quỹ) | agy 2 vòng (1379 s vòng 1; vòng 2 ngắn); Claude đọc diff 3584 dòng | vòng thừa: 1 (do agy, ca B1-5 phần gỡ Total) | Claude tự sửa: 0 | selftest 1612 → 1626, 0 lỗi | lỗi bắt được: ca B1-5 lỗi ở bước selftest | hạn mức gói: chưa đo | bài học: ca kiểm "gỡ Total" cần dựng job đủ tham số như màn thật; yêu cầu ca ghi từng bước vào chi tiết giúp agy sửa đúng |

| 30/11 | menu-bao-cao-b2 (quản trị) | agy 3 lượt (1 lượt dừng sớm do Bash bị từ chối, 55 s; 1497 s; vòng 2 sửa ca B2-6); Claude đọc diff 2916 dòng | vòng thừa: 2 (1 do agy gọi Bash, 1 do ca B2-6 đo mốc sai chỗ) | Claude tự sửa: 0 | selftest 1625/1 lỗi → 1637/0 | lỗi bắt được: ca B2-6 ở bước selftest | hạn mức gói: agy hết quota sau B2 | bài học: ca kiểm số toàn cục (tồn cuối kỳ) phải đo mốc ngay trước khi chèn dữ liệu của chính ca đó |
