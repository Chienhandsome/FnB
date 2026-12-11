# Màn cảm ứng đợt 1: Ghi chú, Tồn kho, Báo cáo, Hộp thông báo

- Trạng thái: **ĐÃ DUYỆT** (Chiến, 11/12/2026: "Duyệt, làm đi")
- Sửa quy tắc "mở đúng màn desktop" ở [menu-chinh.md](menu-chinh.md) §4 cho ba mục này.
- Nguồn: giải mã `No1Lib.Sys.Ts.DLL` (`QuickNoteTs`, `TonKhoTs`, `ChiTietTonKho`, `ReportViewer`, `TsMessageBox`) và ảnh
  chạy gốc ở `D:\Working\fnb-agy-work\_tmp\pos-cam-ung-goc-menu\`.

## 1. Chung
- Mỗi màn chiếm toàn màn hình, dải tiêu đề trên, nút to nổi như các màn cảm ứng đã có, màu và chữ lấy từ theme.
- Thoát màn nào cũng về menu chính. Dữ liệu, quyền, công thức dùng lại service hiện có; chỉ thay lớp màn hình.
- Bản desktop không đổi.

## 2. Ghi chú nhanh
- Ô soạn lớn, bàn phím ảo bên dưới (dùng lại `TouchQwertyKeyboard`), "Hủy bỏ" và nút lưu (mũi tên xanh).
- Chỉ ghi chú **đầu tiên** của người dùng (theo `TIMECREATED`); không lật trang, không thanh định dạng. Chưa có thì tạo khi lưu.
- Nút lưu: ghi rồi đóng. "Hủy bỏ": đã sửa thì hỏi "DỮ LIỆU ĐÃ THAY ĐỔI, BẠN CÓ MUỐN THOÁT KHÔNG?".
- **Khác gốc (đề xuất):** gốc đọc ghi nội dung dạng chữ thô, không đọc được ghi chú định dạng của bản desktop. Bản mới giữ
  RTF như [ghi-chu-nhanh.md](../ghi-chu-nhanh.md): gõ và xóa lùi mà không làm mất định dạng sẵn có.

## 3. Tồn kho
- Cột trái: "KHO HÀNG" (Tất cả + từng kho), "NHÓM HÀNG" (Tất cả + từng nhóm, cuộn bằng vuốt hoặc nút), ô "TỒN <> 0".
- Giữa: lưới mặt hàng, cùng cột, quyền xem giá và số liệu với màn tồn kho desktop, thêm "Giá trị bán" = giá bán x tồn,
  "Giá trị vốn" = giá vốn x tồn.
- Dưới: REFRESH; CHI TIẾT (mờ tới khi chọn dòng); XUẤT EXCEL; TÌM (bật tắt bàn phím ảo, lọc khi gõ); THOÁT.
- Chọn kho thì nạp lại; chọn nhóm, tích "TỒN <> 0", gõ tìm chỉ lọc trên dữ liệu đã nạp.
- CHI TIẾT: màn "CHI TIẾT TỒN KHO - <TÊN HÀNG>", các lần nhập xuất theo ngày tăng dần, cột tồn lũy kế; nút ĐÓNG.
- Bánh răng cột hiển thị như các lưới cảm ứng khác ([banh-rang.md](banh-rang.md)).

## 4. Báo cáo
- Trái: nút "LỌC THAM SỐ" (đang sáng; bấm để ẩn hiện cột lọc cho trang in rộng ra), các ô tham số của đúng báo cáo đó cỡ
  chạm, nút "TẢI DỮ LIỆU".
- Phải: tiêu đề tên báo cáo; thanh nút IN, XUẤT, trang trước, số trang, trang sau, thu nhỏ, phóng to, THOÁT; trang xem trước
  vừa chiều ngang.
- Đổi tham số thì tự nạp lại khi các ô bắt buộc đã đủ; mở màn cũng vậy.
- Số liệu, tham số, mẫu in, quyền lấy từ màn báo cáo desktop tương ứng. Báo cáo nào không đưa được vào khung này (không có
  mẫu in) thì vẫn mở màn desktop và phải được liệt kê khi bàn giao.

## 5. Hộp thông báo
- Khi đang chạy cảm ứng, mọi thông báo và câu hỏi đi qua `Msg` hiện hộp cảm ứng: dải "THÔNG BÁO", biểu tượng theo loại,
  nội dung, nút OK và HỦY BỎ cỡ chạm (hộp chỉ báo tin thì chỉ OK). Chạy desktop giữ nguyên.
- Selftest và chế độ im lặng của `Msg` không đổi.

## 6. Nghiệm thu
- [ ] Menu cảm ứng mở Ghi chú, Tồn kho, một báo cáo: đều ra màn cảm ứng, Thoát về menu.
- [ ] Ghi chú lưu từ cảm ứng mở được ở desktop, định dạng cũ còn nguyên; Hủy bỏ không ghi.
- [ ] Số tồn từng mặt hàng khớp màn desktop cùng kho; tài khoản không xem giá không thấy cột giá và giá trị.
- [ ] Báo cáo cùng tham số cho cùng số với desktop.
- [ ] 1366x768 không cắt chữ ở cả hai theme; build đạt, `Test-Rules.ps1` đạt.

## 7. Làm
Ba gói cho `agy`: (a) hộp thông báo + ghi chú; (b) tồn kho + chi tiết; (c) khung báo cáo. File `.cs` mới tối đa 500 dòng.
