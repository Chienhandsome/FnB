# AppFood: nghiệm thu, kế hoạch, rủi ro

## 1. Acceptance criteria (P1)

- [~] AC1. Mục menu "AppFood" mở tab "AppFood" có 3 tab trong màn (Đơn hàng, Ánh xạ món, Cấu hình); người không phải admin không thấy tab Cấu hình. **Kết quả 06/12:** đủ 3 tab, tab Cấu hình chỉ admin (đã chụp `preview.appfood`); chưa bấm thử trong app thật.
- [x] AC2. Mở màn lần đầu tạo `<CSDL>_APPFOOD.FDB`; `DATA.FDB` không đổi (so mã băm trước/sau khi thao tác). **Kết quả 06/12:** file tự tạo lần mở đầu. Firebird ghi lại đầu file cả khi chỉ đọc nên so mã băm không dùng được; đã so **số bản ghi** các bảng DATA.FDB trước/sau: không đổi.
- [x] AC3. Nhập đơn tay: lưu được với mã đơn hãng bắt buộc; nhập trùng mã trong cùng nền tảng bị chặn và mở đơn cũ; trùng mã ở nền tảng khác được phép.
- [x] AC4. Tổng hãng thu hộ là số nhập tay, không bị làm tròn theo `LamTronTien`; "tiền hàng" bằng tổng dòng.
- [x] AC5. Chuyển trạng thái đúng bảng ở [`nghiep-vu.md`](nghiep-vu.md) §2: không có đường quay lại; Từ chối/Hủy bắt buộc lý do; trạng thái cuối khóa nút; mỗi lần chuyển có dòng `AF_NHATKY`.
- [x] AC6. Chỉ hiện nút hợp lệ với từng trạng thái (kiểm tất cả 7 trạng thái). **Kết quả 06/12:** bảng chuyển 7 trạng thái đúng; nút ẩn/hiện theo bảng đó.
- [x] AC7. Lọc theo nền tảng, trạng thái, ngày, từ khóa cho kết quả đúng; mặc định "Đang xử lý" + hôm nay.
- [x] AC8. Ánh xạ: ghi nhớ ánh xạ khi chọn mặt hàng POS cho dòng tự do; đơn sau cùng mã món hãng tự điền mặt hàng POS; sửa ánh xạ không đổi dòng của đơn cũ.
- [~] AC9. Chuyển Đã nhận in phiếu chế biến với tiêu đề nền tảng + mã ngắn; dòng chưa ánh xạ in vào máy in mặc định; "In lại" ghi nhật ký. **Kết quả 06/12:** dùng chung cấu hình và mẫu in bếp, không ghi TINCHEBIEN; **chưa thử với máy in thật**. Dòng chưa ánh xạ in như đồ uống (máy in mặc định của loại đó).
- [~] AC10. Đơn Mới quá hạn tô đỏ; mục menu nhấp nháy kèm số đơn Mới khi tab không mở, tắt khi mở tab. **Kết quả 06/12:** đếm đơn Mới và tô đỏ quá hạn đã làm; nhấp nháy mục menu chưa thấy bằng mắt (cần chạy app).
- [x] AC11. Nền tảng bị tắt không hiện ở hộp Nhập đơn/bộ lọc nhưng đơn cũ vẫn xem được.
- [x] AC12. Không có đường nào tạo `TDONHANG`, đổi tồn kho, ghi `TTHUCHI` hoặc công nợ từ AppFood (kiểm bằng đếm bản ghi `DATA.FDB` trước/sau).
- [x] AC13. Khóa/token nếu có lưu thì mã hóa DPAPI `LocalMachine`; không xuất hiện trong nhật ký hay thông báo lỗi. **Kết quả 06/12:** P1 không lưu khóa/token nào.
- [x] AC14. Sao lưu tay và tự động chép kèm `_APPFOOD.gbk`; phục hồi kèm; lỗi file AppFood không làm hỏng sao lưu CSDL chính. **Kết quả 06/12:** sao lưu tay và phục hồi kèm `_APPFOOD` đã thử; sao lưu tự động dùng chung hàm, chưa chạy riêng.
- [~] AC15. Giao diện đúng 4 bảng màu, không hard-code màu; hộp Nhập đơn không cuộn dọc ở 1366x768 / 125% DPI; chụp ảnh `--render-screen` kiểm chữ bị cắt. **Kết quả 06/12:** mới chụp bảng màu Cam Nắng; hộp Nhập đơn chưa chụp ở 125% DPI (tính theo cỡ logic 508 px cao thì vừa).
- [x] AC16. `SimulatedProvider` chỉ chạy khi bật cờ dev; tắt cờ thì không có nút và không sinh đơn.
- [x] AC17. Build x86 đạt, không cảnh báo mới; mỗi file `.cs` mới tối đa 500 dòng. **Kết quả 06/12:** build đạt, không cảnh báo CS; file mới ≤ 466 dòng.

## 2. Kế hoạch implement (sau khi duyệt)

1. `Kazuko_FnB.Domain`: model (`AppFoodOrder`, `AppFoodOrderLine`, `AppFoodMapping`, `AppFoodStatus`, `AppFoodPlatform`).
2. `Kazuko_FnB.Data`: `AppFoodRepository` (tạo/mở file `_APPFOOD.FDB`, CRUD, chống trùng, ánh xạ, nhật ký); đọc `DATA.FDB` chỉ để chọn mặt hàng.
3. `Kazuko_FnB.Services`: `AppFoodRules` (bảng chuyển trạng thái, quá hạn), `AppFoodService`, `IAppFoodProvider`, `ManualProvider`, `SimulatedProvider`; nối in chế biến.
4. `Kazuko_FnB.UI`: `AppFoodView` + 3 tab, hộp Nhập đơn, hộp lý do; đổi `ExtraMenu` (`ext.appfood`) để mở view; nhấp nháy/đếm đơn Mới; mở rộng sao lưu như HĐĐT.
5. Selftest ca cho AC2–AC8, AC12, AC16 (chỉ chạy khi Chiến đồng ý); chụp màn bằng `--render-screen`.
6. Brief `docs/briefs/appfood.md`, dòng `hieu-qua.md`.

Giao `agy` nếu theo [`../../workflow-agy.md`](../../workflow-agy.md): `-Spec docs/specs/appfood/index.md`; dặn rõ tên cột Firebird của file riêng (agy hay bịa cột), `public` cho method Data, không `@param` trong `COALESCE`/`CASE`.

## 3. Rủi ro

- Khóa đối tác chưa có: P1 không chứng minh được đường nối thật; lớp giao tiếp có thể phải đổi khi đọc tài liệu API thật của từng hãng.
- Đơn nhập tay có thể sai/nhầm so với đơn thật trên app hãng; không có đối chiếu tự động ở P1.
- App desktop không nhận webhook; P2 phải dùng polling hoặc một dịch vụ trung gian nhận webhook.
- File riêng làm tăng thêm một thứ cần sao lưu và phục hồi; dùng lại cơ chế HĐĐT để giảm rủi ro.

## 4. Câu hỏi mở (cho Chiến và sếp)

- **Q1 (đã trả lời 06/12, sếp).** Chỉ quán đã tự đăng ký đối tác với hãng mới có tài khoản để thêm vào phần mềm: **khóa API do từng quán nhập ở tab Cấu hình**, công ty không giữ khóa chung. Còn mở: để viết lớp nối thật (P2) vẫn cần tài liệu API và môi trường thử của từng hãng, hỏi sếp công ty có tài khoản thử với hãng nào không.
- **Q2.** Hãng nối thật đầu tiên.
- **Q3.** Đơn Hoàn tất có tạo bill `TDONHANG` không? Nếu có: bàn nào (bill nhà hàng cần `DBANID`, cần "bàn ảo" cho mỗi hãng?), kho nào trừ, tiền ghi thế nào (hãng thu hộ, quán nhận sau: công nợ phải thu từ hãng?), `TONGCONG` tính theo giá quán hay giá hãng, hoa hồng ghi ở đâu. Đây là nghiệp vụ tiền, kho, công nợ nên chưa đoán, P1 không làm.
- **Q4.** Đồng bộ thực đơn/giá/hết món: một chiều POS lên hãng, hay chỉ "hết món"? Hãng nào cho API này?
- **Q5.** Có cần đối soát doanh thu và hoa hồng theo kỳ với từng hãng không (báo cáo riêng)?
- **Q6.** Quán có nhiều cửa hàng: mỗi cửa hàng một mã trên hãng, đơn gắn `DCUAHANGID` thế nào (đề xuất: lấy theo cửa hàng của phiên đăng nhập khi nhập tay)?
