# Màn cảm ứng đợt 3: Người dùng, phân quyền và Cấu hình

- Trạng thái: **ĐÃ DUYỆT** (Chiến 11/12/2026). §4 chốt: làm đủ mọi trang như desktop.

## 1. Chung
Theo [man-dot-1.md §1](man-dot-1.md). Dữ liệu, quyền, kiểm tra và câu thông báo lấy từ màn desktop hiện có.
Bản desktop không đổi.

## 2. Người dùng và phân quyền
- Trái: "NHÓM NGƯỜI DÙNG" (Tất cả + các nhóm) và "NGƯỜI DÙNG" (tài khoản của nhóm). Admin hệ thống không hiện.
- Nút "QUẢN LÝ" (thêm, sửa, xóa nhóm), "THÊM MỚI", "CHỈNH SỬA", "XÓA" tài khoản.
- Phải: hai nút "QUYỀN SỬ DỤNG", "QUYỀN BÁO CÁO". Chưa chọn nhóm thì hiện lời mời chọn nhóm.
- Quyền sử dụng: cây theo nhóm chức năng, mỗi dòng chạm để bật, tắt từng mức quyền.
- Quyền báo cáo: mỗi báo cáo chọn "Khóa" hoặc "Xem".
- Chạm là lưu ngay hay phải bấm lưu: theo đúng `RolesPanel` hiện tại.
- Form thêm, sửa tài khoản và nhóm: bản cảm ứng, có bàn phím ảo, đủ trường như `UserEditDialog`, `GroupEditDialog`.

## 3. Cấu hình toàn hệ thống
- Tiêu đề "THIẾT LẬP CẤU HÌNH HỆ THỐNG". Trái: danh sách nhóm cấu hình. Phải: các mục của nhóm đang chọn.
- Ô tích, ô chọn, ô số, ô chữ, ngày, logo: cỡ cảm ứng. Ô số và chữ mở bàn phím ảo.
- Nút "CẬP NHẬT" và "THOÁT". Thoát khi đã sửa thì hỏi lại.
- Mục, thứ tự, giá trị mặc định, cách ghi `SCONFIG`: như `ConfigDialog`.

## 4. Câu hỏi cần chốt
`ConfigDialog` bản desktop có thể có trang không thuộc danh sách cấu hình chung (mẫu in, màn hình phụ khách).
Đề xuất: màn cảm ứng làm đủ mọi trang như desktop. Nếu chỉ cần đúng các mục như app gốc thì bỏ bớt.

## 5. Nghiệm thu
- [ ] Hai mục menu mở màn cảm ứng.
- [ ] Quyền đổi ở màn cảm ứng hiện đúng ở bản desktop và có hiệu lực khi đăng nhập lại.
- [ ] Giá trị cấu hình đổi ở màn cảm ứng đọc đúng ở bản desktop; không đổi gì thì không ghi đè.
- [ ] Tài khoản không có quyền không mở được hai màn này.
- [ ] 1366x768 không cắt chữ; build và `Test-Rules.ps1` đạt.

## 6. Làm thế nào
Màn mới trong `Kazuko_FnB.UI/Touch/`, tách phần đọc, ghi đang nằm trong hộp desktop để dùng chung.
Hai gói: (a) người dùng và phân quyền; (b) cấu hình. Làm sau đợt 2.
