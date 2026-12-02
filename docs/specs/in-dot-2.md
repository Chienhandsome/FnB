# Đợt In 2: mẫu in, số phiếu, In danh sách, nhập Excel, Ctrl+P

- Trạng thái: **Phần A: ĐÃ DUYỆT đợt 1 (Chiến, 02/12/2026), đợt 2 chờ thử DLL; phần B đã duyệt (tách `so-phieu.md`); phần C, D, E CHƯA DUYỆT** (Chiến chốt 28/11 là làm đợt này sau khi xem app gốc; 29/11 đã xem tab Mẫu hóa đơn, chưa xem In danh sách, nhập Excel, Ctrl+P). Không code phần chưa duyệt.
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

## 4. Phần C: In danh sách (P3b) — CHƯA ĐỦ THÔNG TIN
- 3 mẫu lưới "Mẫu 80", "Mẫu A4 nằm ngang", "Mẫu A4 thẳng đứng" chính là mẫu mở được bằng Sửa mẫu ở phần A: **chỉ có tiêu đề (`[CompanyName]`, `[CompanyAddress]`, `[CompanyPhone]`, `[CompanyEmail]`, `[TIÊU ĐỀ BÁO CÁO]`, `[Tham số báo cáo]`) và chân chữ ký ("Trưởng phòng", "Người lập"), không có băng dữ liệu**; app gốc thêm bảng theo cột đã tích lúc chạy.
- **Chưa biết:** hộp "Cấu hình trang in" (tích cột, độ rộng cột, khổ giấy); nút hay menu nào mở (menu chuột phải "In danh sách").
- **Cần làm trước:** Chiến mở "In danh sách" ở Danh mục mặt hàng của app gốc, tôi chụp hộp cấu hình và trang xem trước.

## 5. Phần D: nhập Excel (P5) — CHƯA ĐỦ THÔNG TIN, tách spec riêng như đã duyệt
Ghi dữ liệu, có thể hỏng giá/kho. Chưa xem: Thêm nhanh, Cập nhật nhanh, Nhập Excel ở Danh mục mặt hàng; nhập Excel ở Đặt hàng. Biết từ mã gốc: mẫu xuất của "Tồn kho ban đầu" có cột "Mã sẵn có", "Mã hàng", "Tên hàng", "Tồn", "Giá vốn". Cần ảnh hộp chọn file, bước xem trước, cách báo dòng lỗi, ghi đè hay cộng dồn.

## 6. Phần E: Ctrl+P ở hộp sửa (P6) — CHƯA ĐỦ THÔNG TIN
Chưa xem app gốc in gì khi bấm Ctrl+P trong hộp sửa mặt hàng, bàn, khu vực. Giữ "chưa hỗ trợ" tới khi xem.

## 7. Thứ tự đề xuất
1. Phần A đợt 1 đã duyệt 02/12: làm tab Mẫu hóa đơn (khóa, cây, danh sách). Đợt 2 (Sửa mẫu): thử DLL FastReport trước (DLL có sẵn 56 lớp `FastReport.Design.*` nhưng chưa thấy lớp cửa sổ thiết kế; chưa xác nhận nhúng được), rồi hỏi Chiến duyệt.
2. **Phần B đã duyệt (29/11), tách sang `so-phieu.md`**; phần C, D, E còn chờ Chiến mở app gốc giúp ở mục 9.
3. Khi duyệt: giao agy theo `workflow-agy.md`, mỗi phần một chức năng.

## 8. Tiêu chí selftest (phần A ở đây; phần B ở `so-phieu.md` mục B.6; phần khác bổ sung khi có thông tin)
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
| C1 | Mở "In danh sách" ở Danh mục mặt hàng | Chiến mở, tôi chụp |
| D1 | Xem nhập Excel (Thêm nhanh, Cập nhật nhanh) và Ctrl+P | Làm sau, cùng cách |
