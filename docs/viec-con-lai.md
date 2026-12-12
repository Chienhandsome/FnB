# Việc còn lại

Cập nhật 09/12/2026 (main `0cecf7a`). Nguồn: `briefs/`, `specs/QUEUE.md`, `hieu-qua.md`. Mục "theo docs" chưa kiểm lại trong app. Xong việc nào thì xóa dòng đó.

## 1. Mục menu còn mở ra màn tạm
- Quản trị: Nhập dữ liệu từ hệ thống cũ (`specs/nhap-du-lieu-he-cu.md`) và Xóa dữ liệu (`specs/xoa-du-lieu.md`). Nhập hệ cũ: gác đến khi có tệp CSDL đời cũ. Xóa dữ liệu: đã code 10/12 (`9f74a68`), còn Chiến bấm thử trên bản sao CSDL.
- Báo cáo: đã làm 107/108 (B0–B7 xong, `briefs/bao-cao-b7.md`); 1 báo cáo cố ý bỏ.
- AppFood, Từ xa, HĐĐT đã có màn thật (xem §2).
- Màn Sử dụng dịch vụ: nút Thống kê (F9) còn báo "chưa hỗ trợ". Đã code 12/12 (`briefs/thong-ke-su-dung-dich-vu.md`), chờ bấm tay.

## 2. Chức năng đã có nhưng thiếu phần (theo docs)
| Mảng | Còn thiếu |
|---|---|
| TV quảng cáo | Xong 2 đợt (`0cecf7a` #105, `7a03b68` #106). Còn: cảnh báo đổi IP chưa hiện ở tab Từ xa; chưa thử trên TV thật (`briefs/tv-quang-cao.md`) |
| AppFood | Chưa nối API thật của hãng nào (4 bên trong enum: GrabFood, ShopeeFood, Xanh SM Ngon, beFood). Hiện có nhập tay và giả lập (`--appfood-gia-lap`). Spec P2a ShopeeFood đã duyệt, chưa code, gác lại 10/12 vì chưa có tài khoản |
| HĐĐT | Chưa làm MISA, FPT. Các bên khác đã code nhưng chưa gọi máy chủ thật hoặc máy thử (`briefs/hddt-4-ncc.md`, `hddt-vnpt.md`) |
| In | P3b-3: bấm thử app gốc bằng tài khoản không có quyền, rồi code. P5 nhập Excel làm theo spec riêng. P6 đóng. Còn bấm tay in danh sách, phiếu thu/chi, phiếu kho; chưa so bản in với app gốc; chưa thử máy in thật (`briefs/in-xuat-excel.md`) |
| Nhập Excel | Kiểm kê nhập từ máy kiểm kho (file .txt) |
| Hệ thống | Kích hoạt bản quyền mới có màn thông tin, chưa có luồng kích hoạt (`briefs/ban-quyen-thong-tin.md`). Kết nối máy chủ Firebird (chế độ server): spec NHÁP `specs/ket-noi-may-chu-firebird.md`, Chiến gác lại 10/12 |
| Danh mục | "Tìm kiếm..." ở menu chuột phải tab dưới đang mờ. Chưa xác minh "Thuộc tính" mờ ở tab của bảng |
| Giao diện | Áp style từng màn (ST5+). Ô ngày giờ ST4b chờ bấm tay (`briefs/style-st4b.md`) |
| Tab dưới | Tiêu chí còn mở ở `specs/tab-duoi-cay-trai/nghiem-thu.md` §1 |

## 2b. Tiền so với app gốc (đợt 1, `doi-chieu-tien-kho.md`)
- Ba chỗ lệch ở phiếu kho đã sửa (`17d9cf8`), chờ bấm tay.
- Làm tròn ở bán hàng: hóa đơn nhà hàng khớp gốc, không sửa (`doi-chieu-tien-kho.md` §5).

## 3. Lỗi hiển thị còn lại (sau `77b59bf`)
- Ba lỗi hiển thị (lưới món màn hẹp, nhãn ô lọc, hộp Cập nhật nhanh) đã sửa (`briefs/sua-hien-thi-0512.md`), chờ bấm tay.
- Hộp đặt bàn: đã sửa đè khung và cắt nhãn (`briefs/sua-hop-dat-ban.md`), chờ bấm tay.
- Ba lỗi thấy khi soát 03/12 đã sửa (`specs/sua-hien-thi-0312.md`), chờ bấm tay.

## 4. Nợ kiểm thử
- **Làm 08–09/12, chỉ mới build, chưa F5, chưa bấm tay:**
  - KDS (`f32e9b9`, `f23c66a`)
  - Màn hình phụ + cây giá COM (`1f3aa28`)
  - TV quảng cáo 2 đợt (`0cecf7a`, `7a03b68`)
  - AppFood polling (`723ae17`)
  - HĐĐT tự động (`942bdb1`)
  - Cấu hình máy in (`58fdcd2`)
  - In danh sách P3b-1/2 (`6c82e93`)
  - Lưu vết mở rộng
- Trạm chế biến: chưa thử tách phiếu 2 trạm, in bù, chuyển/gộp bàn, bill 2 thuế suất.
- AppFood P1: chưa in phiếu bếp thật, chưa xem nhấp nháy menu, đổi bảng màu, 125% DPI.
- Issue "Bấm thử" còn mở trên GitHub (bán hàng, thanh toán, quỹ, kho, công nợ, lương...); danh sách ở `specs/QUEUE.md`. Checklist test tay 07/12: `briefs/checklist-test-tay.md` (mục "Chưa test").
- Điểm **TẠM** về tiền và kho chờ Chiến xác nhận: issue #42, #47, #50, #82, #84, #86; câu hỏi spec #87.
- DPI: bố cục 125% mới chụp ngoài màn hình, chưa bấm tay; 150% chưa kiểm. Nhiều báo cáo chưa đối chiếu số với app gốc.
- Bộ cài: chưa thử máy sạch, chưa ký số, chưa xác nhận bản quyền FastReport, Aspose, Krypton.
- Selftest: lần chạy gần nhất 04/12. Từ đó chỉ build, theo lệnh Chiến; có selftest viết sẵn chưa chạy. Muốn chạy phải hỏi Chiến trước.

## 5. Việc gác lại
- Đọc mã form POS TAP (`POS_TAP_SRC_EXPORT/`) để rút công thức tiền, giá, kho, công nợ làm tài liệu đối chiếu (Chiến dặn nhắc).
- Bản tablet (MTB) làm sau.
- Chống dịch ngược (`briefs/chong-dich-nguoc.md`): đã dọn mã trong `TEMPLATE.FDB` của bộ cài, bỏ selftest khỏi Release, obfuscate; còn thử phần mạng.

## Đã bỏ, không làm
- Số phiếu Hóa đơn nhà hàng và Bảng lương: đóng (Chiến, 03/12/2026).
- Lịch sử tương tác hệ thống, Thiết kế giao diện màn cảm ứng (Chiến, 03/12/2026).
- Công cụ nhà phát triển (29/11), Gửi tin nhắn tới khách hàng (28/11).
- Karaoke, tính tiền giờ, loại phòng.
- Ẩn tiền ở tab hóa đơn Xuất, Chuyển, Kiểm kê khi thiếu "Xem giá nhập" (Chiến, 03/12/2026).
- App gốc sắp hết dùng thử: không cần lo, Chiến gia hạn được.
