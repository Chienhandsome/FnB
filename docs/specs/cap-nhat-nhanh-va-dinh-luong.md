# Spec: Cập nhật nhanh (excel) và Import định lượng

- Trạng thái: **ĐÃ DUYỆT** (Claude tự duyệt 04/12/2026, chế độ vắng mặt theo yêu cầu của Chiến đêm 03/12)

## 1. Import định lượng

Gốc: SFORM "Lựa chọn import định lượng" (`d52c258a`) và "Import định lượng" (`c394a5ee`) trong `POS_TAP_SRC_EXPORT/SFORM` (thư mục không có trong worktree; mọi luật đã chép đủ dưới đây).

- Điểm vào: cùng chỗ app gốc, mục menu của lưới mặt hàng/định lượng đang ghi chưa hỗ trợ.
- Hộp lựa chọn: "Xuất file mẫu" (cột "Tên hàng", "Tên nguyên liệu", "Số lượng"; khi `SuDungMaHang` dùng "Mã hàng", "Mã nguyên liệu") hoặc chọn tệp xls/xlsx.
- Gán cột; thiếu thì "Bạn chưa chọn cột X".
- Bỏ qua dòng có ô trống; cần đủ mặt hàng, nguyên liệu và số lượng > 0.
- Số lượng không phải số: "Giá trị (...) cột số lượng ở ô [..] phải là giá trị số."
- Khớp `DMATHANG` STATUS = 30 theo CODE hoặc NAME; không có: "X: 'y' không tồn tại trong hệ thống".
- Nguyên liệu phải thuộc loại "Nguyên liệu" hoặc "Mặt hàng kiêm vật tư/pha chế" (đúng hai loại gốc `NguyenLieu`, `MatHangKiemVatTu`); sai: thông báo "... cần có thuộc tính 'Mặt hàng pha chế' hoặc 'Nguyên liệu'...".
- Có lỗi: liệt kê, hỏi có tiếp tục không (Có = bỏ các dòng lỗi).
- Màn xem trước "NHẬP ĐỊNH LƯỢNG TỪ EXCEL": sắp theo mặt hàng, tên mặt hàng hiện một lần mỗi nhóm.
- Xác nhận: "Hệ thống sẽ xóa các định lượng cũ đi và cập nhật lại định lượng mới.\nBạn có muốn thực hiện không?"
- Ghi, với từng mặt hàng có trong tệp: xóa `DDINHLUONG` của mặt hàng, đặt `DLOAIMATHANGID` sang loại định lượng ('1'), chèn các dòng mới, rồi cập nhật giá nhập và giá vốn của mặt hàng đó và của các mặt hàng chứa nó. Dùng đúng cách hộp mặt hàng đang lưu định lượng và tính giá (không viết công thức thứ hai).
- Khác gốc (an toàn hơn): toàn bộ lần nhập nằm trong MỘT giao dịch; lỗi thì không đổi gì.
- Xong: "Đã cập nhật xong".

## 2. Cập nhật nhanh (excel)

Gốc: hộp "Cập nhật nhanh" dùng chung, mở từ menu chuột phải lưới mặt hàng.

- Hộp: cột khóa "Tên mặt hàng" (không bỏ được). Danh sách trường để chọn: Nhóm mặt hàng, Loại mặt hàng, Đơn vị tính, Giá bán, Giá nhập, Đơn vị tính chẵn, Quy đổi, Giá bán chẵn, Tạm khóa, Giá theo thời giá, Ghi chú, Tồn tối thiểu, Tồn tối đa, Hoa hồng, Giá vốn. Chỉ đưa trường mà `DMATHANG` và hộp mặt hàng của bản mới đang có; Ảnh và Đối tác ký gửi chưa làm.
- Nút: Chọn file Excel, Xóa dữ liệu, Xóa dữ liệu lỗi, Chấp nhận, Hủy bỏ.
- Khớp dòng theo tên mặt hàng (STATUS = 30). Lỗi từng dòng: "... không tồn tại trong hệ thống!", "Giá trị 'x' bị trùng lặp trên lưới!", "Trường 'x' không được phép trống!"; tên trùng nhiều mặt hàng trong CSDL: lỗi dòng.
- Khác gốc (TẠM, an toàn): gốc mặc định tích "thuộc tính chung" cho mọi trường; bản mới chỉ ghi các cột đã gán từ tệp và các thuộc tính chung người dùng tự tích (mặc định không tích). Ô trống trong tệp ở cột đã gán: giữ giá trị cũ, không ghi NULL (gốc ghi NULL).
- Trường tra cứu (nhóm, loại, đơn vị) khớp theo tên; không có thì lỗi dòng, không tự tạo.
- Số: cùng cách đọc số của nhập Excel khác; âm hoặc không phải số: lỗi dòng. Giá dùng `decimal`.
- Chấp nhận: chỉ khi không còn dòng lỗi; hỏi xác nhận kèm số mặt hàng và tên các trường sẽ đổi; ghi một giao dịch, cập nhật người và giờ sửa, ghi lưu vết như sửa mặt hàng.
- Ràng buộc khi đổi Loại mặt hàng, Đơn vị tính, Quy đổi: dùng đúng phép kiểm của hộp mặt hàng; hộp mặt hàng chặn thì ở đây cũng lỗi dòng. Đổi Giá nhập hoặc Giá vốn: làm theo đúng việc hộp mặt hàng làm sau khi lưu giá.
- Quyền: cần quyền sửa mặt hàng; không có quyền xem giá nhập thì không thấy trường Giá nhập, Giá vốn.

## Nghiệm thu

- E1: xuất file mẫu rồi nhập lại tệp đó: định lượng trong CSDL đúng dòng, đúng số lượng; giá nhập, giá vốn của mặt hàng và mặt hàng chứa nó đúng số tính tay.
- E2: tệp có dòng lỗi: chọn Không thì CSDL không đổi; chọn Có thì chỉ dòng đúng được ghi.
- E3: lỗi ghi giữa chừng: không mặt hàng nào đổi.
- F1: chỉ gán cột Giá bán: chỉ `GIABAN` và người/giờ sửa đổi; mọi cột khác của mặt hàng giữ nguyên.
- F2: ô trống giữ giá trị cũ; dòng lỗi chặn Chấp nhận; "Xóa dữ liệu lỗi" bỏ đúng dòng lỗi.
- F3: thiếu quyền sửa thì không mở được; thiếu quyền xem giá nhập thì không có hai trường giá.
