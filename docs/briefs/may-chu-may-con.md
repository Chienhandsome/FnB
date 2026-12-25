# Brief: 1 máy chủ, nhiều máy con

Spec `docs/specs/may-chu-may-con/` (duyệt 24/12). Đã lên main: đợt 0 `008f911`, đợt 1 `b5de078`, đợt 2 `5026aa2`. **Đợt 3–5 xong code** (base `5026aa2`), thử trên một PC. Ẩn với khách tới khi thử xong trên PC thật. Hướng dẫn cài: [`docs/huong-dan-cai-may-chu-may-con.md`](../huong-dan-cai-may-chu-may-con.md).

## Đã làm
- **Đợt 0–1:** công cụ `--multi-test` (chỉ bản Debug); `WriteLocks` khóa bàn rồi khóa chứng từ trước khi đọc số phiếu, tồn, số dư; giữ bàn theo `tài khoản @ máy`; `StaleEdit` chặn lưu đè. Bán 1 máy chậm hơn 1.1.2 nhiều nhất 7,7% (thanh toán).
- **Đợt 2:** `Services/ServerMode/ServerInstaller` tạo dịch vụ `KivaroFnBServer` (cổng 3055–3064), tường lửa chỉ mạng nội bộ. Dữ liệu trong thư mục máy chủ mở qua dịch vụ, chỗ khác vẫn mở nhúng.
- **Đợt 3:** `_MAYCON.FDB` giữ danh sách máy và thiết lập chung; ghép bằng mã 6 số (cổng 3065, chỉ nghe khi hộp Thêm máy con đang mở); `ClientGate` xét quyền vào; giờ ghi phiếu theo máy chủ; việc riêng máy chủ bị chặn ở lớp Services.
- **Đợt 4:** `ServerTunnel` cho mọi kết nối đi qua cầu nối trong app để cắt được ngay; `ServerMonitor` báo mất kết nối và tự nối lại; `UnknownSaves` tra lại lần lưu dở; `DbHelper.Commit` hỏi lại máy chủ vì thư viện 2.5.2 không báo lỗi khi đứt đúng lúc Commit.
- **Đợt 5:** `SharedLicence`: key có dòng `clients=N`, máy chủ chép key vào `_MAYCON`, máy con tự kiểm chữ ký, hạn, thứ tự ghép. Dùng thử 2 máy con. Máy hết dùng thử ghép được ngay từ màn khóa.
- Chỗ khác bản duyệt và chỗ Claude tự chốt: `ket-noi.md` §7.

## Đã thử (một PC, 10 tiến trình đóng vai máy con, bản chép dữ liệu)
- **C9, 30 phút, 10 máy: đạt.** 5.982 bill, 38.444 thao tác, 0 lỗi; tiền, tồn, công nợ khớp; 95% thao tác 597 ms, lâu nhất 2,5 giây. C1–C8 đạt.
- D1 đạt: báo đứt 7–9 giây, nối lại khoảng 1 giây, màn hình đứng lâu nhất 2 giây. D2 đạt: 25 lần cắt ngẫu nhiên và 16 lần cắt đúng lúc Commit, không bill nào nửa chừng, câu báo đúng. D4 đạt bằng cách dừng rồi chạy lại dịch vụ.
- B3, B4, E1, E2, E3, E5 đạt; **E4 đạt bằng key giả** (13 ca: đủ số máy, gỡ, hạ N, khóa, hết hạn, sửa bản sao, dùng thử).
- 30–50 máy ảo trên một PC từng có 2 lần không nối được, có vẻ do cạn cổng mạng tạm của PC thử; `ServerTunnel` nay gọi lại một lần bằng cổng khác, không gặp lại (chưa dựng lại được đúng lỗi).
- Selftest sau đợt 3–5: 2526 đạt, 41 lỗi, trùng đợt 2, không lỗi mới.
- Build Debug, Release 0 lỗi; `Test-Rules` ĐẠT; đóng thử bộ cài được, bản làm rối mã mở được các màn mới. Dịch vụ và tường lửa thử đã gỡ khỏi máy Chiến.

## Chưa kiểm
- **PC thứ hai thật (F1, D3 rút nguồn, rút dây mạng)**, Wi-Fi, in bếp từ máy con, điện thoại order thật, bấm tay giao diện.
- Mở cổng 3065 thật trên tường lửa; hộp Thêm máy con (chưa chụp ảnh vì mở ra là nghe mạng); hộp hỏi quyền quản trị thật.
- Cài đè 1.1.2 (A1), PC sạch (B1), gỡ app khi đang là máy chủ (nửa sau B5).

## Còn, cần Chiến
- Ô "Số máy con" (`clients=N`) ở trang cấp key: mã nguồn do Khôi giữ, không có ở máy Chiến. Đã soạn [`docs/yeu-cau-trang-cap-key.md`](../yeu-cau-trang-cap-key.md), gộp mã `TICHDIEM`, `APPFOOD`; **chưa gửi**. Chưa có thì chưa bán theo số máy được.
- Dữ liệu 175 MB, 10 máy cùng thanh toán: 95% là 2,7 giây (đo ở đợt 1). Muốn nhanh hơn phải thêm chỉ mục, tức đổi cấu trúc CSDL.
