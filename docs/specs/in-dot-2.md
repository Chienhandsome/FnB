# Đợt In 2: mẫu in, số phiếu, In danh sách, nhập Excel, Ctrl+P

- Trạng thái: **Phần A: đợt 1 và 2 đã làm; phần B đã duyệt (tách `so-phieu.md`); phần C đợt 1 đã làm (`in-danh-sach.md`), còn đợt 2; phần E ĐÓNG (Chiến duyệt 02/12/2026 theo đề xuất); phần D tách sang [`nhap-excel.md`](nhap-excel.md), đã duyệt.**
- Ngày: 2026-11-29. Mở rộng `in-xuat-excel/` (P0, P1a, P1b, P2, P3a, P4 đã làm; còn P3b, P5, P6 và các mục dưới).
- Loại: **nặng** (số phiếu đụng đánh số chứng từ; mẫu in có số tiền; nhập Excel ghi giá).

## 1. Mục tiêu
Phần in và cấu hình in của bản mới giống app gốc: chọn và sửa mẫu in, định dạng số phiếu, In danh sách, nhập Excel, Ctrl+P. Không đổi cấu trúc CSDL.

## 2. Phần A: Mẫu hóa đơn (quản lý và sửa mẫu in)
Đã bấm thử app gốc 29/11 (xem `_tmp/origin-shots/doi-chieu.md`, mục "Bổ sung 29/11"). Quyết định ngày 19/11 (`docs/huong-dan-kien-truc-va-ui-cho-claude.md`) đã chốt hướng **làm màn quản lý mẫu in và trình thiết kế nhúng**, với hai điều kiện: giấy phép FastReport (bản Open Source chưa chắc có Designer nhúng) và mật khẩu nhà phát triển **không hard-code**, đổi được trong cấu hình.
- Trong **Cấu hình toàn hệ thống** thêm tab **Mẫu hóa đơn**, khóa bằng mật khẩu nhà phát triển. Chưa mở khóa thì chỉ có dòng "Phần này dành cho nhà phát triển, mời bạn nhập mật khẩu:", ô nhập, nút **Mở khóa**. **Chiến chốt 02/12 (thay quyết định cũ "lưu băm trong cấu hình, đổi được"):** mật khẩu **cố định trong code, không sửa được** (không có màn đổi, không lưu cấu hình). Mã so sánh bằng **giá trị băm** nằm trong code, không để chuỗi rõ trong mã/exe/log; spec không ghi mật khẩu. **Mỗi lần đăng xuất hoặc tắt app mở lại phải nhập lại** (trạng thái mở khóa chỉ giữ trong phiên đăng nhập, không lưu đĩa).
- Sau khi mở khóa: **trái** cây thư mục mẫu (`STEMPLATE.PARENTID/PARENTDIR`, 19 thư mục theo loại chứng từ: Mẫu cơ bản, Chuyển bàn, Phiếu xuất kho, Thống kê, Phiếu nhập kho, Tồn quỹ, Hóa đơn bán hàng, Thống kê mặt hàng bán, Phiếu thu, Phiếu kiểm kê, Phiếu chi, In chế biến, Phiếu chuyển kho, Thống kê doanh thu, Tồn kho, Đặt hàng, Mặt hàng, Báo giá, Bảng lương); **phải** danh sách mẫu của thư mục đang chọn (`STEMPLATE`, `STATUS = 30`); link **Sửa mẫu** góc phải trên.
- **Đợt 1 ĐÃ XONG (code `aa5d5fc`) và đợt 2 Sửa mẫu ĐÃ XONG (code `33abcfc`), 02/12**, spec riêng: [`mau-hoa-don.md`](mau-hoa-don.md) (cách dựng cây 19 thư mục từ `SFORM`/`STABLEDESC` và thứ tự đã đối chiếu 02/12).
- **Chia đợt (Chiến chốt 02/12):** **Đợt 1** = tab Mẫu hóa đơn khóa mật khẩu + cây 19 thư mục + danh sách mẫu, **chỉ xem và chọn** (không thêm, xóa, đổi tên mẫu); nút/link Sửa mẫu chưa có (ẩn). **Đợt 2** = Sửa mẫu (trình thiết kế FastReport), chỉ làm sau khi thử DLL trong `Kazuko_FnB/lib` mở được một mẫu thật; đợt 2 cần duyệt lại khi có kết quả thử.
- **Sửa mẫu (đợt 2)** mở **tab mới** trong cửa sổ chính (tên tab = tên mẫu), là **trình thiết kế FastReport** (File/Edit/View/Insert/Report/Data/Help, Data, Properties, Report Title/Summary, tab Code/Page1) và thanh công cụ riêng có **Preview** và nút **"Cập nhật vào cơ sở dữ liệu"** ghi mẫu về `STEMPLATE.TEMPLATE` (không ra file). Thoát khi chưa cập nhật thì hỏi. Có nút khôi phục mẫu gốc (đã chốt 19/11).
- Quyền: chỉ Admin hoặc người có chức năng "Cấu hình toàn hệ thống" và biết mật khẩu. Mọi lần cập nhật mẫu ghi vào lưu vết hoạt động nếu bật.
- **Việc kiểm trước khi code:** giấy phép và DLL FastReport có Designer nhúng được không; mở thử một mẫu thật (mẫu do FastReport phiên bản cũ tạo) trong Designer của bản mới; mẫu sửa xong in đúng ở hộp "CHỌN MẪU IN". Phần này **thay** Q8 của `in-xuat-excel` ("chưa làm Thiết kế mẫu in"): sau khi làm, bật lại lựa chọn "Thiết kế mẫu in" ở hộp chọn mẫu.

## 3. Phần B: tab Số phiếu và bộ sinh số chứng từ — ĐÃ DUYỆT 29/11, TÁCH SANG `so-phieu.md`
Chiến duyệt 29/11/2026 (kể cả câu B2 đến B5 theo đề xuất). Nội dung đầy đủ, tiêu chí selftest và bằng chứng từ app gốc nằm ở [`so-phieu.md`](so-phieu.md). Tóm tắt: định dạng ở `NOTEMPLATE` (`STABLEDESC` hoặc `SFORM`), không có bộ đếm riêng, số kế = số lớn nhất khớp mẫu + 1; tab Số phiếu 11 dòng với hộp "Cấu hình cách sinh"; mọi chứng từ đọc `NOTEMPLATE` thay vì ghi cứng.

## 4. Phần C: In danh sách (P3b) — ĐÃ DUYỆT 02/12

### 4.1 App gốc (bấm thử 02/12, bản chép; ảnh `C1`–`C4` ở `fnb-agy-work/_tmp/_origin-shots/muc-b/`)
- Mở bằng nút **In** trên thanh công cụ Danh mục mặt hàng; menu chuột phải có **In danh sách** (chưa bấm mục menu, coi là cùng hộp).
- Hộp **"In lưới" / "Cấu hình trang in"**: **Tiêu đề** (điền sẵn "Mặt hàng"), **Ghi chú**, **Mẫu in** (Mẫu 80, Mẫu A4 nằm ngang, Mẫu A4 thẳng đứng), **Cột hiển thị** (mỗi cột lưới một ô tích, mặc định tích hết), **In cột số thứ tự** (mặc định tích); nút **Hiển thị**, **Thoát**. Không có ô chỉnh độ rộng cột hay khổ giấy.
- **Hiển thị** mở cửa sổ xem trước "In danh sách": đầu trang công ty, tiêu đề, bảng đúng các cột đã tích, chân "Trưởng phòng" / "Người lập". Cột đúng/sai in chữ `True`/`False`. Mẫu 80 vẫn nhét đủ cột nên chữ bị bẻ dọc.
- **Chưa xem:** A4 nằm ngang, trường Ghi chú in ở đâu, in khi lưới đang lọc.

### 4.2 Đề xuất bản mới
- Hộp giống app gốc, theo style chung; dựng bảng lúc chạy trên mẫu `STEMPLATE` (mẫu không có băng dữ liệu). **Việc kiểm trước khi code:** thử thêm băng và bảng vào mẫu thật bằng `FastReport.DLL` 1.2.47.
- Dữ liệu in là đúng các dòng và thứ tự đang hiện trên lưới. Cột bị chặn quyền không có trong danh sách chọn và không có trong bản in (quy tắc N3).
- Cột đúng/sai in **"x"** khi đúng, để trống khi sai (C1, khác gốc). Mẫu 80 giữ như gốc, người dùng tự bỏ tích cột (C2).
- Độ rộng cột chia theo tỉ lệ độ rộng trên lưới, vừa khít khổ giấy.
- Đợt 1: thành phần dùng chung và Danh mục mặt hàng. Đợt 2: các chỗ "In danh sách" còn lại đang báo chưa hỗ trợ (danh mục bàn, khách hàng, đặt hàng, lưới chi tiết).

### 4.3 Selftest
1. Hộp mở với tiêu đề đúng tên danh sách, 3 mẫu, mọi cột đang hiện được tích.
2. Bỏ tích một cột thì bản dựng không có cột đó; tắt "In cột số thứ tự" thì không có cột STT.
3. Số dòng và thứ tự bằng lưới (kể cả đang lọc); giá trị số định dạng như lưới.
4. Người không có quyền xem giá vốn: không có cột đó ở hộp lẫn bản in.
5. Cả 3 mẫu dựng được, đọc lại chữ trên trang thấy đủ tiêu đề cột; không ghi CSDL.

## 5. Phần D: nhập Excel (P5)
Tách sang [`nhap-excel.md`](nhap-excel.md) như đã duyệt ở `in-xuat-excel` (Q6).

## 6. Phần E: Ctrl+P ở hộp sửa (P6) — ĐÓNG (Chiến, 02/12)
- App gốc (02/12): ở hộp **MẶT HÀNG - SỬA** tiêu đề ghi "Ctrl+P: In" nhưng bấm Ctrl+P **không có gì xảy ra** (không hộp, không lệnh in); menu Phím tắt không có mục In. Hộp **BÀN - SỬA** cũng không có gì. Khu vực chưa thử. Thử khi chưa sửa gì trong hộp.
- Quyết định: **không code**. Bản mới hiện không xử lý Ctrl+P ở các hộp này, tức đã giống. Đóng P6.

## 7. Thứ tự đề xuất
1. Phần A và B đã làm.
2. Duyệt và làm D đợt 1 (nhập Excel đơn đặt hàng), rồi C, rồi D đợt 2 (`nhap-excel.md`).
3. Giao theo `workflow-agy.md`, mỗi đợt một chức năng.

## 8. Tiêu chí selftest phần A (phần B ở `so-phieu.md` mục B.6; phần C ở §4.3; phần D ở `nhap-excel.md`)
1. Tab Mẫu hóa đơn khóa khi mở; sai mật khẩu không mở; đúng mật khẩu mở và hiện đủ 19 thư mục.
2. Chọn thư mục hiện đúng các mẫu `STEMPLATE` của thư mục đó; thư mục rỗng hiện danh sách rỗng.
3. Sửa mẫu mở tab với tên mẫu; "Cập nhật vào cơ sở dữ liệu" ghi `TEMPLATE` và mở lại thấy bản mới; Thoát khi chưa cập nhật thì hỏi.
4. Người không có quyền không thấy tab hoặc không sửa được; mật khẩu không xuất hiện ở log.
5. Mẫu đã sửa dùng được ở hộp "CHỌN MẪU IN".

## 9. Câu hỏi cho Chiến
| # | Câu hỏi | Đề xuất |
|---|---|---|
| A1 | Giấy phép FastReport có Designer nhúng không? (điều kiện của quyết định 19/11) | Chỉ ảnh hưởng đợt 2. Kiểm DLL trước khi làm đợt 2; hỏi sếp nếu cần mua |
| A2 | (xong 02/12) Mật khẩu tab Mẫu hóa đơn | Cố định trong code (băm), không đổi được, nhập lại mỗi phiên |
| B1 | (xong 29/11) Đổi thử định dạng Số phiếu trên bản chép app gốc | Đã làm, kết quả ở §3 |
| C1 | (xong 02/12) Cột đúng/sai | In "x" / để trống |
| C2 | (xong 02/12) Mẫu 80 bẻ chữ dọc | Giữ như gốc |
| E1 | (xong 02/12) Ctrl+P | Đóng, không code |
