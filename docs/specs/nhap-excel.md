# Spec: nhập Excel (đơn đặt hàng, Danh mục mặt hàng)

- Trạng thái: **ĐÃ DUYỆT, chưa code** (Chiến duyệt 02/12/2026, N1–N5 theo đề xuất ở §5). Loại: **nặng** (ghi giá, mặt hàng). Phạm vi code: đợt 1 và đợt 2; mục §4 chưa duyệt.
- Phần D tách từ [`in-dot-2.md`](in-dot-2.md). Nguồn: bấm thử app gốc 02/12 trên bản chép; ảnh `D1`–`D16` và `ghi-chep.md` ở `fnb-agy-work/_tmp/_origin-shots/muc-b/`.
- Không đổi cấu trúc CSDL.

## 1. Hiện trạng bản mới
- Báo giá đã nhập Excel được (`QuoteExcelImporter`, `QuoteExcelImportDialog`, luật ở `bao-gia-ban-hang.md`).
- Đặt hàng: nút **Nhập từ excel** báo chưa hỗ trợ.
- Danh mục mặt hàng: **Thêm excel**, Thêm nhanh, Cập nhật nhanh, **Import định lượng** chưa hỗ trợ.

## 2. Đợt 1: nhập Excel vào đơn đặt hàng

### 2.1 App gốc đã thấy
- Bấm nút mở thẳng hộp chọn file `.xls/.xlsx`, rồi hộp ghép cột "Thêm từ excel" (có Tự động chọn).
- File từ **Xuất excel** của lưới: Mặt hàng, ĐVT, Số lượng, Đơn giá, Giảm giá %, Thành tiền, Ghi chú.
- Tự động chọn không nhận cột "Mặt hàng"; không chọn tay "Tên hàng" thì báo "Mời bạn chọn cột 'Tên hàng'".
- Một tên không tồn tại: báo "Mã hàng 'KHONG CO' không tồn tại trong hệ thống", **không thêm dòng nào**.
- Hai dòng cùng mặt hàng **không gộp**. Đơn giá trống thành **0**. Cột Ghi chú trong file có chữ, đã ghép, nhưng lưới để trống.
- 2 × 999 giảm 10% = 1.798; thêm 1 × 999 và một dòng giá 0 thì tổng cộng 2.797.

### 2.2 Đề xuất
- Dùng lại bộ nhập và hộp của Báo giá: cùng luật đọc số, bỏ dòng số lượng trống/0/âm, lỗi thì hủy cả đợt, không gộp, giá trống = 0, ghi chú để trống.
- Tự động chọn nhận cả "Mặt hàng" (code hiện có đã nhận), nên file app tự xuất nhập lại được ngay.
- Đơn vị tính, mã hàng, 2 đơn vị tính: theo cấu hình như Báo giá. Dòng thêm vào đi qua cùng cách tính tiền của Đặt hàng.
- Chỉ đổ vào lưới; CSDL chỉ ghi khi bấm Lưu.

### 2.3 Selftest
1. File do Xuất excel của lưới tạo ra nhập lại được, cùng số dòng, số lượng, đơn giá, % giảm.
2. Ví dụ §2.1 cho đúng 1.798, 999, 0 và tổng 2.797.
3. Có một mặt hàng không tồn tại: báo lỗi, lưới không đổi.
4. Hai dòng cùng mặt hàng giữ hai dòng; dòng có sẵn không đổi.
5. Chưa bấm Lưu thì CSDL không đổi.

## 3. Đợt 2: Thêm nhanh mặt hàng từ Excel

### 3.1 App gốc đã thấy
- **Thêm excel** mở "Thêm nhanh": lưới (thêm dòng, xóa, dán, chọn file) và khung **Các thuộc tính chung** có ô tích cho từng trường.
- **Chọn file Excel**: xuất file mẫu (cột đang hiển thị, hoặc tất cả cột) hoặc chọn file; sau đó ghép cột.
- Mẫu tất cả cột: Ghi chú, Tên mặt hàng, Nhóm mặt hàng, Giá bán, Đơn vị tính, Giá nhập, Tồn tối thiểu, Tồn tối đa, Ảnh, Hoa hồng, Giá vốn, Đơn vị tính chẵn, Quy đổi, Giá bán chẵn, Đối tác ký gửi, Mặc định giảm giá, Mặc định giảm tiền, Tạm khóa, Loại mặt hàng, Giá theo thời giá.
- Nhóm hoặc đơn vị tính chưa có: hỏi thêm, rồi **ghi ngay vào CSDL**, hủy phiếu nhập vẫn còn.
- Giá gõ "abc" thành trống, không báo.
- Chấp nhận: "Trường 'Tên mặt hàng' không được phép trống!"; "Mặt hàng 'tttâ' đã tồn tại trong hệ thống!" (tô hồng, không ghi đè; **Xóa dữ liệu lỗi** bỏ dòng đó). Đang lỗi thì không lưu dòng nào.
- Lưu được dòng **không có Loại mặt hàng**.

### 3.2 Bản mới (chỗ khác gốc xem §5)
- Phạm vi: chọn file, ghép cột, xem trước trên lưới, thuộc tính chung, xóa dòng lỗi, lưu. Chưa làm gõ tay/dán và cột Ảnh.
- Nhóm, đơn vị tính mới và mặt hàng ghi trong **một giao dịch** lúc Chấp nhận.
- Ô số không đọc được thì báo lỗi dòng, không lặng lẽ để trống.
- **Loại mặt hàng bắt buộc** (theo từng dòng hoặc thuộc tính chung); thiếu thì báo lỗi dòng.
- Dùng cùng luật kiểm và ghi mặt hàng với hộp MẶT HÀNG - THÊM; quyền như nút Thêm mới.

### 3.3 Selftest
1. File mẫu xuất ra có đúng cột; nhập lại tự ghép đủ.
2. Tên trống, tên trùng (với CSDL hoặc trong file): báo đúng, không ghi dòng nào; xóa dòng lỗi rồi lưu được.
3. Nhóm/đơn vị mới: Hủy thì CSDL không đổi; Chấp nhận thì tạo đúng một lần.
4. Mặt hàng đã lưu có giá, đơn vị, nhóm, loại đúng file và thuộc tính chung.
5. Người không có quyền thêm không mở được.
6. Giá "abc" và dòng thiếu Loại mặt hàng bị báo lỗi, không ghi gì.

## 4. Chưa đưa vào (thiếu thông tin)
- **Cập nhật nhanh (excel):** hộp giống Thêm nhanh (không có thêm/dán dòng). Bấm Chấp nhận thì app gốc biến mất, không có sự kiện crash, giá không đổi. Chưa biết khớp theo gì, ghi đè trường nào.
- **Import định lượng:** chưa mở.
- **Thêm excel ở Danh mục bàn:** thấy nút, chưa mở.
- Đơn đặt hàng: chưa thử đơn vị tính sai, số lượng trống/0/âm, nhập khi lưới đã có dòng.

## 5. Quyết định của Chiến (02/12/2026)
| # | Câu hỏi | Quyết định |
|---|---|---|
| N1 | Đơn giá trống trong file đặt hàng: gốc cho **0**. Ví dụ NHAP MOI 1 giá bán 15.000, SL 3: ra 0 đồng, không phải 45.000. | Giữ 0 như gốc |
| N2 | Nhóm/đơn vị mới: gốc ghi ngay dù hủy. | Chỉ ghi khi Chấp nhận |
| N3 | Giá "abc": gốc để trống không báo. | Báo lỗi |
| N4 | Dòng không có Loại mặt hàng: gốc vẫn lưu. | Bắt buộc chọn (từng dòng hoặc thuộc tính chung) |
| N5 | Cập nhật nhanh, Import định lượng | Để sau, bấm thử thêm rồi bổ sung |
