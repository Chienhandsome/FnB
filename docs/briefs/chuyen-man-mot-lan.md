# Brief: Chuyển màn hiện đủ một lần

- Spec: [`specs/chuyen-man-mot-lan/index.md`](../specs/chuyen-man-mot-lan/index.md), Chiến duyệt 20/12/2026.
- Code: commit `feat: chuyen man hien du mot lan` trên `main` (20/12), base `5668a9b`. Claude viết vì agy hết hạn mức. Chiến bấm thử: hết bị.
- `SwitchCover.cs` (mới): cửa sổ phủ mang ảnh vùng nội dung, chép bằng GDI; ép vẽ xong mới gỡ; tự gỡ khi có hộp thoại.
- `MainForm.SwitchCover.cs` (mới): `SwitchUnderCover` bọc mọi lần đổi màn; `ShowSelectedView`, `CloseTab`, `CloseAllTabs` chuyển sang đây.
- Nhãn đậm tô ngay dưới lớp phủ (`_boldPending` trong `MainForm.Reload.cs`); `BoldWhenShown` chỉ còn dùng khi khung chính chưa hiện.

## Đã kiểm (máy Chiến, 1920×1080, 96 DPI, bản chép CSDL)

Quay vùng nội dung liên tục rồi so từng khung với màn cũ và màn mới:

- Bản cũ: 29/29 lần chuyển có khung dở dang. Bản mới: 1/29 (Từ xa, xem dưới). Thêm 16 màn danh mục, phiếu: 32/32 lần sạch.
- Thời gian mỗi lần chuyển tăng 6–51 ms (giới hạn A11 là 100 ms), mỗi bản chạy hai lượt, lấy lượt nhanh hơn.
- Hộp thoại mở giữa chừng: lớp phủ đã gỡ. Lỗi giữa chừng: lớp phủ đã gỡ, lỗi đi tiếp. Bấm 3 lần lúc chờ: 0 lần rơi xuống màn mới. Thu nhỏ, ở khay: không phủ. 200 lần chuyển: GDI, USER không tăng. Tiêu điểm vẫn ở khung chính.
- Build, `Test-Rules.ps1` đạt. Patch áp sạch lên `5668a9b` và lên thư mục chính đang có phần bộ lọc.

## Còn lại

- Màn Từ xa, lần mở đầu: dòng cảnh báo mạng Công cộng hiện thêm sau khoảng 50 ms, vì kiểm tra mạng chạy ở luồng nền (có từ trước). Chưa sửa.
- Chưa kiểm: 125%, máy yếu, lỗi đọc CSDL thật khi nạp lại (mới thử bằng hộp lỗi giả), tab Sửa mẫu, nghiệm thu của `tu-nap-lai-tab.md`, bấm tay. Chưa chạy selftest.
- Để sau (Chiến chốt riêng): rút ngắn thời gian nạp khi quay lại tab, nhất là Chi tiết hoạt động ngày và Tổng hợp kết quả kinh doanh.
- Exe đo khung hình: `D:\Working\fnb-agy-work\_tmp\chuyen-man-mot-lan\Frames.cs`.
