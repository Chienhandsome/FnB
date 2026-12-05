# Giao diện

## 1. Hộp "Xác nhận quyền"

Hộp theo theme (`ThemedDialog`), chữ lấy từ form gốc:

- Tiêu đề: "Xác nhận quyền". Dòng phụ: tên thao tác và tên món (ví dụ "Xóa món: Trà đào").
- Nhãn: "Mời bạn nhập mật khẩu để tiếp tục".
- Một ô mật khẩu (`InputBox`, che ký tự, có nút hiện), nhận tiêu điểm khi mở.
- Bàn phím số cảm ứng bên dưới: 0–9, xóa một ký tự, xóa hết. Mật khẩu có chữ thì gõ bàn phím thường.
- Nút: **Chấp nhận** (Enter), **Thoát** (Esc).
- Vừa màn hình ở 100% và 125%, không cuộn.

Bỏ dòng "BẠN KHÔNG CÓ QUYỀN THỰC HIỆN CHỨC NĂNG NÀY" của form gốc: hộp này hỏi cả người đủ quyền nên câu đó gây hiểu lầm.

## 2. Thứ tự với hộp khác

- Cần đăng nhập lại vì thiếu quyền thì hai hộp hiện lần lượt theo thứ tự ở [nghiep-vu.md](nghiep-vu.md) §1.
- Sau khi đăng nhập lại, không hỏi mật khẩu lần nữa cho cùng thao tác.
- Xóa món: mật khẩu trước, rồi mới nhập lý do hoặc hỏi xác nhận.

## 3. Màn Cấu hình

Ô `PasswordGiamDo` ("Mật khẩu") che ký tự (app gốc hiện `*`). Giá trị lưu không đổi. Các ô chữ khác giữ nguyên.

## 4. Thông báo cũ

Bỏ câu "Hệ thống đang bật yêu cầu mật khẩu giảm đồ (chưa hỗ trợ…)". Nơi gọi không qua hộp và thiếu hoặc sai mật khẩu thì trả "Mật khẩu không đúng, vui lòng nhập lại!".
