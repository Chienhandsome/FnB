# Brief: Đợt In 2 (spec `docs/specs/in-dot-2.md`)

Cập nhật 30/11/2026. Base: `main` sau commit `e0a4f63`; phần B đã code (`205f642`).

## Đã làm
- Spec nháp, chưa duyệt (chưa có code). Mở rộng `in-xuat-excel/`.
- **Phần B (Số phiếu) đã viết đủ để duyệt** (§3, B.0 đến B.6): nơi lưu định dạng là `NOTEMPLATE` (`STABLEDESC` hoặc `SFORM`), không có bộ đếm riêng, số kế = MAX các số khớp mẫu + 1 (hàm `DbUtils.GenSoHoaDon` của `No1Lib.Sys.DLL`). Xác minh bằng đổi thử Báo giá, Phiếu thu, Phiếu nhập kho, Phiếu chi trên bản chép app gốc, so DB trước/sau, đã trả lại DB.
- Phần A (Mẫu hóa đơn): đã xem app gốc 28-29/11; còn chờ chốt giấy phép FastReport Designer.

## Còn lại
- Phần B (Số phiếu): **xong**, code `205f642`, xem `docs/briefs/so-phieu.md`; chờ Chiến bấm thử (issue #68).
- Phần C (In danh sách), D (nhập Excel), E (Ctrl+P): cần Chiến mở app gốc để chụp.

## Chưa kiểm
- Hộp của Phiếu xuất kho, chuyển kho, kiểm kê, Đặt hàng, thu công nợ, Hóa đơn nhà hàng, Bảng lương (suy ra cùng cú pháp).
- Dòng "Quản lý nhập kho" có dùng để sinh số không.
- Hết số (`99999`) sinh trùng: suy ra từ mã, chưa thử trên app.
