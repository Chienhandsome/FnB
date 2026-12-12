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

Thứ tự và tên cột theo gốc khi đối chiếu được; cột nào gốc ẩn mặc định thì ẩn mặc định, bật lại được qua menu cột (mẫu `GridSettings` của app mới).

- **Đơn hàng:** Số hóa đơn, Bàn, Ngày, Bắt đầu, Kết thúc (HH:mm), Khách hàng, Tiền hàng, Tổng cộng, Khách đưa, Trả lại, Tiền thanh toán, Voucher, Thẻ trả trước, Trừ tích lũy, Tiền mặt, Chuyển khoản, Thẻ, Công nợ, Ghi chú. Cột tiền căn phải, một dòng tổng cuối lưới.
- **Mặt hàng:** Mã, Tên mặt hàng, Đơn vị, Số lượng, Thành tiền (gộp theo mặt hàng trong ngày). Cột cụ thể lấy từ `TouchStatsRepository.LoadData` (đã đối chiếu).
- **Thu chi:** Số phiếu, Giờ, Diễn giải, Thu, Chi, Người tạo.

Giá trị tiền định dạng theo `GiaBanLeUsd` (n2/n0).

## 3. Hành vi

- Đổi ngày hoặc tài khoản: tải lại, giữ tab đang xem, giữ ô chọn nếu bill còn trong danh sách.
- Tab Đơn hàng: **Mở** tắt khi chưa chọn dòng; double-click/Enter = Mở; hai tab kia không có Mở.
- **In báo cáo** bấm xong khóa nút tới khi in xong (tránh in đôi, như `ShiftClosingPrintCoordinator.IsBusy`).
- Phím: Esc = Thoát; F5 = tải lại; Ctrl+P = In báo cáo (khi có quyền).
- Lưới rỗng (ngày không có bill) hiện dòng "Không có dữ liệu" và các ô tổng bằng 0, không báo lỗi.
- Chủ đề tối/sáng đổi lúc chạy phải áp được cho hộp (kể cả lưới).
