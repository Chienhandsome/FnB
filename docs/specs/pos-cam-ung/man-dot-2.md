# Màn cảm ứng đợt 2: Hệ thống và Trợ giúp

- Trạng thái: **ĐÃ DUYỆT** (Chiến 11/12/2026).

## 1. Chung
Theo [man-dot-1.md §1](man-dot-1.md): toàn màn hình, thanh tiêu đề, nút to, theo bảng màu; thoát thì về menu chính.
Luật, quyền, câu thông báo lấy từ hộp desktop hiện có (không viết lại nghiệp vụ). Bản desktop không đổi.

## 2. Đổi mật khẩu
- Tiêu đề "ĐỔI MẬT KHẨU CHO TÀI KHOẢN: <TÊN>". Ba ô "MẬT KHẨU CŨ", "MẬT KHẨU MỚI", "NHẬP LẠI" (che ký tự).
- Bàn phím ảo gõ vào ô đang chọn. Nút "ĐỒNG Ý", "HỦY BỎ".
- Quy tắc mật khẩu và câu hỏi khi để trống: như `ChangePasswordDialog`.

## 3. Đăng ký bản quyền
Cùng nội dung và cùng hành vi với `LicenseDialog` (chưa kích hoạt được, không lưu gì), cỡ cảm ứng, có bàn phím ảo
cho các ô nhập. Xem [ban-quyen-thong-tin.md](../ban-quyen-thong-tin.md).

## 4. Thông tin phần mềm
Cùng nội dung `AboutDialog`; nút "ĐĂNG KÝ" mở màn mục 3; nút "ĐÓNG".

## 5. Sao lưu cơ sở dữ liệu
- Ô đường dẫn tệp đích (.gbk), nút "CHỌN FILE" (hộp chọn tệp của Windows, như app gốc), "THỰC HIỆN", "THOÁT".
- Đang chạy: hiện thanh chạy, khóa các nút, không đóng được màn.
- Kiểm tra và thông báo kết quả như `BackupDatabaseDialog`.

## 6. Phục hồi cơ sở dữ liệu
- Hai ô: "FILE SAO LƯU" (.gbk) và "FILE KHÔI PHỤC" (.fdb), mỗi ô một nút "CHỌN FILE".
- Giữ đủ chốt chặn của `RestoreDatabaseDialog`: không đè CSDL đang mở; tệp đích đã có thì hỏi lại, mặc định Không.
- Dòng chú ý đỏ như bản desktop.

## 7. Nghiệm thu
- [ ] Từ menu cảm ứng, 5 mục trên mở màn cảm ứng.
- [ ] Mật khẩu đổi ở màn cảm ứng đăng nhập được ở bản desktop và ngược lại.
- [ ] Sao lưu ra tệp rồi phục hồi sang tệp mới mở được (thử trên bản sao CSDL).
- [ ] Phục hồi không đè được CSDL đang mở.
- [ ] 1366x768 không cắt chữ; build và `Test-Rules.ps1` đạt.

## 8. Làm thế nào
Màn mới trong `Kazuko_FnB.UI/Touch/`, nối ở menu cảm ứng. Phần xử lý đang nằm trong hộp desktop mà màn mới cần
thì tách ra chỗ dùng chung, không chép đôi. Hai gói: (a) mật khẩu, bản quyền, thông tin; (b) sao lưu, phục hồi.
