# Đợt 1: tiền và kho

03/12/2026. Base `0099f5e`. Chỉ tài liệu, chưa sửa code.

## Đã làm
- Quét công thức ẩn trong mọi `layout.xml`; đối chiếu phiếu kho. Kết quả: `doi-chieu-tien-kho.md`.
- Sửa hai nhận định cũ trong `pos-tap-nghiep-vu-kho.md`; ghi T1 của spec xuất chuyển kho bị bác.
- Comment issue #42, #47.
- Sửa phiếu kho theo `specs/sua-lam-tron-kho.md` (Chiến duyệt), **commit `17d9cf8`**.

- Khóa ô Thành tiền phiếu xuất, chuyển như app gốc (Chiến chốt), **commit `0df131c`**; bỏ hàm suy ngược giá của phiếu kho, sửa ca selftest hộp phiếu.

- Rà làm tròn bán hàng: hóa đơn nhà hàng khớp gốc, không đổi code (đọc mã; chưa đo trên app gốc).

## Đã kiểm
- Dựng hộp xuất và chuyển, thêm một dòng: ô Thành tiền chỉ đọc, SL, Đơn giá, % giảm sửa được.
- Build x86, 51 cảnh báo như trước; 227 mục chụp ở 96 và 120 DPI không lỗi.
- Bản copy CSDL: lưu rồi đọc lại phiếu xuất và chuyển kho, % giảm và thành tiền đúng ở cả dòng đối ứng.

## Còn
- #42.1, #42.2: cần chạy app gốc (báo Chiến trước khi mở).
- #50: cột lưu số tiền của "Giảm giá tiền theo sản phẩm".

## Chưa kiểm
- Selftest chưa chạy (`SelfTest.StockRounding.cs` và ca cũ). Làm tròn phiếu nhập chưa thử qua màn hình.
- Chưa bấm tay, chưa đo trên app gốc. Phiếu đã lưu trước đó không tính lại.

## Đối chiếu công nợ trên app gốc (03/12)
- Kết quả ở `doi-chieu-tien-kho.md` §6; không đổi code. `DATA.FDB` gốc giữ nguyên mã băm.
- Chiến chốt: giữ cách tính nợ NCC của bản mới (khác danh sách của app gốc khi phiếu xuất trả có tiền thanh toán).
- Chưa kiểm: app gốc xử lý `TCHITIETTHANHTOAN`, `LAPHIEUTHUCONGNO = 30` do bản mới ghi.

## Chiến chốt 03/12
- Tính lại giá vốn (#47.1, #47.2) và voucher (#50.3): giữ như đang làm, không đổi code.
