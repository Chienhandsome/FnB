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
- Q8: chữ hoa đầu, thứ tự theo `SORTORDER`, nhóm "Báo cáo kho hàng" sau "Báo cáo đặt hàng" (xác nhận khi chụp menu app gốc, CHỜ-2). **Lệch khi chụp (30/11):** menu gốc viết **toàn bộ chữ hoa** (ví dụ "BÁO CÁO BÁN HÀNG", "TỔNG HỢP BÁN HÀNG THEO NGÀY"), không phải chữ hoa đầu. Thứ tự nhóm đúng như đề xuất. **Chiến chốt 30/11: giữ toàn chữ hoa (y hệt app gốc).**
- Q9: dùng đúng bảng `SREPORTROLE` để ẩn mục.
- Q10: "thử app gốc luôn đi rồi làm từ B0 → B7". Làm CHỜ-1…CHỜ-9 bằng app gốc trước, rồi giao agy B0 → B7 theo thứ tự.
- Điều kiện trước khi mở app gốc: báo Chiến trong chat trước, xin quyền điều khiển, dùng bản chép ngoài repo, kiểm mã băm `DATA.fdb` trước và sau, và chỉ mở khi `so-phieu-agy` báo đã xong build/selftest GUI.


## Chiến trả lời trực tiếp (30/11, từng câu)
- **Nhóm nhiều tầng (CHỜ-5):** giữ y hệt app gốc (chọn nhóm cha ra trống, không sửa). Ghi chú trên màn cho người dùng biết.

- **LOAI 5/6 (CHỜ-9):** Chiến sẽ chạy SELECT DISTINCT LOAI FROM TDONHANG trên DB thật và gửi kết quả. Chưa có; các đợt dùng LOAI 5/6 (KQKD, biểu đồ ngày trong tháng, XNT chi tiết) giữ như mã gốc đến khi có kết quả.
- **Khung báo cáo chung (từ B1):** Xem trước và In nhúng trong tab như KQKD và Chi tiết hoạt động ngày (thanh công cụ FastReport), không mở cửa sổ riêng.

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

## Kết quả thử app gốc trên bản chép (30/11, `posbc`, seed bằng SQL)

Seed: khách KHTEST01 và NCC có nợ; HD001 (100.000 đã thanh toán, giảm 10.000, tiền mặt 60.000 + CK 40.000); HD002 (80.000 nợ khách, chưa trả); HD003 (50.000 **chưa thanh toán**, vãng lai); PN001 (nhập NCC 300.000, trả 100.000); PT001 thu nợ khách 20.000; PC001 chi NCC 30.000. Mặt hàng `tttâ` giá vốn 60.000.

- **CHỜ-1 (một báo cáo, Báo cáo bán hàng theo ngày, 01/11–30/11):** chỉ liệt kê HD001 và HD002 (đã thanh toán), **HD003 không có** → báo cáo lọc `DATHANHTOAN = 30`. Tổng cộng 180.000, tiền mặt 60.000 khớp. **Lạ:** cột "Tiền hàng" và "Giảm giá" hiện **0** cho cả HD001 (seed có `TIENHANG` 110.000, giảm 10.000). Chưa biết do cột báo cáo đọc trường khác (ví dụ `TIENHANGCHUAGIAM`, không seed) hay do app; cần seed đủ trường rồi thử lại trước khi chốt. Các báo cáo TS khác (7 nhóm còn lại) chưa thử.
- **CHỜ-4 (Báo cáo công nợ khách hàng, 01/11–30/11):** Nợ đầu 0, Mua 180.000 (HD001 + HD002), Thanh toán 120.000 (100.000 bill + 20.000 phiếu thu), Nợ cuối 60.000. Khớp tính tay (80.000 − 20.000). **Kết luận:** lỗi `@TODATE` **không làm mất** phát sinh trong kỳ trên bản này (ít nhất với một kỳ có phát sinh). Bỏ cảnh báo của Q-CHỜ-4 về việc mất số; vẫn giữ tên tham số y hệt.
- **CHỜ-2 (menu):** xem phần trên.
- **Chưa làm** (cần dữ liệu chưa seed hoặc nhiều thời gian): CHỜ-3 (hoa hồng: chưa có `DMATHANG.HOAHONG`), CHỜ-5 (nhóm cháu lãi gộp: chưa có cây nhóm nhiều tầng), CHỜ-6 (tồn quỹ với phiếu `LOAI=2` có NCC: chưa seed phiếu trả NCC), CHỜ-7 (đơn vị chẵn: DB chưa có mặt hàng đơn vị chẵn), CHỜ-8 (sinh nhật: chưa seed `NGAYSINH`), CHỜ-9 (`LOAI 5/6`: không thấy trong bản chép, cần DB thật).
- Bản chép đã đóng. Mã băm `DATA.fdb` gốc vẫn `20143819…d53`.
- **CHỜ-1 đã điều tra (30/11, theo Chiến):** lỗi do **seed thiếu cột**, không phải app. Cấu hình cột của "Bán hàng theo ngày" (`SREPORTTEMPLATE.CONFIG`) lấy "Tiền hàng" từ `TDONHANG.TIENHANG` nhưng dữ liệu app dùng `TIENHANGCHUAGIAM` (theo tài liệu: tiền hàng = Σ TIENHANGCHUAGIAM), và "Giảm giá tổng" từ `TIENGIAMGIATONG`. Seed cũ chỉ ghi `TIENHANG`, `TIENGIAMGIA`, nên hai cột báo cáo bằng 0. Đã seed lại (`TIENHANGCHUAGIAM`, `GIAMGIAMATHANG`, `TIENGIAMGIATONG`). Chưa mở app để xác nhận số sau seed lại; **không có** bằng chứng app cố ý hiện 0.
- Seed bổ sung (30/11): nhân viên bán `NV TEST` (hoa hồng 5% mặt hàng), mặt hàng đơn vị chẵn `kg` quy đổi 12, nhóm cha–con–cháu, khách sinh nhật 25/11, phiếu trả NCC `TRA01` 50.000 (LOAI 2, tháng 11).
- **Kết quả thử app gốc, lần 2 (30/11, sau seed bổ sung):**
  - **CHỜ-1 (xác nhận):** Bán hàng theo ngày (01/11–30/11): HD001 Tiền hàng 110.000, Giảm giá 20.000, Tổng cộng 100.000, Tiền mặt 60.000; HD002 Tiền hàng 80.000; tổng Tiền hàng 190.000. HD003 chưa thanh toán vẫn không có. Lỗi cột 0 hoàn toàn do seed. Không có bằng chứng app cố ý hiện 0.
  - **CHỜ-3 (hoa hồng):** "Tổng hợp hoa hồng theo NVKD" (NV TEST, 01/11–30/11): Số lượng 3 (SLXUAT, không quy đổi), Hoa hồng 5,00 (= `DMATHANG.HOAHONG`), Thành tiền 15, Tổng 15. **Hoa hồng là số tiền cố định × số lượng**, không phải % của thành tiền (5% của 190.000 sẽ là 9.500).
  - **CHỜ-5 (nhóm nhiều tầng):** lọc "Nhóm hàng" = nhóm **gốc** ("NHOM GOC TEST") ra trống, dù mặt hàng nằm ở nhóm cháu. Không lọc nhóm = mặt hàng hiện bình thường. Khớp phân tích mã (`query.sql` dòng 22, tự nối bảng). Chưa thử chọn nhóm con.
  - **CHỜ-7 (đơn vị chẵn, một phần):** mặt hàng có đơn vị chẵn `kg` (quy đổi 12) nhưng bán bằng `ly`: Lãi gộp (giá vốn) giữ giá vốn 60.000/ly, không nhân 12. Chưa thử bán bằng đơn vị chẵn `kg`.
  - **CHỜ-6 (tồn quỹ, một phần):** kỳ 01/11–30/11: TRA01 (phiếu trả NCC, LOAI 2) ở cột Thu +50.000, đúng câu lệnh gốc. **Kỳ tháng 12 chưa thử được:** ô ngày trên bản chép không nhận nhập tay qua bộ điều khiển máy. Cần thao tác khác (lịch chọn ngày) hoặc nhập tay trên máy.
  - **CHỜ-7 (đơn vị chẵn):** mặt hàng có đơn vị chẵn `kg` (quy đổi 12 ly). Bán 1 kg (đơn giá 120.000): dòng hiện SL 1, thành tiền 120.000 (khớp hóa đơn), giá vốn 720.000/kg = 60.000 × 12 (**nhân** quy đổi, đúng như mã). Bán bằng đơn vị lẻ ly: giá vốn 60.000/ly, không quy đổi. Q5 (chia `QUYDOI` ở lãi gộp giá nhập) chưa thử riêng.
  - **CHỜ-8 (sinh nhật):** báo cáo không có ô ngày; danh sách là khách có ngày sinh đúng **hôm nay** (ngày-tháng). Khách sinh 30/11 hiện, khách sinh 05/12 (hôm nay 30/11) không hiện. Không thấy khoảng ngày (ví dụ 7 ngày tới). Lọc theo nhóm khách.
- Lỗi thử lần đầu của CHỜ-7 (SL 12, thành tiền 1.440.000) là do seed nhập SL theo ly, không phải lỗi app.
- Bản chép đã đóng, không còn tiến trình. Mã băm `DATA.fdb` gốc vẫn `20143819…`.
- **LOAI 5/6 (CHỜ-9): chờ DB thật.** Không seed và không có trong bản chép; không chặn các đợt khác.

## Chưa kiểm trong lần viết spec này

- Chưa mở app gốc, chưa build, chưa chạy selftest (ràng buộc của phiên).
- Chưa đọc lại SQL/mã của: Chi tiết lãi theo hóa đơn (giá nhập), Hàng tồn kho (+HSD), Thẻ kho, XNT chi tiết, 20 mặt hàng, Phân tích tình hình bán hàng, Bán hàng theo giờ, hai báo cáo tháng, Doanh thu theo loại đồ, ba biểu đồ, đối chiếu công nợ: ghi THEO DOCS trong `nghiep-vu.md`; đợt tương ứng đọc lại trước khi giao.
- Thứ tự 8 nhóm gốc, tên chữ hoa/thường hiển thị, ý nghĩa `SREPORT.THUONGDUNG` (9 báo cáo đánh dấu "thường dùng": có thể là danh sách truy cập nhanh) và `VIEWINREPORTMG` (117 dòng = 30): chưa xác minh trên app gốc.
- Chưa biết `FastReport.DLL` 1.2.47 dựng được 4 biểu đồ `.frx` không.
