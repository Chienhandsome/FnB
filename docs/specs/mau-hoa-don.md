# Spec: Tab "Mẫu hóa đơn" trong Cấu hình toàn hệ thống (đợt 1)

- Trạng thái: **ĐÃ DUYỆT** (Chiến, 02/12/2026; đợt 1 đã xong `aa5d5fc`; đợt 2 đã xong `33abcfc` (02/12) với hai quyết định ở §8: mở trong tab của cửa sổ chính, khôi phục mẫu gốc từ `TEMPLATE.FDB`).
- Loại: nhẹ (chỉ đọc dữ liệu, không ghi). Ảnh gốc: app gốc, tab Mẫu hóa đơn (Chiến chụp 02/12).

## 1. Mục tiêu
Thêm nhóm **Mẫu hóa đơn** vào hộp **Cấu hình toàn hệ thống**, đặt ngay sau "In HĐ và in chế biến" (đúng thứ tự app gốc), khóa bằng mật khẩu nhà phát triển. Sau khi mở khóa: cây thư mục mẫu ở trái, danh sách mẫu của thư mục đang chọn ở phải. **Chỉ xem và chọn**; không thêm, xóa, đổi tên, sửa mẫu.

## 2. Khóa mật khẩu (Chiến chốt 02/12)
- Khi mở nhóm lần đầu trong phiên: chỉ hiện dòng "Phần này dành cho nhà phát triển, mời bạn nhập mật khẩu:", ô nhập (che ký tự) và nút **Mở khóa**. Chưa hiện cây và danh sách.
- Mật khẩu **cố định trong code, không sửa được**, không có màn đổi, không lưu cấu hình. Mã chỉ giữ **giá trị băm** (SHA-256 có muối cố định), so sánh bằng so sánh hằng thời gian; **không để chuỗi mật khẩu rõ** trong mã, exe, log, spec hay selftest. Giá trị băm do Claude tính một lần bằng công cụ tạm ngoài repo từ mật khẩu Chiến chốt, rồi chỉ dán băm vào mã; đối chiếu một lần bằng công cụ tạm đó rằng băm khớp (không đưa công cụ vào repo).
- Nhập đúng: mở khóa, hiện cây và danh sách; ô mật khẩu và nút Mở khóa ẩn. Nhập sai: báo "Mật khẩu không đúng.", xóa ô nhập, không khóa tạm, không đếm lần sai.
- **Trạng thái mở khóa chỉ sống trong phiên đăng nhập hiện tại, trong bộ nhớ:** tắt app hoặc đăng xuất rồi vào lại thì phải nhập lại. Đóng rồi mở lại hộp Cấu hình trong cùng phiên thì **không** phải nhập lại.
- Quyền: ai mở được hộp Cấu hình toàn hệ thống thì thấy nhóm này; vẫn phải biết mật khẩu. Không ghi mật khẩu vào lưu vết hoạt động.

## 3. Cây thư mục (đọc từ DB, không có bảng thư mục riêng)
Các mẫu in nằm phẳng ở `STEMPLATE` (`PARENTID` đều rỗng). Thư mục suy ra từ mẫu có `STATUS = 30`:
1. **"Mẫu cơ bản"**: mẫu không có `SFORMID` và không có `STABLEDESCID` (3 mẫu lưới: Mẫu 80, Mẫu A4 nằm ngang, Mẫu A4 thẳng đứng).
2. **Theo form**: mẫu có `SFORMID`: thư mục tên = `SFORM.NAME`, xếp theo `SFORM.ID` tăng dần (đã đối chiếu: khớp thứ tự app gốc).
3. **Theo bảng**: mẫu không có `SFORMID` nhưng có `STABLEDESCID`: thư mục tên = `STABLEDESC.DESCRIPTION` (Đặt hàng, Mặt hàng, Báo giá, Bảng lương), xếp theo `STABLEDESC.ID` tăng dần.
- Thứ tự cây: "Mẫu cơ bản", rồi nhóm 2, rồi nhóm 3. Thư mục không có mẫu `STATUS = 30` thì **không hiện**. Trên bản DATA.FDB dev hiện tại ra đúng **19** thư mục: Mẫu cơ bản, Chuyển bàn, Phiếu xuất kho, Thống kê, Phiếu nhập kho, Tồn quỹ, Hóa đơn bán hàng, Thống kê mặt hàng bán, Phiếu thu, Phiếu kiểm kê, Phiếu chi, In chế biến, Phiếu chuyển kho, Thống kê doanh thu, Tồn kho, Đặt hàng, Mặt hàng, Báo giá, Bảng lương.
- Không đọc cột `TEMPLATE` (nội dung mẫu, nặng) ở đợt này.

## 4. Danh sách mẫu (bên phải)
- Chọn thư mục: hiện các mẫu `STATUS = 30` của thư mục đó, xếp theo `NAME` (so sánh theo văn hóa vi-VN, không phân biệt hoa thường). Mẫu `STATUS <> 30` không hiện. Mở khóa xong chọn sẵn thư mục đầu tiên.
- Chọn dòng mẫu chỉ tô sáng; chưa có hành động nào khác (không nhấp đúp, không menu). Không có link "Sửa mẫu".

## 5. Giao diện
- Theo token và `ThemeManager` (không hard-code màu); cây và danh sách có viền theo theme (`ThemedBorder`), chọn dòng bằng Primary/OnPrimary; hỗ trợ high-DPI, vùng bấm đủ cho cảm ứng. Chữ không bị cắt ở hai theme Cam Nắng và Xanh Biển.
- Không đưa SQL vào View/ViewModel: truy vấn ở một repository chỉ đọc mới (SQL tham số hóa).
- Mỗi file `.cs` mới tối đa 500 dòng.

## 6. Tiêu chí selftest
1. Mở nhóm Mẫu hóa đơn: chưa thấy cây và danh sách; thấy ô mật khẩu và nút Mở khóa.
2. Mật khẩu sai: báo lỗi, vẫn khóa, ô nhập được xóa. Mở khóa thành công kiểm qua hàm mở khóa dành cho kiểm thử (selftest không chứa mật khẩu thật, nên không gõ mật khẩu đúng); sau khi mở khóa thấy cây và danh sách. Mật khẩu không xuất hiện trong chuỗi nào của mã kiểm thử hay log.
3. Cây trên bản copy DATA.FDB có đúng 19 thư mục theo thứ tự §3; "Mẫu cơ bản" có 3 mẫu (Mẫu 80, Mẫu A4 nằm ngang, Mẫu A4 thẳng đứng).
4. Mẫu `STATUS <> 30` (ví dụ "Bao gia 54mm") không hiện; thư mục không còn mẫu đang dùng không hiện (thêm một mẫu `STATUS = 30` vào form chưa có mẫu trên bản copy DB thì thư mục đó xuất hiện).
5. Đóng rồi mở lại hộp Cấu hình trong cùng phiên: không phải nhập lại. Phiên mới (đăng xuất/đăng nhập lại, hoặc `AppSession.Current` đổi): khóa lại.
6. Không có thao tác ghi DB nào (schema và dữ liệu `STEMPLATE` không đổi). Selftest toàn bộ không thêm ca lỗi; chụp ảnh nhóm ở hai theme, xem chữ cắt.

## 7. Không làm ở đợt 1
Nút **Sửa mẫu** và trình thiết kế (đợt 2, §8), thêm/xóa/đổi tên mẫu, đổi mật khẩu, ghi `STEMPLATE`, in thử mẫu từ tab này.

## 8. Đợt 2: Sửa mẫu (trình thiết kế FastReport nhúng trong tab)

### 8.1 Kết quả thử DLL (02/12, trước khi viết đợt này)
- `Kazuko_FnB/lib/FastReport.DLL` giống hệt bản của app gốc (cùng mã băm SHA-256). Có lớp công khai `FastReport.Design.StandardDesigner.DesignerControl` (UserControl, constructor công khai; lớp cha `Designer` có `Report`, `CloseAll`, `AskSave`, lệnh `cmdOpen`, `cmdSave`…). Gán `designer.Report = report` thì nạp mẫu và hiển thị đúng (đã thử với "Mẫu in bill 80mm": logo, băng, các trường `[CompanyName]`, `[TIENHANG]`).
- Chưa thử: xem trước (Preview) của trình thiết kế khi không có dữ liệu; ghi mẫu về DB; đóng/mở nhiều tab; DPI cao.

### 8.2 Hành vi
- Trong tab Mẫu hóa đơn đã mở khóa, thêm link/nút **Sửa mẫu** (góc phải trên cạnh danh sách mẫu), bật khi đang chọn một mẫu. Chưa mở khóa thì không thấy (đã kiểm ở đợt 1). Bấm: hộp Cấu hình đóng, cửa sổ chính mở **tab mới** tên = tên mẫu, bên trong là trình thiết kế. Mở lại cùng mẫu (cùng `STEMPLATE.ID`) thì chuyển tới tab đã mở, không mở thêm.
- Tab có thanh công cụ riêng: **Cập nhật vào cơ sở dữ liệu**, **Khôi phục mẫu gốc**, **Xem trước** (dùng lệnh xem trước của trình thiết kế); phía dưới là trình thiết kế đầy đủ (File/Edit/View/Insert/Report/Data/Help, Data, Properties, Code/Page1).
- **Cập nhật vào cơ sở dữ liệu** (và Ctrl+S trong trình thiết kế): lưu mẫu thành XML UTF-8 có BOM (như mẫu hiện có), kiểm nạp lại được rồi mới ghi `STEMPLATE.TEMPLATE`, `TIMEMODIFIED`, `USERMODIFIEDID` của đúng mẫu đó; không ghi cột nào khác. Ghi vào lưu vết hoạt động nếu đang bật. Mẫu hỏng (không nạp lại được) thì báo lỗi, không ghi.
- Lưu thành file, mở file từ đĩa: tắt (mọi thay đổi đi vào DB qua nút Cập nhật).
- **Đóng tab khi còn thay đổi chưa cập nhật**: hỏi Cập nhật / Bỏ thay đổi / Ở lại. Không có thay đổi thì đóng thẳng.
- **Khôi phục mẫu gốc** (Chiến chốt 02/12): đọc bản gốc cùng `STEMPLATE.ID` trong `Data\TEMPLATE.FDB` (đi kèm bộ cài, cạnh DATA.FDB hoặc thư mục app, theo cách app tìm file mẫu CSDL khi Tạo mới). Hỏi xác nhận, nạp vào trình thiết kế và đánh dấu "chưa cập nhật" (chỉ ghi DB khi bấm Cập nhật). Không tìm thấy file hoặc ID thì báo "Không có bản gốc để khôi phục.", không đổi gì. Chỉ đọc `TEMPLATE.FDB`.
- Quyền: giống §2 (đã mở khóa trong phiên và mở được hộp Cấu hình). Khi mở tab kiểm lại; phiên đã khóa thì không mở.
- Sau khi sửa: mẫu dùng được ở hộp "CHỌN MẪU IN"; bật lại lựa chọn "Thiết kế mẫu in" ở hộp chọn mẫu nếu có (thay Q8 của `in-xuat-excel`).

### 8.3 Tiêu chí selftest
1. Nạp một mẫu thật vào trình thiết kế nhúng: `Report` có đúng số trang; không lỗi.
2. Cập nhật ghi đúng `TEMPLATE` của đúng mẫu trên bản copy DB, đọc lại thấy nội dung mới (nạp được, khác bản cũ), `TIMEMODIFIED` đổi, các mẫu khác và cột khác không đổi.
3. Mẫu hỏng (XML cắt cụt): báo lỗi, `TEMPLATE` giữ nguyên.
4. Khôi phục lấy đúng bản của cùng ID từ một `TEMPLATE.FDB` thử; ID không có thì báo, không đổi.
5. Đóng tab khi có thay đổi chưa cập nhật gọi hộp hỏi (trả lời qua hàm kiểm thử, không hộp thật); không thay đổi thì đóng thẳng.
6. Mở lại cùng mẫu chuyển về tab cũ; phiên khóa lại thì không mở được.
7. Mẫu đã sửa vẫn in được qua đường in thường (Prepare không lỗi).
8. Selftest toàn bộ không thêm ca lỗi; ảnh tab ở hai theme (chữ không cắt, thanh công cụ đúng màu).

### 8.4 Rủi ro đã biết
Xem trước của trình thiết kế có thể không chạy với dữ liệu trống; nếu vậy ghi rõ trong brief và để nút Xem trước báo "chưa có dữ liệu thử" thay vì lỗi. Trình thiết kế của FastReport tự vẽ theo bộ màu riêng (không theo ThemeManager); chấp nhận ở đợt này.
