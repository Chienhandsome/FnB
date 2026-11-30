# Brief: Số phiếu (spec `docs/specs/so-phieu.md`, phần B của in-dot-2)

Cập nhật 30/11/2026. Code `205f642` trên `main` (agy 2 vòng, base 08a22e5 rebase lên e3e34ea). Issue #68.

## Đã làm
- `DocumentNumber` (Domain) phân tích mẫu: `(yy)`, `(yyyy)`, `(MM)`, `(dd)`, hậu tố, nhóm `(*)` đầu tiên (1 đến 9 sao), validator đúng chữ gốc, dòng thông tin "Có … chuỗi từ … đến …". Hết số thì báo lỗi, không sinh trùng.
- `DocumentNumberRepository` (Data): sinh số theo `GenSoHoaDon` (lọc độ dài, tiền tố, hậu tố, năm/tháng/ngày của cột `NGAY`), đọc/ghi `NOTEMPLATE` (STABLEDESC hoặc SFORM, STATUS = 30), mẫu mặc định một chỗ (`DocumentNumberSpec.cs`, bảng B.3). Mọi nơi sinh số cũ gọi vào đây.
- Nhóm "Số phiếu" 11 dòng trong Cấu hình toàn hệ thống + hộp "Cấu hình cách sinh <chứng từ>" (`NumberTemplateDialog`), có nhắc B5, có lưu vết.
- Vòng 2: dialog thu/chi, tạm ứng, chi lương, hoàn cọc, thu công nợ sinh số theo ngày của phiếu và sinh lại khi đổi ngày (nếu chưa sửa tay).
- Selftest 1578 → 1589, 0 lỗi (11 ca "Số phiếu B.6-*").

## Còn lại / chưa kiểm
- Chiến bấm thử trên bản sao DB (xem issue #68).
- Phiếu thu công nợ dùng mẫu `PTCN` của SFORM riêng: đối chiếu bằng DB và mã, chưa tạo phiếu thật ở app gốc.
- Hết số: chỉ kiểm hàm sinh số và hủy giao dịch, chưa thử lưu phiếu thật bị chặn.
- Hóa đơn nhà hàng và Bảng lương: nút "…" khóa (B3, B4); Bảng lương chưa có nơi lưu.
- Ảnh dialog chỉ một theme, chưa kiểm 125% DPI. `BookingEditDialog` chưa sinh lại số khi đổi ngày.
