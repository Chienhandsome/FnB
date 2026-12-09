# Spec: Hóa đơn điện tử — phần chung

- Trạng thái: **ĐÃ DUYỆT 05/12/2026** (Chiến: "Duyệt spec"). Câu hỏi mở 1–2 theo đề xuất; 4–5 để spec nhà cung cấp.
- **Sửa đổi 1 (05/12/2026), ĐÃ DUYỆT** (Chiến: "Duyệt, code luôn"): giữ MISA, FPT ở trạng thái chưa hỗ trợ; quyền xuất theo nhóm người dùng do admin chọn; thêm **hóa đơn thay thế** khi bill bị sửa sau khi xuất. Các mục đổi ghi "(sửa đổi 1)".
- **Sửa đổi 2 (05/12/2026)**, Chiến yêu cầu trực tiếp: bỏ chọn môi trường (**luôn là thật**); bỏ quyền xuất theo nhóm (**ai đăng nhập cũng xuất được**). Cấu hình kết nối và Đánh dấu bỏ vẫn chỉ admin. Các mục đổi ghi "(sửa đổi 2)".
- **Sửa đổi 3 (05/12/2026), ĐÃ DUYỆT:** quy ước chung cho lớp nhà cung cấp thật (máy thử qua tham số `--hddt-may-thu`, token, phân loại lỗi, ký hiệu nhập tay) ở [`nha-cung-cap.md` §5](nha-cung-cap.md); spec riêng 5 bên: `hddt-vnpt`, `hddt-bkav`, `hddt-easyinvoice`, `hddt-viettel`, `hddt-mobifone`.
- **Sửa đổi 4 (09/12/2026), ĐÃ DUYỆT** (Chiến: "Duyệt cả 3"): chế độ phát hành Tự động sau thanh toán + hàng đợi nền, ở [`../hddt-tu-dong/index.md`](../hddt-tu-dong/index.md).
- Base: `main` @ `40fcce6`
- Thay cho phần "HĐĐT" của [`../appfood-hddt-tu-xa.md`](../appfood-hddt-tu-xa.md) (hiện chỉ có menu, bấm vào mở tab "sẽ được bổ sung").
- Tài liệu nhà cung cấp: `D:\DownLoad\hoadondientu\` (ngoài repo). Tóm tắt ở [`nha-cung-cap.md`](nha-cung-cap.md).

## Bối cảnh

App gốc POS TAP không có hóa đơn điện tử; tài liệu dự án xếp "Liên kết hóa đơn" vào giai đoạn 2. Chiến muốn tích hợp 5 nhà cung cấp: **MobiFone, VNPT, Viettel, Bkav, EasyInvoice** (có tài liệu); MISA, FPT để sẵn tên, làm khi có tài liệu. Người dùng tự đăng ký tài khoản với nhà cung cấp rồi nhập vào app.

`DATA.FDB` không có chỗ lưu hóa đơn điện tử: `TDONHANG` không có cột số hóa đơn, mã cơ quan thuế, trạng thái; thuế chỉ có ở cấp bill (`TILETHUE`, `TIENTHUE`); `DKHACHHANG` chỉ có `MASOTHUE`, `DIACHI`, `EMAIL`, `DIENTHOAI`.

## Chiến đã chốt (05/12/2026)

| Câu | Chốt |
|---|---|
| Thuế | **Giá bán đã gồm thuế.** Tổng hóa đơn luôn bằng số khách trả; thuế tách ra theo thuế suất mặc định trong cấu hình. Bill có cộng thuế (`TILETHUE > 0`) thì dùng đúng thuế của bill |
| Loại hóa đơn | **Khởi tạo từ máy tính tiền** (Nghị định 70) |
| Thời điểm | **Thu ngân bấm tay** trên bill đã thanh toán |
| Nhà cung cấp (sửa đổi 1) | Thêm **MISA, FPT** vào danh sách, ghi "chưa hỗ trợ" tới khi có tài liệu |
| Quyền (sửa đổi 2) | **Ai đăng nhập cũng xuất được**; bỏ chọn nhóm của sửa đổi 1 |
| Môi trường (sửa đổi 2) | Không chọn; **luôn là thật** |
| Bill sửa sau khi xuất (sửa đổi 1) | Có nút **Lập HĐ thay thế** theo bill hiện tại; người dùng tự bấm, không tự gửi. Chiến chốt giữ **thay thế** (không phải điều chỉnh) |
| Lưu trữ | **File Firebird riêng** cạnh `DATA.FDB`; không đổi cấu trúc `DATA.FDB` |

## Mục tiêu

Phần dùng chung cho mọi nhà cung cấp, để mỗi nhà cung cấp sau đó chỉ cần thêm một lớp kết nối:
1. Lưu cấu hình kết nối và hóa đơn điện tử trong file dữ liệu riêng.
2. Màn cấu hình kết nối theo từng cửa hàng.
3. Xuất hóa đơn từ bill đã thanh toán, có chống xuất trùng.
4. Danh sách hóa đơn điện tử, trạng thái, kiểm tra lại, gửi lại, tải PDF; lập hóa đơn thay thế khi bill đã đổi (sửa đổi 1).
5. Lớp giao tiếp chung (`IEInvoiceProvider`) và bộ giả lập để kiểm khi chưa có tài khoản thật.

## Phạm vi

- **Làm:** mục tiêu 1–5; sửa menu HĐĐT và thẻ Truy cập nhanh; nút "Xuất HĐĐT" ở Quản lý bán hàng; sao lưu/phục hồi chép kèm file HĐĐT.
- **Không làm (đợt này):**
  - Lớp kết nối thật của từng nhà cung cấp: mỗi bên một spec riêng (sửa đổi 3, [`nha-cung-cap.md` §5](nha-cung-cap.md)).
  - Ký bằng USB Token, SmartCA ký ở máy khách. Chỉ hỗ trợ tài khoản **ký trên máy chủ** (HSM, ký từ xa).
  - Hóa đơn thường (không phải máy tính tiền), hóa đơn **điều chỉnh**, hủy hóa đơn, thông báo sai sót (mẫu 04), bảng tổng hợp. (Hóa đơn **thay thế** đã đưa vào, sửa đổi 1.)
  - Lập thay thế cho bill đã **hủy** trong app (cần hủy/điều chỉnh về 0, chờ kế toán chốt, câu hỏi mở 7).
  - Gửi email cho khách (tự xuất khi thanh toán: đã đưa vào ở sửa đổi 4) (để nhà cung cấp tự gửi nếu tài khoản bật).
  - Thuế suất theo từng mặt hàng (đợt này một thuế suất mặc định cho cả cửa hàng).
  - Đổi cấu trúc `DATA.FDB`; đổi luồng thanh toán.

## Các phần

| File | Nội dung |
|---|---|
| [`nghiep-vu.md`](nghiep-vu.md) | File HĐĐT, trạng thái, luồng xuất, quy tắc tiền và thuế, chống trùng, hóa đơn thay thế, quyền, sao lưu, bảo mật |
| [`nha-cung-cap.md`](nha-cung-cap.md) | Lớp giao tiếp chung, bộ giả lập, bảng so sánh 5 nhà cung cấp |
| [`giao-dien.md`](giao-dien.md) | Menu, màn cấu hình, danh sách HĐĐT, hộp xuất, nút ở Quản lý bán hàng |
| [`nghiem-thu.md`](nghiem-thu.md) | Tiêu chí nghiệm thu, kế hoạch implement, rủi ro, câu hỏi mở |
