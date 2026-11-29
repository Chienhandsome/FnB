# Đợt In 2: mẫu in, số phiếu, In danh sách, nhập Excel, Ctrl+P

- Trạng thái: **BẢN NHÁP, CHƯA DUYỆT** (Chiến chốt 28/11 là làm đợt này sau khi xem app gốc; 29/11 đã xem tab Mẫu hóa đơn, chưa xem In danh sách, nhập Excel, Ctrl+P). Không code khi chưa duyệt.
- Ngày: 2026-11-29. Mở rộng `in-xuat-excel/` (P0, P1a, P1b, P2, P3a, P4 đã làm; còn P3b, P5, P6 và các mục dưới).
- Loại: **nặng** (số phiếu đụng đánh số chứng từ; mẫu in có số tiền; nhập Excel ghi giá).

## 1. Mục tiêu
Phần in và cấu hình in của bản mới giống app gốc: chọn và sửa mẫu in, định dạng số phiếu, In danh sách, nhập Excel, Ctrl+P. Không đổi cấu trúc CSDL.

## 2. Phần A: Mẫu hóa đơn (quản lý và sửa mẫu in)
Đã bấm thử app gốc 29/11 (xem `_tmp/origin-shots/doi-chieu.md`, mục "Bổ sung 29/11"). Quyết định ngày 19/11 (`docs/huong-dan-kien-truc-va-ui-cho-claude.md`) đã chốt hướng **làm màn quản lý mẫu in và trình thiết kế nhúng**, với hai điều kiện: giấy phép FastReport (bản Open Source chưa chắc có Designer nhúng) và mật khẩu nhà phát triển **không hard-code**, đổi được trong cấu hình.
- Trong **Cấu hình toàn hệ thống** thêm tab **Mẫu hóa đơn**, khóa bằng mật khẩu nhà phát triển. Chưa mở khóa thì chỉ có dòng "Phần này dành cho nhà phát triển, mời bạn nhập mật khẩu:", ô nhập, nút **Mở khóa**. Mật khẩu **không ghi chữ rõ trong mã, spec hay log**; lưu dạng băm trong cấu hình, Admin đổi được. Mật khẩu ban đầu do Chiến đặt lúc triển khai.
- Sau khi mở khóa: **trái** cây thư mục mẫu (`STEMPLATE.PARENTID/PARENTDIR`, 19 thư mục theo loại chứng từ: Mẫu cơ bản, Chuyển bàn, Phiếu xuất kho, Thống kê, Phiếu nhập kho, Tồn quỹ, Hóa đơn bán hàng, Thống kê mặt hàng bán, Phiếu thu, Phiếu kiểm kê, Phiếu chi, In chế biến, Phiếu chuyển kho, Thống kê doanh thu, Tồn kho, Đặt hàng, Mặt hàng, Báo giá, Bảng lương); **phải** danh sách mẫu của thư mục đang chọn (`STEMPLATE`, `STATUS = 30`); link **Sửa mẫu** góc phải trên.
- **Sửa mẫu** mở **tab mới** trong cửa sổ chính (tên tab = tên mẫu), là **trình thiết kế FastReport** (File/Edit/View/Insert/Report/Data/Help, Data, Properties, Report Title/Summary, tab Code/Page1) và thanh công cụ riêng có **Preview** và nút **"Cập nhật vào cơ sở dữ liệu"** ghi mẫu về `STEMPLATE.TEMPLATE` (không ra file). Thoát khi chưa cập nhật thì hỏi. Có nút khôi phục mẫu gốc (đã chốt 19/11).
- Quyền: chỉ Admin hoặc người có chức năng "Cấu hình toàn hệ thống" và biết mật khẩu. Mọi lần cập nhật mẫu ghi vào lưu vết hoạt động nếu bật.
- **Việc kiểm trước khi code:** giấy phép và DLL FastReport có Designer nhúng được không; mở thử một mẫu thật (mẫu do FastReport phiên bản cũ tạo) trong Designer của bản mới; mẫu sửa xong in đúng ở hộp "CHỌN MẪU IN". Phần này **thay** Q8 của `in-xuat-excel` ("chưa làm Thiết kế mẫu in"): sau khi làm, bật lại lựa chọn "Thiết kế mẫu in" ở hộp chọn mẫu.

## 3. Phần B: tab Số phiếu — ĐÃ BIẾT CÚ PHÁP, CHƯA BIẾT NƠI LƯU
Gốc: tab **Số phiếu** liệt kê 11 chứng từ, mỗi dòng có ô định dạng (chỉ đọc) và nút "…" mở hộp **"Cấu hình cách sinh <chứng từ>"** (đã xem hộp Báo giá 29/11): ô **Mẫu** (sửa được, ví dụ `BG(yy)/(*****)`), dòng thông tin "Có 99999 chuỗi từ BG(yy)/00001 đến BG(yy)/99999" (tự tính theo mẫu), bảng hướng dẫn, nút **Ghi dữ liệu** và **Thoát**. Định dạng hiện tại: Báo giá `BG(yy)/(*****)`, Hóa đơn nhà hàng `(yy)(******)`, Phiếu nhập kho `PN(yy)/(*****)`, xuất kho `PX(yy)/(*****)`, chuyển kho `PCK(yy)/(*****)`, kiểm kê `PKK(yy)/(*****)`, Đặt hàng `DH(yy)/(*****)`, Phiếu thu `PT(yy)/(*****)`, Phiếu chi `PC(yy)/(*****)`, Phiếu thu công nợ `PTCN(yy)/(*****)`, Bảng lương: trống.
- **Cú pháp mẫu (đọc từ hộp gốc):**
  - `(*)` lặp N dấu sao = phần số tự tăng, N chữ số (tối đa 9). Ví dụ `HD(**)` gồm 99 số HD01 đến HD99; `HD(***)` gồm 999 số HD001 đến HD999.
  - `(MM)` tháng hiện tại; `(yy)` năm hiện tại 2 số cuối; `(yyyy)` năm 4 số; `(dd)` ngày hiện tại.
  - Mẫu có năm thì phần số chạy lại từ 01 đầu năm mới; có tháng thì chạy lại đầu tháng; có ngày thì chạy lại đầu ngày.
  - Dòng thông tin = số lượng chuỗi tối đa theo số dấu sao (N sao cho 10^N − 1 chuỗi).
- **Làm:** tab Số phiếu trong Cấu hình toàn hệ thống với 11 dòng, hộp "Cấu hình cách sinh <chứng từ>" như trên; bộ sinh số của từng chứng từ đọc định dạng này thay cho tiền tố hard-code (mặc định khi chưa cấu hình = các định dạng liệt kê ở trên). Bảng lương mặc định trống: giữ cách đặt tên hiện tại.
- **Đã biết nơi lưu và cách đếm (29/11, đổi thử trên bản chép, so DB trước/sau, đọc `DbUtils.GenSoHoaDon` của `No1Lib.Sys.DLL`):**
  - **Lưu định dạng:** cột `NOTEMPLATE` (VARCHAR(36)), **không có bảng riêng, không có bộ đếm lưu**. Hộp Báo giá bấm "Ghi dữ liệu" chỉ đổi `STABLEDESC.NOTEMPLATE` của dòng `TBAOGIA` (`BG(yy)/(*****)` → `BGT(yy)/(*****)`) và `TIMEMODIFIED`; quét mọi cột chữ của DB: không chỗ nào khác chứa chuỗi mới. Dòng có sẵn: `STABLEDESC` = `TBAOGIA` `BG(yy)/(*****)`, `TDATHANG` `DH(yy)/(*****)`, `TTANGGIAMDIEM` `TG(yy)/(*****)`, `TTHUONGPHAT` `TP(yy)/(*****)`; `SFORM.NOTEMPLATE` = Phiếu thu `PT`, Phiếu chi `PC`, Phiếu nhập kho `PN` (cả "Quản lý nhập kho" lẫn "Phiếu nhập kho"), Phiếu xuất kho `PX`, Phiếu chuyển kho `PCK`, Phiếu thu công nợ `PTCN`, Phiếu kiểm kê `PKK` (đều `(yy)/(*****)`), Hóa đơn nhà hàng `(yy)(******)`. Bảng lương: không có.
  - **Cách đếm (không có bộ đếm):** mỗi lần sinh số, thay `(yy)`/`(yyyy)`/`(MM)`/`(dd)` theo **ngày của phiếu** (không phải ngày hiện tại), rồi `SELECT MAX(<cột số phiếu>) FROM <bảng phiếu> WHERE độ dài = độ dài mẫu − 2 AND bắt đầu bằng phần trước `(*` AND kết thúc bằng phần sau `*)` [AND năm/tháng/ngày của cột ngày = của phiếu, tùy mẫu có `(yy|yyyy)`, `(MM)`, `(dd)`]`; số mới = phần số của MAX + 1, đệm số 0 cho đủ N chữ số; chưa có phiếu nào khớp thì `00…01`. Hàm nhận thêm điều kiện `where` tùy chọn. Hai tham số bảng/cột do nơi gọi truyền (ví dụ `TDATHANG`, `NAME`, `NGAY`).
  - **Hệ quả:** chạy lại theo năm/tháng/ngày chỉ nhờ điều kiện ngày trong truy vấn, mẫu không có `(yy)`/`(MM)`/`(dd)` thì đếm tiếp mãi. Đổi mẫu giữa chừng: số cũ khác tiền tố nên không khớp, số mới bắt đầu lại từ `00001`, số cũ giữ nguyên (không trùng vì tiền tố khác; nếu đổi đúng về mẫu cũ thì đếm tiếp sau số lớn nhất). MAX so chuỗi trên các số đúng độ dài. Hết chỗ (ví dụ sau `99999`): số mới là `100000` (dài hơn mẫu), lần sau truy vấn bỏ nó vì lệch độ dài, MAX vẫn `99999` nên lại sinh `100000`: **trùng số** (suy ra từ mã, chưa thử). Mẫu không có `(*`…`*)` hoặc `(*` đứng sau `*)` hoặc ô sao trộn ký tự khác: hàm trả **chuỗi rỗng**. Có hook `No1System.RaiseOnCustomGenSoHoaDon` cho mã tùy biến sửa mẫu trước khi sinh.
  - **`TSOHOADON`/`STABLEDESC.GENNO` không liên quan:** `TSOHOADON` (rỗng, cột `NGAY`, `SO`) là bộ đếm số hóa đơn nhà hàng theo cấu hình "quay vòng" (`SoHoaDonQuayVong`: Ngày/Tháng/Năm/Không), xóa dòng cũ hơn 30 ngày; `GENNO` = 30 ở dòng Báo giá không đổi khi ghi.
  - **Thử hộp Phiếu thu (29/11, bản chép, đã trả lại):** Ghi `PTX(yyyy)(MM)-(***)` chỉ đổi `SFORM.NOTEMPLATE` của dòng "Phiếu thu" (+`TIMEMODIFIED`), xác nhận các chứng từ `SFORM` lưu cùng kiểu. Hộp **có kiểm tra khi gõ**: mẫu không có `(*)` (ví dụ `PT(yy)`) hoặc để trống: hiện "Mặt nạ cần phải chứa chuỗi biến đổi (*)" và **khóa "Ghi dữ liệu"**. Hai nhóm `A(**)B(**)`: được ghi, dòng thông tin chỉ tính nhóm đầu ("99 chuỗi từ A01B(**)"). Mười dấu sao: ô Mẫu bị thay bằng chữ "(*) có độ dài tối đa là 9" (nút Ghi vẫn sáng, không ghi thử). Dòng thông tin hiện nguyên token ngày: "Có 999 chuỗi từ PTX(yyyy)(MM)-001". Hộp Phiếu thu lúc mở có thể ô Mẫu trống nếu phím Space lọt vào ô (nhấn Space khi nút đã mở sẵn bằng click).
  - **Thử hộp Phiếu nhập kho (29/11, bản chép, đã trả lại):** mở đúng `PN(yy)/(*****)`; ghi `PNK(dd)(MM)(yy)-(****)` (dòng thông tin "Có 9999 chuỗi từ PNK(dd)(MM)(yy)-0001") chỉ đổi `SFORM` dòng **"Phiếu nhập kho"**; dòng **"Quản lý nhập kho"** (cũng `PN(yy)/(*****)`) **không đổi**. Hai dòng không đồng bộ: bản mới ghi/đọc đúng dòng "Phiếu nhập kho" (chưa kiểm dòng "Quản lý nhập kho" có dùng để sinh số không). Lưu ý kỹ thuật: chạy `isql` trực tiếp lên một bản chụp làm đổi băm của file (header), so băm nên chụp bản riêng cho mỗi lần.
  - **Thử hộp Phiếu chi (29/11, bản chép, đã trả lại, băm trùng bản chụp ngay trước):** mở đúng `PC(yy)/(*****)`; ghi `PCH-(yyyy)-(**)` ("Có 99 chuỗi từ PCH-(yyyy)-01 đến PCH-(yyyy)-99") chỉ đổi `SFORM` dòng "Phiếu chi" (một dòng duy nhất). Ký tự `-` và số sao 2 chấp nhận bình thường. Cách mở hộp: click nút "…" lấy focus, rồi Space.
  - **Chưa chắc / chưa thử:** hộp có chặn mẫu sai hay không (chỉ thử một mẫu đúng); mẫu 2 nhóm `(*)`; hộp của 10 chứng từ còn lại (suy ra cùng cú pháp nhờ cùng cột `NOTEMPLATE`); các chứng từ "Hóa đơn bán hàng" đọc `SFORM.NOTEMPLATE` nhưng chưa tìm chỗ sinh số hóa đơn bán hàng, có thể dùng `TSOHOADON`. Nút "…" ở hộp cấu hình phải nhấn Space (click chuột chỉ lấy focus).
- **Hộp "…" Phiếu thu, Phiếu chi, Phiếu nhập kho, ... có cùng cú pháp** (đã xem Báo giá; các hộp khác chưa mở, đề xuất giống).

## 4. Phần C: In danh sách (P3b) — CHƯA ĐỦ THÔNG TIN
- 3 mẫu lưới "Mẫu 80", "Mẫu A4 nằm ngang", "Mẫu A4 thẳng đứng" chính là mẫu mở được bằng Sửa mẫu ở phần A: **chỉ có tiêu đề (`[CompanyName]`, `[CompanyAddress]`, `[CompanyPhone]`, `[CompanyEmail]`, `[TIÊU ĐỀ BÁO CÁO]`, `[Tham số báo cáo]`) và chân chữ ký ("Trưởng phòng", "Người lập"), không có băng dữ liệu**; app gốc thêm bảng theo cột đã tích lúc chạy.
- **Chưa biết:** hộp "Cấu hình trang in" (tích cột, độ rộng cột, khổ giấy); nút hay menu nào mở (menu chuột phải "In danh sách").
- **Cần làm trước:** Chiến mở "In danh sách" ở Danh mục mặt hàng của app gốc, tôi chụp hộp cấu hình và trang xem trước.

## 5. Phần D: nhập Excel (P5) — CHƯA ĐỦ THÔNG TIN, tách spec riêng như đã duyệt
Ghi dữ liệu, có thể hỏng giá/kho. Chưa xem: Thêm nhanh, Cập nhật nhanh, Nhập Excel ở Danh mục mặt hàng; nhập Excel ở Đặt hàng. Biết từ mã gốc: mẫu xuất của "Tồn kho ban đầu" có cột "Mã sẵn có", "Mã hàng", "Tên hàng", "Tồn", "Giá vốn". Cần ảnh hộp chọn file, bước xem trước, cách báo dòng lỗi, ghi đè hay cộng dồn.

## 6. Phần E: Ctrl+P ở hộp sửa (P6) — CHƯA ĐỦ THÔNG TIN
Chưa xem app gốc in gì khi bấm Ctrl+P trong hộp sửa mặt hàng, bàn, khu vực. Giữ "chưa hỗ trợ" tới khi xem.

## 7. Thứ tự đề xuất
1. Chốt giấy phép FastReport Designer (điều kiện của phần A). Nếu được: duyệt phần A và làm ngay màn Mẫu hóa đơn + Sửa mẫu.
2. Chiến mở giúp các chỗ ở mục 9; tôi chụp rồi viết phần B, C, D, E, duyệt từng phần.
3. Khi duyệt: giao agy theo `workflow-agy.md`, mỗi phần một chức năng.

## 8. Tiêu chí selftest (cho phần A; phần khác bổ sung khi có thông tin)
1. Tab Mẫu hóa đơn khóa khi mở; sai mật khẩu không mở; đúng mật khẩu mở và hiện đủ 19 thư mục.
2. Chọn thư mục hiện đúng các mẫu `STEMPLATE` của thư mục đó; thư mục rỗng hiện danh sách rỗng.
3. Sửa mẫu mở tab với tên mẫu; "Cập nhật vào cơ sở dữ liệu" ghi `TEMPLATE` và mở lại thấy bản mới; Thoát khi chưa cập nhật thì hỏi.
4. Người không có quyền không thấy tab hoặc không sửa được; mật khẩu không xuất hiện ở log.
5. Mẫu đã sửa dùng được ở hộp "CHỌN MẪU IN".

## 9. Câu hỏi cho Chiến
| # | Câu hỏi | Đề xuất |
|---|---|---|
| A1 | Giấy phép FastReport có Designer nhúng không? (điều kiện của quyết định 19/11) | Kiểm DLL đã chép trước khi code; hỏi sếp nếu cần mua |
| A2 | Mật khẩu ban đầu của tab Mẫu hóa đơn | Chiến đặt khi triển khai; lưu băm; đổi được |
| B1 | Cho tôi đổi thử một định dạng Số phiếu trên **bản chép** app gốc để tìm nơi lưu | Bấm Ghi dữ liệu một lần trên bản chép, so DB trước và sau |
| C1 | Mở "In danh sách" ở Danh mục mặt hàng | Chiến mở, tôi chụp |
| D1 | Xem nhập Excel (Thêm nhanh, Cập nhật nhanh) và Ctrl+P | Làm sau, cùng cách |
