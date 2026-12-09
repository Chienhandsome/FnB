# Nghiệm thu, kế hoạch, rủi ro — KDS theo trạm

Quay lại [`index.md`](index.md).

## 1. Acceptance criteria

- [ ] AC1. `DATA_TRAM.FDB` cũ mở lên tự thêm `HIENTHI` và `TR_KDS_MON`; trạm cũ là In giấy; F10 in y như trước (so phiếu và `TINCHEBIEN` trước/sau). `DATA.FDB` không đổi cấu trúc.
- [ ] AC2. Trạm Màn hình: F10 không in, vẫn ghi `TINCHEBIEN`; món hiện trên trang KDS của trạm trong ≤ 3 giây; F10 lần hai không gửi lại món cũ.
- [ ] AC3. Trạm In + Màn hình: in giấy và lên màn; máy in lỗi vẫn lên màn.
- [ ] AC4. Món của nhóm thuộc trạm khác chỉ lên màn trạm đó; nhóm không trạm không lên màn nào.
- [ ] AC5. Gửi bếp từ điện thoại (Order từ xa) lên màn như F10.
- [ ] AC6. AppFood: đơn chuyển Đã nhận (tay hoặc tự nhận) → dòng đã ánh xạ lên đúng trạm, nhãn "<nền tảng> #<mã ngắn>"; dòng chưa ánh xạ không lên; đơn bị Hủy sau đó → thẻ hủy.
- [ ] AC7. Chạm thẻ đi đúng Đang chờ → Chuẩn bị → Đang chế biến → Xong (ẩn); Xong ngay; Hoàn tác trong 10 giây; Trả lại từ Đã xong; bộ đếm đúng.
- [ ] AC8. Giảm món còn Đang chờ: số lượng giảm/biến mất, không báo. Giảm món đã Chuẩn bị: thẻ đỏ nhấp nháy "HỦY n", chuông lặp tới khi bấm Đã nhận hủy.
- [ ] AC9. Hai thiết bị cùng trạm: chạm ở máy này, máy kia cập nhật trong ≤ 3 giây; chạm đồng thời không làm hỏng trạng thái.
- [ ] AC10. Chuyển bàn: thẻ chưa xong đổi sang tên bàn mới. Thanh toán bill: thẻ không đổi.
- [ ] AC11. Ghép thiết bị bằng QR có khóa; khóa sai bị chặn theo `RemoteIpLockout`; Thu hồi/Đổi khóa làm thiết bị cũ mất quyền; thiết bị KDS gọi API bán hàng của Order từ xa bị từ chối.
- [ ] AC12. Tắt máy chủ / rút mạng: trang hiện dải mất kết nối, giữ thẻ; có lại tự nối, nạp món mới.
- [ ] AC13. Âm báo Chuông/Đọc tiếng Việt/Tắt, âm lượng, bật/tắt theo sự kiện lưu trên thiết bị; không có giọng tiếng Việt thì về Chuông.
- [ ] AC14. Dọn dẹp: món Xong biến khỏi Đã xong sau 30 phút; món treo quá 12 giờ tự Xong; dòng quá 30 ngày bị xóa.
- [ ] AC15. Trang chạy trên Chrome máy tính bảng Android và trình duyệt TV Android (Chiến kiểm tay); màn 1920×1080 và 1280×800 không tràn chữ.
- [ ] AC16. Máy quầy: cột Nhận món, hộp Màn hình bếp đúng 4 bảng màu, không hard-code màu; hộp không cuộn dọc ở 1366×768 / 125% DPI.
- [ ] AC17. Build đạt, không cảnh báo mới; file `.cs` mới ≤ 500 dòng; `tools/check/Test-Rules.ps1` ĐẠT.

## 2. Kế hoạch implement (đề xuất chia 2 đợt cho agy)

**Đợt 1 `kds-d1` (dữ liệu + máy quầy):**
1. `Kazuko_FnB.Domain`: `KitchenDisplayMode`, `KdsItem`, `KdsItemStatus`.
2. `Kazuko_FnB.Data`: nâng `KitchenStationStore` (cột `HIENTHI`, bảng `TR_KDS_MON`); `KdsRepository` (thêm, trừ hủy, đổi trạng thái có kiểm trạng thái cũ, đọc theo trạm + mốc thay đổi, dọn dẹp).
3. `Kazuko_FnB.Services`: `KdsRules` (hàm thuần: bước kế, trừ hủy theo §5, dọn dẹp); `KdsService`; nối `KitchenPrintCoordinator` (F10 + Order từ xa) và `AppFoodService` (Đã nhận/Hủy); đổi nhãn khi chuyển bàn.
4. `Kazuko_FnB.UI`: cột Nhận món + ô trong hộp trạm; cột "Gửi tới" ở hộp F10.

**Đợt 2 `kds-d2` (máy chủ + trang web):**
5. `Kazuko_FnB.Services/Remote`: nhóm đường dẫn `/kds/…`, khóa KDS riêng, phiên thiết bị KDS tách khỏi phiên order.
6. Trang KDS (HTML/CSS/JS nhúng như `RemoteWebAssets`).
7. Hộp "Màn hình bếp" ở máy quầy (QR, thiết bị, thu hồi, mở trên máy này).
8. Brief `docs/briefs/kds.md`.

Giao `agy`: `-Spec docs/specs/kds/index.md`, ghi rõ đợt; dặn: không đổi cách tính phần cần in F10; tên cột Firebird đúng spec; không gọi `DATA.FDB` để ghi.

## 3. Rủi ro

- Máy quầy tắt hoặc treo = bếp mất màn hình. Khuyên quán chọn **In + Màn hình** lúc đầu.
- Trình duyệt TV cũ có thể thiếu tính năng JS/giọng đọc; viết JS đơn giản (không framework), kiểm trên thiết bị thật trước khi giao quán.
- Mạng Wi-Fi bếp yếu: hỏi 2 giây/lần với vài thiết bị là nhẹ, nhưng mất sóng thì trễ món; dải cảnh báo mất kết nối là bắt buộc.
- `KitchenPrintCoordinator` đang là đường in quan trọng; thêm ghi KDS không được làm hỏng in giấy (AC1 so trước/sau).

## 4. Câu hỏi mở

- **Q1. Chạy ở đâu:** spec chọn **trang web trong LAN** (bếp dùng TV/máy tính bảng có trình duyệt; máy quầy cũng mở được ở màn hình 2). Phương án khác: form WinForms toàn màn hình chỉ chạy ở màn hình 2 của máy quầy — gọn hơn nhưng bếp phải ở cạnh quầy. Đề xuất: trang web.
- **Q2. Ghi trạng thái món vào bill:** spec chọn **chỉ hiển thị trên KDS**, không ghi `DATA.FDB`, không hiện ở màn Sử dụng dịch vụ. Đề xuất giữ; làm "phục vụ biết món nào đã xong" ở đợt sau nếu quán cần.
- **Q3.** Bốn bước như KZPOS (Đang chờ → Chuẩn bị → Đang chế biến → Xong) hay rút còn 2 chạm (Đang làm → Xong) cho quán trà sữa? Đề xuất: giữ 4 bước + nút Xong ngay.
- **Q4.** Ngưỡng màu thời gian chờ (10/20 phút) có cần chỉnh theo trạm? Đề xuất: cố định đợt này.
