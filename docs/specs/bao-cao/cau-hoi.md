# Câu hỏi cho Chiến và việc CHỜ bấm app gốc

Chiến duyệt 30/11: theo đề xuất của Claude ở mọi câu (Q1 chốt "sửa bug tiền"). Các CHỜ bên dưới vẫn mở.

## Câu hỏi

**Q1. Y hệt app gốc "gồm cả bug" hay sửa bug?** **ĐÃ CHỐT 30/11 (Chiến): "Sửa bug tiền"** = theo đề xuất bên dưới: y hệt mọi công thức, riêng lỗi in sai tiền rõ ràng (B-NCC, B-THANG12, B-NGAY, B-TOTAL) thì sửa; Q2 và Q7 theo đó đã được trả lời (sửa). Q3-Q6 giữ y hệt, chờ Chiến duyệt riêng. (câu chặn lớn nhất, quyết một lần cho cả menu)
- Đề xuất: **y hệt mọi công thức**, riêng các lỗi in sai **tiền rõ ràng** (B-NCC, B-THANG12, B-NGAY, B-TOTAL ở `nghiep-vu.md` §6) thì **sửa**; KQKD đã sửa sẵn trên `main` theo spec duyệt ngày 25/11. Các chỗ chưa rõ ý đồ (Q3-Q6) giữ y hệt và ghi chú trên màn.
- Nếu chọn "y hệt tuyệt đối": app mới in công nợ NCC 14 triệu khi thật chỉ nợ 6 triệu, và hai báo cáo tháng cộng sai ô ngày 18, 19, 24.

**Q2. Tổng hợp công nợ nhà cung cấp: sửa dấu phiếu chi?**
| | Mua chịu 10.000.000, trả bằng phiếu chi 4.000.000 |
|---|---|
| Báo cáo "Công nợ NCC" theo kỳ, Đối chiếu, màn Công nợ app mới | nợ **6.000.000** |
| Tổng hợp công nợ NCC của app gốc | nợ **14.000.000** |
- Đề xuất: **sửa theo 6.000.000** và bỏ qua phiếu đánh dấu "không thay đổi công nợ" như 3 báo cáo còn lại. (Một phiếu có `KHONGTHAYDOICONGNO = 30` 3.000.000: gốc cộng thêm vào nợ, sau sửa thì bỏ.)

**Q3. Báo cáo tồn quỹ: phiếu xuất trả nhà cung cấp (`LOAI = 2`) là thu hay chi?**
- Phiếu xuất trả NCC 2.000.000 (NCC trả lại tiền mặt), ngày 10/12. Báo cáo kỳ 1-31/12: dòng này là **thu +2.000.000** (`query.sql:22`). Báo cáo kỳ 1-31/1, tồn đầu kỳ tính phiếu này là **−2.000.000** (`code.cs:43`). Tồn cuối tháng 12 và tồn đầu tháng 1 lệch 4.000.000.
- Đề xuất: **y hệt** (làm đúng như gốc, ghi chú trên màn) cho đến khi Chiến thử app gốc (CHỜ-6); màn Tồn quỹ chuẩn (`quy-tien.md`) giữ nguyên.

**Q4. Lãi gộp: dòng "GIẢM GIÁ TỔNG BILL" chi tiết và tổng hợp ra hai số khác nhau**
- Kỳ có bill đã thanh toán giảm 10.000 và bill **chưa** thanh toán giảm 5.000: bản **chi tiết theo hóa đơn** trừ 15.000, bản **tổng hợp theo mặt hàng** trừ 10.000 (và tổng lãi lệch theo).
- Đề xuất: **y hệt**, thêm một dòng chú thích dưới báo cáo ("gồm cả bill chưa thanh toán").

**Q5. Lãi gộp tổng hợp (giá nhập): chia `QUYDOI`, ba bản còn lại nhân**
- Thùng 24 lon, `GIANHAP` 240.000, bán 1 thùng: bản tổng hợp giá nhập tính vốn đơn vị 10.000 (chia 24), ba bản kia tính theo đơn vị bán. DB mẫu chưa có mặt hàng đơn vị chẵn nào nên chưa biết `GIANHAP` lưu theo thùng hay theo lon.
- Đề xuất: **y hệt**; Chiến cho một mặt hàng thật có hai đơn vị để thử trên app gốc (CHỜ-7).

**Q6. Tổng hợp xuất nhập tồn: giá trị tính theo giá vốn mới nhất, không theo giá từng phiếu**
- Nhập 10 cái giá vốn 10.000 tháng trước; tháng này giá vốn đổi 12.000, xuất 4. Báo cáo tháng này in tồn đầu 10 = **120.000**, xuất 4 = **48.000**, tồn 6 = 72.000 (đều theo 12.000), dù kho thực nhập với 10.000.
- Đề xuất: **y hệt** (hành vi đã ĐỌC, `nghiep-vu.md` §5). Ghi chú: tài liệu cũ nói "tồn 0 vẫn in giá trị khác 0", mã đã đọc không cho ra trường hợp đó.

**Q7. Hai bug biểu đồ và hai báo cáo bán theo tháng** (nếu Q1 = đề xuất thì đã trả lời)
- Biểu đồ tháng trong năm không có tháng 12, nhãn năm nay/năm ngoái đảo; biểu đồ ngày trong tháng không có nhãn ngày; báo cáo giá trị/số lượng theo tháng cộng nhầm ô ngày 18, 19, 24. Đề xuất: sửa cả bốn.

**Q8. Tên mục và thứ tự trong menu**
- DB lưu tên chữ hoa ("BÁO CÁO BÁN HÀNG THEO NGÀY"), code đang hiển thị chữ thường ("Báo cáo bán hàng theo ngày"). Đề xuất: giữ kiểu code (chữ hoa đầu, như các menu khác), thứ tự theo `SORTORDER`, chèn nhóm "Báo cáo kho hàng" sau "Báo cáo đặt hàng". Cần xác nhận với app gốc (CHỜ-2).

**Q9. Quyền xem báo cáo**
- App gốc có bảng `SREPORTROLE` (nhóm Kế toán, Quản lý thấy 83 báo cáo; Thủ kho 19; Thu ngân 4; Phục vụ 0; quản trị xem hết). Đề xuất: **dùng đúng bảng này** để ẩn mục trong menu (như app gốc, `MODE = 30` là được xem), không tự đặt quyền riêng.

**Q10. Thứ tự giao**
- Đề xuất B0 → B1 (công nợ, quỹ) → B2 (lãi gộp) → B3 → B4 → B5 → B6 → B7. Nếu muốn "lẹ" cho quán dùng ngay: B0 + B1 + B3 + B4 trước (tiền, doanh thu, kho), 73 báo cáo tự sinh làm sau vì cần thử app gốc nhiều.

## Trả lời nốt (Chiến, qua phiên điều phối, 30/11; chưa kiểm lại trong chat)

- Q3: giữ y hệt gốc. Q4: giữ y hệt + chú thích. Q5: giữ y hệt, chờ thử (CHỜ-7). Q6: giữ y hệt gốc.
- Q8: chữ hoa đầu, thứ tự theo `SORTORDER`, nhóm "Báo cáo kho hàng" sau "Báo cáo đặt hàng" (xác nhận khi chụp menu app gốc, CHỜ-2). **Lệch khi chụp (30/11):** menu gốc viết **toàn bộ chữ hoa** (ví dụ "BÁO CÁO BÁN HÀNG", "TỔNG HỢP BÁN HÀNG THEO NGÀY"), không phải chữ hoa đầu. Thứ tự nhóm đúng như đề xuất. Chờ Chiến chốt: giữ toàn chữ hoa (y hệt) hay đổi chữ hoa đầu.
- Q9: dùng đúng bảng `SREPORTROLE` để ẩn mục.
- Q10: "thử app gốc luôn đi rồi làm từ B0 → B7". Làm CHỜ-1…CHỜ-9 bằng app gốc trước, rồi giao agy B0 → B7 theo thứ tự.
- Điều kiện trước khi mở app gốc: báo Chiến trong chat trước, xin quyền điều khiển, dùng bản chép ngoài repo, kiểm mã băm `DATA.fdb` trước và sau, và chỉ mở khi `so-phieu-agy` báo đã xong build/selftest GUI.

## Việc CHỜ (cần mở app gốc hoặc dữ liệu thật; chưa làm vì đang có phiên khác chạy selftest, và theo `kinh-nghiem.md` phải báo Chiến trước khi mở app gốc)

| Mã | Việc | Để làm gì |
|---|---|---|
| CHỜ-1 | Với mỗi họ báo cáo tự sinh (bán hàng theo ngày, mặt hàng bán, danh sách hóa đơn theo khu vực, nhập, xuất khác, chuyển kho, kiểm kê, đặt hàng, thu chi, danh mục), chạy một báo cáo trên bản chép DB có seed: có bill chưa thanh toán, bill hủy, bill `LOAI 5/6` (nếu thấy), phiếu xóa mềm | Biết điều kiện nền (`LOAI`, `DATHANHTOAN`, `STATUS`) và cách gom nhóm/cộng của 73 báo cáo tự sinh |
| CHỜ-2 | **ĐÃ LÀM 30/11** trên bản chép (`posbc`, mã băm gốc không đổi): menu gốc có 8 nhóm đúng thứ tự Quỹ, Danh mục, Bán hàng, Đặt hàng, Kho hàng, Công nợ, Quản trị, Biểu đồ; "Báo cáo bán hàng" có 6 mục trực tiếp và 5 nhóm con (Theo nhân viên phục vụ, Khu vực, Thu ngân, Khách hàng, Bán hàng khác), khớp cây `SREPORT`; "Báo cáo kho hàng" có 4 mục SQL trực tiếp, 6 nhóm con (Xuất bán hàng, Kiểm kê, Xuất khác, Nhập hàng, Chuyển kho, Theo HSD) và 3 mục TS; chữ hoa toàn bộ trong menu. Q8 đã đúng. Chưa kiểm: Đặt hàng, Công nợ, Quản trị, Biểu đồ (mở tương tự, chưa chụp). | Q8, thứ tự 4 nhóm cùng `SORTORDER` rỗng |
| CHỜ-3 | "Tổng hợp hoa hồng theo NVKD" có dữ liệu | Công thức tiền hoa hồng (cột `HOAHONG` chỉ hiển thị, không có cột tiền) |
| CHỜ-4 | Công nợ khách hàng/NCC theo kỳ, kỳ có phát sinh trong kỳ | `@TODATE` có làm mất phát sinh trong kỳ không |
| CHỜ-5 | Lãi gộp tổng hợp, chọn nhóm hàng có nhóm con và nhóm cháu | Lọc nhóm cháu |
| CHỜ-6 | Tồn quỹ với phiếu xuất trả NCC, hai kỳ liền nhau | Q3 |
| CHỜ-7 | Mặt hàng có đơn vị chẵn, bán bằng đơn vị chẵn và lẻ, xem 4 báo cáo lãi gộp | Q5 |
| CHỜ-8 | "Khách hàng đến ngày sinh nhật": khoảng lọc | Cách lọc ngày sinh (cấu hình chỉ có nhóm khách) |
| CHỜ-9 | `LOAI = 5, 6` là phiếu gì (KQKD, biểu đồ ngày trong tháng, XNT chi tiết dùng) | `SELECT DISTINCT LOAI` trên DB thật của Chiến (DB mẫu 0 dòng) |

## Chưa kiểm trong lần viết spec này

- Chưa mở app gốc, chưa build, chưa chạy selftest (ràng buộc của phiên).
- Chưa đọc lại SQL/mã của: Chi tiết lãi theo hóa đơn (giá nhập), Hàng tồn kho (+HSD), Thẻ kho, XNT chi tiết, 20 mặt hàng, Phân tích tình hình bán hàng, Bán hàng theo giờ, hai báo cáo tháng, Doanh thu theo loại đồ, ba biểu đồ, đối chiếu công nợ: ghi THEO DOCS trong `nghiep-vu.md`; đợt tương ứng đọc lại trước khi giao.
- Thứ tự 8 nhóm gốc, tên chữ hoa/thường hiển thị, ý nghĩa `SREPORT.THUONGDUNG` (9 báo cáo đánh dấu "thường dùng": có thể là danh sách truy cập nhanh) và `VIEWINREPORTMG` (117 dòng = 30): chưa xác minh trên app gốc.
- Chưa biết `FastReport.DLL` 1.2.47 dựng được 4 biểu đồ `.frx` không.
