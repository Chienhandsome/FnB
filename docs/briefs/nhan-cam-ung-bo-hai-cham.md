# Brief: bỏ dấu ":" ở nhãn bản cảm ứng (12/12/2026)

Base `5607578`. Chưa commit.

## Đã làm
- 15 file `Touch/*.cs`: nhãn ô nhập bỏ ":" (đăng nhập, đăng nhập lại, đổi mật khẩu, người dùng, nhóm, bản quyền, sao lưu/khôi phục/tạo CSDL, xóa dữ liệu, trả cọc, giảm giá dòng, món tạm, tìm món/khách, đổi điểm, chọn cột).
- "FILE SAO LƯU/KHÔI PHỤC" → "TỆP SAO LƯU/KHÔI PHỤC" như bản desktop.
- Giữ ":" ở câu nhắc dạng câu ("Quẹt hoặc nhập mã…:", "Nhập lý do…:", "Mời bạn nhập mật khẩu…:", "Liên lạc với chúng tôi qua:").

## Đã kiểm
Build đạt; Test-Rules ĐẠT; selftest không so chữ các nhãn này.

## Chưa kiểm
Không chụp được (bản cảm ứng chưa có mã `--render-screen`); chưa xem tay trên POS; selftest chưa chạy.
