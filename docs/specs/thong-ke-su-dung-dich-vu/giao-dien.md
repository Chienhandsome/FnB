# Thống kê (F9): giao diện

Hộp WinForms cho desktop (chuột và bàn phím), **không** dùng lại `TouchStatsForm` (nút to cảm ứng). Dùng design token + `ThemeManager`, không hard-code màu hay cỡ chữ; high-DPI; ít cuộn dọc.

## 1. Bố cục (kích thước gợi ý 1100 × 680, co giãn được)

```
┌ Thống kê ─────────────────────────────────────────────┐
│ Ngày [dd/MM/yyyy ▾]   Tài khoản [ Nguyễn A ▾ ]        │  hàng 1 (ô Tài khoản ẩn khi thiếu quyền, thay bằng nhãn tên)
│ ┌ ô tổng ─────────────────────────────────────────┐   │
│ │ Tiền mặt │ Chuyển khoản │ ATM │ Voucher │ Thẻ TT │   │  hàng ô tổng (ẩn khi thiếu quyền §nghiệp vụ 4)
│ │ Trừ tích lũy │ Công nợ │ Thu chi │  TỔNG (to nhất) │   │
│ └─────────────────────────────────────────────────┘   │
│ [Đơn hàng] [Mặt hàng] [Thu chi]                        │  tab (2 tab sau ẩn khi thiếu quyền)
│ ┌ lưới ───────────────────────────────────────────┐   │
│ └─────────────────────────────────────────────────┘   │
│ [Mở]                         [In báo cáo]  [Thoát]    │
└───────────────────────────────────────────────────────┘
```

## 2. Cột từng tab

Đã giải mã `ViewConfig` của 3 lưới gốc (12/12, `layout.xml` + `SCOLUMN`): tập cột và điều kiện **khớp**; thứ tự hiển thị gốc không đọc được nên lấy theo thứ tự cấu hình. Giá trị tiền định dạng theo `GiaBanLeUsd` (n2/n0).

- **Đơn hàng** (`LOAI = 0`, `DATHANHTOAN = 30`): Ghi chú, Số phiếu, Ngày, Khách hàng, Địa chỉ, Điện thoại, Tổng cộng, Phí vận chuyển, Tiền giảm giá, Tỉ lệ giảm giá, Tiền thuế, Tỉ lệ thuế, Tiền hàng, Giờ thanh toán, Khách đưa, Trả lại, Thanh toán, Voucher, Thẻ tt, Trừ tích lũy, Tiền mặt, Chuyển khoản, Thẻ, Bàn, Bắt đầu, Kết thúc (HH:mm), Còn nợ (= `CONGNO`). Gốc còn cột "Ngân hàng" (tên tài khoản ngân hàng) và "Còn nợ" dạng cờ `CONNO`, `Loại thanh toán`: chưa hiển thị (bản mới chưa đọc `DTAIKHOANNGANHANG` ở truy vấn này).
- **Mặt hàng:** Mã hàng, Mã sẵn có, Tên hàng, ĐVT, Đơn giá, Giảm giá %, Số lượng (`SUM(SLXUAT)`), Thành tiền (`SUM(THANHTIEN)`), gộp theo mã hàng, đơn giá, giảm giá, ĐVT, tên; bỏ dòng combo con (`COMBOPARENTID`) và xuất vật tư (`XUATVATTU`). Truy vấn của `TouchStatsRepository` khớp hoàn toàn.
- **Thu chi:** Số phiếu, Tên đối tượng, Diễn giải, Thu, Chi.

## 3. Hành vi

- Đổi ngày hoặc tài khoản: tải lại, giữ tab đang xem, giữ ô chọn nếu bill còn trong danh sách.
- Tab Đơn hàng: **Mở** tắt khi chưa chọn dòng; double-click/Enter = Mở; hai tab kia không có Mở.
- **In báo cáo** bấm xong khóa nút tới khi in xong (tránh in đôi, như `ShiftClosingPrintCoordinator.IsBusy`).
- Phím: Esc = Thoát; F5 = tải lại; Ctrl+P = In báo cáo (khi có quyền).
- Lưới rỗng (ngày không có bill) hiện dòng "Không có dữ liệu" và các ô tổng bằng 0, không báo lỗi.
- Chủ đề tối/sáng đổi lúc chạy phải áp được cho hộp (kể cả lưới).
