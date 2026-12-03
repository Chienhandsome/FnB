# Brief: Ghi chú nhanh (03/12/2026, vòng lặp đêm)

- Commit `f5d3851` (agy 1.5.22, neon-high, 1 vòng; hội thoại `b706116c`). Base `0e52e04`.
- Nút Ghi chú mở hộp modal, soạn RTF, lưu `SQUICKNOTE` theo từng người dùng; xóa, trước/sau, tạo mới, chèn giờ, kẻ ngang.
- Selftest 1702 đạt/3 lỗi (mốc) -> 1712/0. Ảnh hai theme ở `fnb-agy-work/_tmp/ghi-chu-nhanh/shot/` (Chiến chưa xem).
- Lựa chọn của agy cần Chiến xem (spec không ghi): xóa ghi chú duy nhất thì còn "0/0" (mở lại tạo "1/1"); đường kẻ là 40 dấu "-"; thanh công cụ 2 hàng, nút chữ thay cho biểu tượng.
- Chưa kiểm: bấm tay trên app thật; app gốc mở RTF bản mới ghi ra; 125% DPI. Lỗi đọc DB khi chuyển trang chưa được bắt riêng.
