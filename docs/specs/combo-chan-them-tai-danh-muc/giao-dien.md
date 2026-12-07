# Giao diện: danh sách xổ có thanh chân

Ảnh tham chiếu app gốc: danh sách xổ của ô Nhóm mặt hàng, phía dưới các mục có một hàng ba nút bằng nhau **Thêm / Tải / Danh mục**, thêm biểu tượng nhỏ cạnh chữ (Thêm: dấu +, Tải: mũi tên vòng).

## 1. Danh sách xổ

- `ComboBox` của WinForms không có chân tùy biến, nên `LookupCombo` tự dựng cửa sổ xổ (popup) gồm: danh sách các mục ở trên, thanh chân ở dưới. Mở bằng bấm mũi tên, F4, Alt+Xuống (như combo thường).
- Combo **không có liên kết danh mục**: giữ nguyên hành vi `ComboBox` mặc định, không popup tùy biến.
- Gõ chữ để lọc (autocomplete) vẫn như hiện nay; mục khớp được chọn bằng Enter hoặc bấm.
- Chiều cao danh sách tối đa như combo hiện tại (8 mục, cuộn khi nhiều hơn); thanh chân **luôn hiện**, không cuộn theo danh sách.
- Danh sách rộng bằng ô combo; chân chia đều ba nút. Đóng popup khi bấm ra ngoài, Esc, hoặc chọn một mục.
- Mục đang chọn được tô theo theme; dòng rỗng trên cùng (bỏ chọn) nếu combo hiện đang có.

## 2. Ba nút

- Dùng `FlatButton` (kiểu nút theme hiện có), chữ **Thêm / Tải / Danh mục**, cao tối thiểu 36 px ở 96 DPI để chạm được trên quầy cảm ứng, nhân theo DPI.
- Nút mờ khi không có quyền (spec [`nghiep-vu.md`](nghiep-vu.md) §3); nút mờ không bấm được và không nhận phím tắt; tooltip ghi lý do ("Bạn không có quyền thêm Nhóm mặt hàng").
- Bàn phím: Tab đi từ danh sách xuống ba nút; Enter bấm nút đang chọn; Esc đóng popup và trả tiêu điểm về ô combo.

## 3. Theme và DPI

- Màu nền, viền, chữ, màu chọn lấy từ `ThemeTokens` qua `ThemeManager`; **không hard-code màu, cỡ chữ**. Đổi bảng màu lúc chạy thì popup đang mở và lần mở sau đúng màu.
- Kích thước theo `DeviceDpi / 96` (kiểm 100% và 125%).
- Popup không ra ngoài màn hình: mở lên phía trên ô nếu không đủ chỗ phía dưới.

## 4. Dialog Danh mục

- Đối chiếu app gốc 07/12 (Sử dụng dịch vụ → Khách hàng → Danh mục): dialog tên "DANH SÁCH KHÁCH HÀNG", chính là màn danh mục mở từ menu đặt trong dialog.
- Tiêu đề: chữ hoa, đúng tên màn danh mục trong menu (ví dụ "DANH SÁCH KHÁCH HÀNG"); kích thước lớn (khoảng 90% vùng làm việc, tối thiểu 900×560 ở 96 DPI); có nút thu nhỏ/phóng to/đóng, co giãn được; nút Thoát ở góc dưới phải; Esc đóng.
- Bên trong là `CatalogView` của danh mục đó, tự co giãn, không hard-code màu. Tiêu đề và thanh nút giống màn mở từ menu.
- Dialog chứa combo không bị che khuất vĩnh viễn: đóng Danh mục thì quay về đúng dialog.
