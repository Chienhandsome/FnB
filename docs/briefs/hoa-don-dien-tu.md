# Hóa đơn điện tử — phần chung (05/12/2026)

Spec: `docs/specs/hoa-don-dien-tu/index.md`. Base `40fcce6`. Trạng thái: **Chiến duyệt spec 05/12 + sửa đổi 1**, Claude tự viết code (không qua agy), Chiến bảo selftest rồi commit, push lên `main` (05/12).

## Đã làm
- Domain/Data: model, file `<db>_HDDT.FDB` (4 bảng, tạo khi mở màn HĐĐT), repository bản ghi/kết nối/nhật ký, đọc bill đã thanh toán.
- Services `EInvoice/`: tính tiền/thuế (§5), kiểm người mua, DPAPI máy, interface nhà cung cấp, 5 bên "chưa hỗ trợ" (chỉ có ô cấu hình), bộ giả lập `--hddt-gia-lap`, gọi HTTP chung, dịch vụ xuất có chống trùng, kiểm tra lại, gửi tiếp, đánh dấu bỏ, tải PDF.
- Sao lưu tay/tự động kèm `_HDDT.gbk`, phục hồi kèm; dọn bản tự động cũ xóa luôn file kèm.
- UI: menu HĐĐT 2 mục (Cấu hình chỉ admin), tab Danh sách, tab Cấu hình, hộp Xuất, hộp lý do/nhật ký, nút "Xuất HĐĐT" ở Quản lý bán hàng, cảnh báo khi Cập nhật/Hủy phiếu bill đã xuất.
- Sửa đổi 1: MISA/FPT "chưa hỗ trợ"; Lập HĐ thay thế (cột THAYTHECHO/LYDOTHAYTHE/KHOATHAYTHE, trạng thái 80 "Đã bị thay thế", file HĐĐT cũ tự nâng lên phiên bản 2).
- Kiểm: build MSBuild sạch; script giả lập trên bản chép `DEMO.FDB`: luồng gốc không FAIL, sửa đổi 1 34/34 (nâng cấp file cũ, quyền (đã bỏ ở sửa đổi 2), thay thế Lỗi/Chưa rõ/Đã tạo→Gửi tiếp/thay 2 lần/bill hủy); chụp `--render-screen` 6 màn.

## Sửa đổi 2 (05/12, base `f99e849`, commit `321a6c6`)
- Bỏ ô Môi trường: luôn là thật (`MOITRUONG` ghi 1, không đọc); hộp Xuất hiện nhãn đỏ (sửa đổi 3: có cờ máy thử thì đổi).
- Bỏ quyền xuất theo nhóm (màn chọn, kiểm ở Services, repository); ai đăng nhập cũng xuất được. Bảng `HDDT_QUYEN` để nguyên, không dùng.
- Bỏ dòng ghi chú dưới ô Nhà cung cấp ở tab Cấu hình (thuộc tính `Guide` của nhà cung cấp vẫn còn).
- Kiểm: build đạt, chụp 125% tab Cấu hình và hộp Xuất; selftest 06/12 1871/0 (chạy trên `26e2f64`).

## Lệch so với spec (cần Chiến xem)
- Mã hóa mật khẩu đặt ở Services (Services không tham chiếu Infrastructure).
- Cảnh báo bill đã xuất hiện lúc bấm Cập nhật / Hủy phiếu, không phải lúc mở bill (mở bill chỉ để xem).
- Hộp cảnh báo dùng `Msg.Confirm` (nút Có/Không, chưa theo theme, chờ ST3), chưa phải Tiếp tục/Thôi.
- Nút Xuất HĐĐT ở Quản lý bán hàng luôn bấm được; bill không đủ điều kiện thì báo lý do.
- Thư mục lưu PDF chỉ nhớ trong phiên chạy app.
- Firebird embedded khóa file độc quyền nên ca "hai máy cùng xuất" khó xảy ra; ràng buộc UNIQUE vẫn chặn.

## Còn lại
- Hỏi kế toán câu mở 7 (thay thế hay điều chỉnh, biên bản, bill hủy).
- Spec 5 nhà cung cấp đã viết và **Chiến duyệt** 05/12; VNPT đã làm (`docs/briefs/hddt-vnpt.md`); Bkav, EasyInvoice, Viettel, MobiFone đã làm (`docs/briefs/hddt-4-ncc.md`, một commit chung): `docs/specs/hddt-{vnpt,bkav,easyinvoice,viettel,mobifone}/` + sửa đổi 3 (`nha-cung-cap.md` §5: cờ `--hddt-may-thu`, token, phân loại lỗi, ký hiệu nhập tay). Commit `15cf928` (VNPT), `26e2f64` (4 bên còn lại). Sếp xin tài khoản thử.
- Selftest 05/12: lần 1 1813/1 (ST4-3: màn HĐĐT dùng CheckBox/ListBox thô), đã đổi sang control theo theme; lần 2 **1814/0**. Ô chữ một dòng đổi sang `InputBox`.

## Chưa kiểm
- Bấm tay trong app thật (mở tab, hộp Xuất chạy nền 90 giây, Tải PDF mở file).
- Bill có giảm giá tổng/phí dịch vụ/thuế bill: DEMO chỉ có 2 bill 1 dòng; mới kiểm bằng code, chưa có dữ liệu.
- Dòng con combo (§5.1), chưa gọi API nhà cung cấp nào.
- Thay thế: bản giả lập chỉ nhớ HĐ trong một lần chạy app; mẫu biên bản với người mua chưa có (chờ kế toán).
