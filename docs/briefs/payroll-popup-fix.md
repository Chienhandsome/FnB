# Brief: Bảng lương không bật hộp thông báo khi tắt popup; selftest không bị hộp thoại chặn (cách 3)

- Spec: [`docs/specs/nhan-su-tinh-luong.md`](../specs/nhan-su-tinh-luong.md) (chỉ để qua cổng `New-AgyFeature`; không đổi nghiệp vụ lương).
- **Đã push `27fbfbc` lên main** (base 22dff89). Claude viết trực tiếp, Chiến cho push 02/12.
- Vấn đề: selftest phải chạy kèm bộ canh đóng hộp thoại, mất 14 đến 27 phút; hộp "Cảnh báo: Chưa có ca làm việc nào." và "THÊM BẢNG LƯƠNG" chặn tiến trình.
- Cách tìm: bản thử (không commit) ghi log mỗi `Msg.*` và hộp modal kèm ngăn xếp. Gốc rễ: `PayrollView` tải bảng lương ngay trong constructor (`ReloadPeriods` → `LoadSelectedSheet` → `ShowWarning`) trước khi object initializer kịp đặt `SuppressPopup = true`. Hai đường gọi: ca `Chot2811BPayrollCreateTests` tạo `PayrollView` trực tiếp, và `PayrollPreviewForm` (xem trước khi Lưu & In).
- Sửa: `PayrollView(session, mode, bool suppressPopup = false)` đặt cờ đầu constructor; 8 chỗ gọi đổi sang tham số constructor (`PayrollPreviewForm` + 7 chỗ test). `Msg` có `SilentForTest` (trả mặc định, Confirm = Không), đếm `CallsForTest`; `SelfTest.Run` bật cờ. Ca mới `SelfTest.PayrollPopup.cs`: dựng view và màn xem trước với suppress, kiểm 0 lần gọi `Msg`.
- Đổi hành vi app thật: màn xem trước bảng lương không còn hộp cảnh báo khi chưa có ca (đúng ý định ban đầu của `SuppressPopup = true`).
- Kiểm: build 0 lỗi, 0 cảnh báo mới; selftest 1698/0 → 1699/0. Không bộ canh: build + selftest chạy hết một mình khoảng 9 phút (trước 14 đến 27 phút).
- Chưa làm / lưu ý: ca "QLBH UI … cảnh báo rời bill/đóng tab" lỗi 1 lần ở vòng 1 rồi đạt ở vòng 2, 3 mà không đổi mã (chập chờn theo đồng hồ 1,2 s nạp bill); chưa sửa. Hộp `Form.ShowDialog` (không qua `Msg`) vẫn chưa bị chặn riêng; chưa thấy ca nào kẹt vì chúng khi chạy không bộ canh. ST3 (hộp thông báo tự vẽ theo theme) vẫn hoãn.
