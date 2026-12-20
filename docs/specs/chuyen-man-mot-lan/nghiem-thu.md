# Nghiệm thu, kế hoạch, rủi ro

## Acceptance criteria

Kiểm bằng quay màn hình 60 hình/giây rồi xem từng khung, trừ mục ghi khác.

- [ ] **A1.** Mở lần đầu đủ 12 màn trên thanh nút có dạng tab: không khung hình nào có mảng trắng, control thiếu hoặc lẫn màn cũ với màn mới.
- [ ] **A2.** Quay lại từng tab trong 12 màn đó: như A1.
- [ ] **A3.** Đóng tab đang xem và Đóng tất cả: như A1, không lộ nền trống.
- [ ] **A4.** Mở báo cáo có tham số từ tab Báo cáo, cả khi tab báo cáo đó đã mở sẵn: như A1.
- [ ] **A5.** Nhãn tên trường đã đậm ngay ở khung hình đầu tiên của màn mới.
- [ ] **A6.** Chuyển tới tab đã mở: tab mới được tô sáng trước khi màn mới hiện.
- [ ] **A7.** Giả lỗi nạp dữ liệu (đổi tên bảng trên bản chép CSDL): hộp lỗi hiện rõ, bấm được, phía sau là màn thật; đóng hộp xong không còn lớp phủ.
- [ ] **A8.** Bấm liên tục vào vùng nội dung trong lúc chờ: không nút nào của màn mới bị kích hoạt.
- [ ] **A9.** Alt+Tab và thanh tác vụ không thấy cửa sổ lạ; gõ phím sau khi chuyển màn vẫn vào màn mới như trước.
- [ ] **A10.** Đang thu nhỏ hoặc ở khay mà có việc đổi tab: không hiện gì lên màn hình.
- [ ] **A11.** Tổng thời gian chuyển của mỗi màn tăng không quá 100 ms so với bản trước, đo cùng máy, cùng CSDL, bỏ lượt chạy đầu.
- [ ] **A12.** Chuyển qua lại hai tab 200 lần: số USER object và GDI object không tăng dần.
- [ ] **A13.** A1 và A2 đạt ở 100% và 125%, trên máy Chiến và một máy yếu.
- [ ] **A14.** Nghiệm thu của `tu-nap-lai-tab.md` vẫn đúng.
- [ ] **A15.** Build đạt, `Test-Rules.ps1` ĐẠT. Selftest chỉ chạy khi Chiến đồng ý.

## Kế hoạch implement

Không có migration. Bắt đầu sau khi phần bộ lọc đang sửa dở trong thư mục chính đã được commit.

1. **Thử kỹ thuật trước:** làm lớp phủ tối thiểu cho chuyển tab, quay màn hình kiểm A1 và A2 với Sử dụng dịch vụ, Quản lý bán hàng, AppFood. Không đạt thì dừng, báo Chiến.
2. **`SwitchCover.cs` (mới):** cửa sổ phủ, chụp ảnh, ép vẽ, gỡ (L1–L4, L6–L9). Dùng lại `WindowCloak.Flush` và cách gọi `RedrawWindow` trong `WindowCloak.cs`. Chụp từ DC của chính `MainForm`, không chụp màn hình, để đạt L3.
3. **L5:** nghe `Application.EnterThreadModal` để gỡ lớp phủ; hủy đăng ký khi xong.
4. **`MainForm.SwitchCover.cs` (mới):** một hàm bọc việc đổi màn. `MainForm.cs` đang đúng 500 dòng nên chỉ thay lời gọi, không thêm dòng.
   - `MainForm.cs`: `ShowSelectedView`, `CloseTab`, `CloseAllTabs`, và con trỏ chờ ở `OpenTab`.
   - `MainForm.ReportBrowser.cs`: bọc cả `_tabs.Select` và `ApplyParametersAndLoad`.
   - `MainForm.TemplateEditor.cs`: đi qua `_tabs.Select`, không cần sửa thêm.
5. **Nhãn đậm:** `MainForm` gọi `FieldLabels.Bold` trực tiếp ở lần hiện đầu, thay cho `BoldWhenShown`. Tab Sửa mẫu hiện không tô đậm thì giữ nguyên. `BoldWhenShown` không còn nơi dùng thì xóa.
6. Đo lại theo bảng ở [`index.md`](index.md), kiểm A1–A15, ghi brief.

## Rủi ro

| Rủi ro | Xử lý |
|---|---|
| Lớp phủ chưa được thử trên màn hình thật | Bước 1 thử trước khi làm phần còn lại |
| Ảnh chụp từ DC có thể thiếu nội dung của trình xem báo cáo FastReport | Kiểm riêng ba báo cáo ở bước 1; thiếu thì chụp màn hình cho màn đó |
| Nạp dữ liệu quá 5 giây, Windows có thể báo "Not responding" | Đã có từ trước, spec này không làm nặng thêm; thuộc bước 2 |
| Màn tự nạp tiếp bằng hẹn giờ sau khi hiện (Quản lý bán hàng có hẹn 120 ms khi đổi dòng hóa đơn) | Quay lại tab thì màn này nạp thẳng hóa đơn, không qua hẹn giờ. Mở lần đầu chưa kiểm; A1 sẽ lộ nếu có |

## Câu hỏi đã chốt

**Q1.** Bản cảm ứng và tab con trong một màn (vd Đơn hàng / Ánh xạ món của AppFood): để ngoài đợt này, làm khung chính trước (Chiến duyệt 20/12/2026).
