# Làm lại giao diện tab Từ xa (09/12/2026)

Base `d1cbdaa`. Claude tự sửa, không qua agy. Chiến duyệt 12 mục đề xuất. Commit cùng brief này.

**Đã làm:**
- File mới:
  - `Remote/RemoteOrderView.Layout.cs`: bố cục, tách khỏi `RemoteOrderView.cs`, file đó còn 220 dòng.
  - `Remote/RemoteStatusWidgets.cs`: hai control tự vẽ, viên trạng thái `RemoteStatusPill` và khung thông báo `RemoteNoticeBox`. Màu lấy theo theme.
- Tiêu đề không còn mất chữ "&": thêm `UseMnemonic=false`.
- Hàng Cổng gồm nhãn, ô số và nút "Lưu cổng" rộng cố định. Bỏ bảng lồng trong bảng.
- Các hàng nhập cao 38: ô chọn IP có chỗ cho viền bo góc. Ô Nhập tay và ô địa chỉ đổi sang `InputBox`.
- Bảng hàng bên trái thêm một hàng cuối co giãn. Phần trống dồn xuống dưới, nút không còn bị kéo cao.
- Viên trạng thái:
  - "Đang chạy · N thiết bị", màu Success;
  - "Lỗi: …", màu Danger;
  - "Đã tắt", màu TextMuted.
- Khung cảnh báo mạng Public:
  - có nút "Sửa ngay", bấm thì mở Cài đặt mạng;
  - người không có quyền thì thấy ghi chú màu Info, không có nút;
  - khi ẩn thì hàng cao 0.
- Hai nhóm có tiêu đề: "Kết nối" và "Quản lý". Nút VietQR ẩn hẳn hàng khi người dùng không có quyền.
- Cột giữa:
  - QR vuông, ngay dưới là địa chỉ và gợi ý, cả khối căn giữa thẻ;
  - khi tắt thì hiện ô mờ "Bật … để hiện mã QR";
  - In QR và Sao chép chỉ bật khi server đang chạy.
- Lưới thiết bị:
  - tiêu đề cột cao 36, không xuống dòng;
  - cột đủ rộng theo chữ tiêu đề;
  - khi trống hiện "Chưa có thiết bị nào kết nối".
- Ba cột rộng 30/30/40.

**Kiểm:**
- Build đạt, không có cảnh báo mới.
- Test-Rules đạt.
- `git apply --check` trên main sạch đạt.

**Chưa kiểm:**
- Chưa F5 xem thật. Nguyên nhân mất chữ ở hàng Cổng trong ảnh cũ chưa xác định; đã dựng lại hàng đó, cần xem lại.
- Chưa xem ở 1366×768 và ở 125%/150% DPI.
- Chưa xem khi đổi bảng màu.

**Vòng 2 (Chiến xem ảnh, 09/12):**
- Nút "Sửa ngay" cũ chỉ mở tường lửa, không đổi được mạng Public sang Private. Đã đổi thành nút "Mở cài đặt", mở `ms-settings:network-status` kèm lời hướng dẫn.
- App tự kiểm lại chế độ mạng lúc tab hiện lại và mỗi 10 giây. Đổi xong thì cảnh báo tự mất.
- Khung cảnh báo tự áp Padding: control gốc khi xếp Dock không trừ Padding, nên trước đây chữ sát viền và nút đè lên viền.
- Ô Cổng bỏ viền gốc và đặt trong FieldFrame, giống các ô khác.
- Chưa kiểm: bấm thử "Mở cài đặt", và xem cảnh báo có tự mất sau khi đổi sang Private.
