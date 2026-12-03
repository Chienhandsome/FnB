# Việc còn lại

Cập nhật 04/12/2026. Nguồn: dò menu trên bản copy CSDL, `specs/QUEUE.md`, `briefs/`. Mục "theo docs" chưa kiểm lại trong app. Xong việc nào thì xóa dòng đó.

## 1. Mục menu còn mở ra màn tạm (10)
- AppFood, Từ xa.
- HĐĐT: Viettel, VNPT, MISA, BKAV, FPT, EasyInvoice (mới có giao diện, `specs/appfood-hddt-tu-xa.md`).
- Quản trị: Nhập dữ liệu từ hệ thống cũ, Xóa dữ liệu (đã viết spec, chờ Chiến trả lời).
- Báo cáo: 107/108 đã làm (theo `briefs/bao-cao-b7.md`), 1 báo cáo cố ý bỏ.

## 2. Chức năng đã có nhưng thiếu phần (theo docs)
| Mảng | Còn thiếu |
|---|---|
| In | In danh sách đã làm cả hai đợt (`fb55ffd`, `2199222`), chờ bấm tay; in phiếu thu/chi và phiếu kho đã làm (`4eaf262`), chờ selftest cuối, bấm tay và so bản in với app gốc |
| Nhập Excel | Kiểm kê nhập từ máy kiểm kho |
| Hệ thống | Kích hoạt bản quyền; kết nối máy chủ Firebird |
| Danh mục | "Tìm kiếm..." ở menu chuột phải tab dưới đang mờ; "Thuộc tính" mờ ở tab của bảng chưa xác minh |
| Giao diện | Hộp thông báo theo theme (ST3, đang hoãn); ô ngày giờ tự vẽ (ST4b); áp style từng màn (ST5+) |
| Tab dưới | Tiêu chí còn mở ở `specs/tab-duoi-cay-trai/nghiem-thu.md` §1 |

## 2b. Tiền so với app gốc (đợt 1, `doi-chieu-tien-kho.md`)
- Ba chỗ lệch ở phiếu kho đã sửa (`17d9cf8`), chờ bấm tay và selftest cuối.
- Rà làm tròn ở bán hàng: hóa đơn nhà hàng khớp gốc, không sửa (`doi-chieu-tien-kho.md` §5).

## 3. Lỗi hiển thị còn lại (sau `77b59bf`)
- Cửa sổ rộng khoảng 1100 đơn vị (ví dụ 1366×768 ở 125%): lưới món ở Sử dụng dịch vụ và Quản lý bán hàng hẹp, phải cuộn ngang.
- Báo cáo tự dựng: nhãn ô lọc có thể xuống dòng tách khỏi ô của nó.
- Ba lỗi thấy khi soát 03/12 đã sửa (`specs/sua-hien-thi-0312.md`), chờ bấm tay.


## 4. Nợ kiểm thử
- Issue "Bấm thử" còn mở trên GitHub (bán hàng, thanh toán, quỹ, kho, công nợ, lương...); danh sách ở `specs/QUEUE.md`.
- Điểm **TẠM** về tiền, kho chờ Chiến xác nhận: issue #42, #47, #50.
- Bố cục 125% mới chụp ngoài màn hình, chưa bấm tay; 150% chưa kiểm; nhiều báo cáo chưa đối chiếu số với app gốc.
- Bộ cài: chưa thử máy sạch, chưa ký số, chưa xác nhận bản quyền FastReport, Aspose, Krypton.
- In phiếu (`4eaf262`, issue #81): chờ selftest cuối.
- Cột số khi in, nhập Excel kiểm kê, tồn theo ngày, sao lưu tự động (`3725959`, #83): chờ selftest cuối và bấm tay; điểm TẠM #84.
- Ghi chú pha chế, import định lượng, cập nhật nhanh (`e552242`, #85): chờ selftest cuối và bấm tay; điểm TẠM #86.
- Selftest trên `53d57db` (03/12): 1733 đạt, 1 đỏ (mở Danh mục khách hàng 1.000 khách chậm do tab dưới). Đã sửa ở `b656b26`, chờ selftest cuối xác nhận (Chiến: chạy một lần khi xong toàn bộ). Ba ca `SelfTest.Display0312.cs` chưa chạy; từ `77b59bf` máy 125% có `DeviceDpi`=120 nên số selftest có thể đổi.
- Selftest trên `fb55ffd` (03/12): 1763 đạt, 2 đỏ có từ trước tính năng này, chưa tìm nguyên nhân: Hiển thị 0312 (cột nút Sử dụng dịch vụ 1366x640) và KM UI (bố cục PromotionEditDialog).
- Checklist bấm thử theo luồng: `checklist-bam-thu.md`.

## 5. Việc gác lại
- Đọc mã form POS TAP (`POS_TAP_SRC_EXPORT/`) rút công thức tiền, giá, kho, công nợ làm tài liệu đối chiếu (Chiến dặn nhắc).

## Đã bỏ, không làm
- Số phiếu Hóa đơn nhà hàng và Bảng lương: đóng (Chiến, 03/12/2026).
- Lịch sử tương tác hệ thống, Thiết kế giao diện màn cảm ứng (Chiến, 03/12/2026).
- Công cụ nhà phát triển (29/11), Gửi tin nhắn tới khách hàng (28/11).
- Karaoke, tính tiền giờ, loại phòng. Tablet làm sau.
- Ẩn tiền ở tab hóa đơn Xuất, Chuyển, Kiểm kê khi thiếu "Xem giá nhập" (Chiến, 03/12/2026).
- App gốc sắp hết dùng thử: không cần lo, Chiến gia hạn được.
