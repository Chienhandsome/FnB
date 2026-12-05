# Nghiệp vụ

Căn cứ: mã gốc `Hóa đơn nhà hàng` (`DuocPhepGiamDo`, `KiemTraDaInTamTinh`) và form `Nhập mật khẩu giảm đồ`.

## 1. Khi nào hỏi

Chỉ khi `NhapMatKhauGiamDo` = 30. Áp cho mọi người dùng, kể cả admin. Mỗi lần thao tác hỏi một lần, không nhớ lần nhập trước.

| Thao tác | Thứ tự kiểm (như app gốc) |
|---|---|
| Nút `−` | mật khẩu → đã thanh toán → in tạm tính → quyền `XoaGiamMon` → in bếp |
| Nút Giảm >> | chọn dòng → đã thanh toán → mật khẩu → in tạm tính → nhập số lượng → quyền → in bếp |
| Đặt số lượng, **chỉ khi số mới nhỏ hơn** | quyền → mật khẩu → in bếp |
| Xóa món | mật khẩu → đã thanh toán → quyền → in bếp → nhập lý do hoặc hỏi xác nhận |
| Chuyển món sang bill khác (một phần hoặc cả dòng) | quyền chuyển món → mật khẩu → đã thanh toán, in tạm tính |

Không hỏi: thêm món, nút `+`, đặt số lượng bằng hoặc lớn hơn, Trả đồ, đổi giá, giảm giá, chuyển bàn, gộp bàn, tách bill (app gốc không gọi hàm này ở các chỗ đó).

Quản lý bán hàng (sửa bill) dùng chung các dòng `−`, Giảm >>, Đặt số lượng, Xóa. Chế độ này không kiểm in tạm tính. Mật khẩu hỏi lúc thao tác trên bill, không hỏi lại lúc Lưu.

## 2. So mật khẩu

- So chuỗi y nguyên với `SCONFIG.PasswordGiamDo` (cột `TEXTVALUE`): phân biệt hoa thường, không cắt khoảng trắng.
- Sai: báo "Mật khẩu không đúng, vui lòng nhập lại!", hộp vẫn mở, xóa ô nhập. Không giới hạn số lần.
- Bấm Thoát: hủy thao tác, không báo gì.
- Đọc giá trị cấu hình tại lúc thao tác.
- `PasswordGiamDo` rỗng: để trống rồi bấm Chấp nhận là qua (xem câu hỏi H1).

Mật khẩu không được ghi vào log, lưu vết, thông báo lỗi.

## 3. Xóa món sau khi in tạm tính

App gốc chỉ chặn xóa khi mật khẩu **tắt** (`NhapMatKhauGiamDo == 0 && KiemTraDaInTamTinh()`). Bật mật khẩu thì xóa được dù phiếu đã in tạm tính: mật khẩu thay cho lệnh chặn. Luật này chỉ áp cho **Xóa**; `−`, Giảm >>, Đặt số lượng, Chuyển món vẫn chặn như cũ.

Chỉ thấy khác khi `ChoPhepThayDoiHoaDonSauKhiInTamTinh` = 0 và người dùng không có quyền `DuocGiamDoSauKhiInTamTinh`. Dữ liệu mẫu đang = 30 nên không chặn sẵn. Xem câu hỏi H2.

Luật đã in bếp ("Không được xóa sau khi in xuống bếp!") giữ nguyên, mật khẩu không vượt được.

## 4. Kiểm ở tầng Services

Giảm, xóa, đặt số lượng nhỏ hơn, chuyển món ở Sử dụng dịch vụ: Services kiểm lại mật khẩu, thiếu hoặc sai thì không ghi gì, kể cả khi gọi không qua màn hình.

Quản lý bán hàng sửa bill trong bộ nhớ rồi mới lưu: hàm so mật khẩu nằm ở Services, màn hình chỉ gọi.
