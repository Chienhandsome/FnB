# Màn cảm ứng đợt 4: phần còn mở màn desktop

- Trạng thái: **ĐÃ DUYỆT** (Chiến 11/12/2026: "Duyệt, làm đi")
- Chung: theo [man-dot-1.md §1](man-dot-1.md). Dữ liệu, quyền, kiểm tra, câu thông báo dùng lại service và hộp desktop
  hiện có; bản desktop không đổi; không đổi cấu trúc CSDL.

## 1. Hiện trạng (rà menu cảm ứng 11/12 trên bản sao DEMO.FDB)
Còn mở màn desktop: "Tạo mới cơ sở dữ liệu", "Xóa dữ liệu", và 17 báo cáo kho **không có mẫu in nào** trong CSDL
(nhập hàng 6, chuyển kho 5, xuất khác 4, kiểm kê 2). 91 báo cáo khác đã mở khung cảm ứng.

## 2. Báo cáo không có mẫu in trong CSDL (17 mục)
- Sửa lúc code (11/12): đây là báo cáo tự sinh, bản desktop dựng trang in bằng mã nên vẫn xem trước và In được. Không
  cần dạng bảng như bản spec đầu.
- Khung báo cáo cảm ứng nhận cả báo cáo tự sinh: cùng bố cục, IN, XUẤT như [man-dot-1.md §4](man-dot-1.md).
- Sau đợt này không còn mục báo cáo nào mở màn desktop.

## 3. Tạo mới cơ sở dữ liệu
- Màn cùng kiểu với Sao lưu cảm ứng: ô đường dẫn tệp mới, nút CHỌN, nút TẠO MỚI, THOÁT, bàn phím ảo.
- Thư mục gợi ý, đuôi `.fdb`, tạo từ `TEMPLATE.FDB`, câu thông báo, **không đè tệp đã có**, **không tự chuyển kết nối**:
  như `NewDatabaseAction`.

## 4. Xóa dữ liệu
- Một màn: dòng cảnh báo; ô "Xóa dữ liệu trước ngày" và "Tất cả"; "Sao lưu trước khi xóa" tích sẵn, khóa; 19 ô chọn cỡ
  chạm (2 cột); ô mật khẩu (bàn phím ảo); "THỰC HIỆN" (đỏ), "HỦY BỎ". Vừa 1366x768, không cuộn.
- Luật xóa, mật khẩu, đếm bản ghi, hỏi xác nhận (mặc định "Không"), sao lưu, một giao dịch: đúng
  [xoa-du-lieu.md](../xoa-du-lieu.md) §7, qua `DataWipeService`. Không viết lại luật.
- Đang xóa thì khóa mọi nút, hiện trạng thái, không đóng được màn.
- Phần ghép yêu cầu và chạy xóa trong `DataWipeDialog` tách ra dùng chung, không chép hai bản.

## 5. Hộp con và nút còn thiếu ở đợt 3
- Cấu hình: "Mẫu số phiếu", "Thiết lập máy in", "Màn hình phụ" mở ở cỡ cảm ứng (toàn màn hình, nút và ô to, bàn phím
  ảo cho ô chữ và số), giữ nguyên trường và cách ghi.
- Form tài khoản: thêm nút Trước, Sau, Lưu & Mới như desktop.

## 6. Không làm
- Hộp chọn tệp, chọn thư mục, chọn máy in của Windows: giữ nguyên.
- "Sửa mẫu" trong Cấu hình: trình sửa mẫu in là công cụ dùng chuột, không đưa lên cảm ứng.
- Gõ dấu tiếng Việt bằng bàn phím ảo (bàn phím gốc cũng không ghép dấu).

## 7. Khác app gốc
Chưa đối chiếu app gốc cho đợt này; bố cục theo các màn cảm ứng đã làm. Muốn y hệt gốc ở màn nào thì cần mở app gốc
xem trước khi code.

## 8. Nghiệm thu
- [ ] Mọi mục trong menu cảm ứng mở màn cảm ứng (rà lại bằng danh sách menu).
- [ ] 17 báo cáo: mở khung cảm ứng, cùng số với desktop; in, xuất được; tài khoản thiếu quyền không xem được.
- [ ] Tạo CSDL mới ra tệp đăng nhập được; chọn trùng tệp có sẵn bị chặn.
- [ ] Xóa dữ liệu trên **bản sao**: số bản ghi đếm trước khi xóa khớp desktop; sai mật khẩu không xóa; có tệp sao lưu.
- [ ] Ba hộp con: giá trị lưu ở cảm ứng đọc đúng ở desktop.
- [ ] 1366x768 không cắt chữ ở hai bảng màu; build đạt, `Test-Rules.ps1` đạt, dùng control `Themed*`.

## 9. Làm
Ba gói: (a) 17 báo cáo; (b) tạo mới CSDL + xóa dữ liệu; (c) hộp con cấu hình + form tài khoản.
Selftest: hỏi Chiến trước khi chạy.
