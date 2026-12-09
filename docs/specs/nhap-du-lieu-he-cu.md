# Spec: Nhập dữ liệu từ hệ thống cũ (Quản trị)

- Trạng thái: **CHƯA DUYỆT**, chỉ có spec và câu hỏi, chưa code (Chiến dặn đêm 03/12).

## 1. Hành vi gốc (đọc SFORM "Nhập dữ liệu", `2460ed2f`)

- Chọn tệp `*.fdb` của phần mềm đời trước, mở bằng Firebird embedded; mật khẩu hộp cố định trong mã.
- Các mục: Sao lưu trước; Danh sách nhân viên (kèm ca); Mặt hàng (nhóm, hàng, định lượng, đơn vị); Tồn kho (mã gốc **rỗng**, không làm gì); Bàn, khu vực (kèm kho, bảng giá); Khách hàng; Nhà cung cấp; Dữ liệu (kho, đơn hàng và chi tiết, lý do thu chi, thu chi, người dùng); Thông tin cửa hàng (tên, điện thoại, địa chỉ, email, fax, logo).
- Mục đã có dữ liệu ở CSDL hiện tại thì khóa, ghi "(Đã có dữ liệu)".
- Chèn từng dòng, ánh xạ cột cũ sang mới (đơn giá, mã khách, mã nhà cung cấp, các cột giảm giá, tiền giờ...). Đơn hàng và phiếu kho cũ gộp bằng `UNION ALL` từ `TDONHANG`, `TNHAPXUAT`, `TXUATVATTU`; loại phiếu suy từ `LAPHIEUNHAP`.
- Sau khi chèn, chạy vài câu `UPDATE` tính lại tiền giảm giá, tiền hàng chưa giảm, tỷ lệ giảm, số lượng, gán cửa hàng đầu tiên.
- Trước khi chèn có xóa sạch `DKHOHANG`, `DDONVITINH`, `DBANGGIA`, `DBANGGIACHITIET`, `DLYDOTHUCHI`, người dùng không phải admin.
- Dòng lỗi bị bỏ qua, đếm và ghi `Data\import_log.txt`. Không có giao dịch chung.

## 2. Rủi ro

- Lỗi giữa chừng để lại CSDL nửa vời.
- Người dùng nhập vào bị mang theo quyền và mật khẩu theo kiểu của đời cũ.
- Các câu tính lại tiền chạy trên **toàn bảng**.
- Không có tệp CSDL đời cũ để kiểm: chưa có cách nghiệm thu.

## 3. Đề xuất cho bản mới (chờ chốt)

- Chỉ admin; luôn sao lưu trước; mỗi mục một giao dịch, một dòng lỗi thì hủy cả mục và nói rõ dòng.
- Mở tệp nguồn trên **bản chép tạm**, không đụng tệp người dùng chọn.
- Câu tính lại chỉ chạy trên các dòng vừa nhập.

## 4. Câu hỏi cho Chiến

1. Còn khách nào dùng phần mềm đời trước cần chuyển không? Nếu không, đề xuất bỏ mục menu này.
2. Nếu cần: gửi được một tệp CSDL đời cũ (đã bỏ dữ liệu nhạy cảm) để kiểm không?
3. Có cần nhập chứng từ (đơn hàng, phiếu kho, thu chi) hay chỉ danh mục?
4. Có nhập tài khoản người dùng không? Đề xuất: không, tạo lại tay.
5. Mật khẩu hộp: bỏ, thay bằng mật khẩu admin đang đăng nhập, được không?

## 5. Chiến chốt 10/12/2026

- Vẫn còn khách dùng phần mềm đời trước nhưng **chưa có tệp CSDL**: gác lại đến khi có tệp, giữ màn tạm.
