# hddt-kzpos-a — HĐĐT 3 lớp an toàn (phiếu a)

Spec: `docs/specs/hddt-appfood-kzpos/index.md` §2.1–2.4, §3.1 (Chiến duyệt 15/12/2026). Issue #130 (đã đóng).

## Đã làm (commit 89a7640, agy gemini-4-neon-high, 1 vòng)
- Cấu hình kết nối HĐĐT: Lưu → Kiểm tra kết nối (không phát hành) → Bật phát hành. Ô Bật phát hành chỉ bấm được khi đã kiểm thành công cho đúng thông tin hiện tại (so bằng băm SHA-256 các ô kết nối) và đã có dải ký hiệu.
- Danh sách cửa hàng tự vẽ, 5 trạng thái có chấm màu theo theme: Chờ cấu hình / Đã lưu, chưa kiểm / Kết nối được, chưa bật phát hành / Đang phát hành · Thủ công|Tự động / Lỗi kết nối (rê chuột thấy câu lỗi).
- Kiểm thành công: nhà có API ký hiệu (MobiFone, VNPT, Giả lập) thì tự lấy dải; có đúng 1 dải thì tự chọn. Ô Mẫu số/Ký hiệu nhập tay được.
- Đổi thông tin kết nối khi đang bật thì tự tắt phát hành và ghi nhật ký "Tắt do đổi thông tin".
- Bkav: dòng "Bkav tự cấp" thay cho ô ký hiệu; 2 lựa chọn Tạo hóa đơn (autoSign=có) / Tạo & ký HSM (không, mặc định).
- MobiFone: dòng chỉ đọc "Hóa đơn có mã khởi tạo từ máy tính tiền"; giải thích 2 chế độ phát hành.
- MISA/FPT ghi "— Cổng chờ sẵn": chỉ hiện câu cổng chờ, ẩn ô và nút.
- Schema file HĐĐT 3→4: thêm GIOKIEM, KETQUAKIEM, LOIKIEM, BAMKIEM vào HDDT_KETNOI. Dòng v3 đang dùng được coi là đã kiểm.
- Ô bí mật (HĐĐT + AppFood Client Secret) để trống, có placeholder "Nhập khi đối tác cấp" / đã lưu; để trống khi Lưu thì giữ giá trị cũ.
- fix(claude): bỏ hàm `SingleLine` trùng trong SelfTest.HddtKzposA.cs (CS0111).

## Chưa kiểm
- Selftest chưa chạy (8 ca mới trong SelfTest.HddtKzposA.cs). AC2, AC3 và nâng schema mới dựa vào đọc code.
- Chưa bấm tay trên app; chưa có ảnh dựng màn AppFood.
- Thanh cuộn ngang ở đáy khung phải màn Cấu hình có sẵn từ trước, chưa sửa.
