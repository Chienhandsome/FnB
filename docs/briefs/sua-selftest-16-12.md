# Sửa 9 ca selftest lỗi (16/12)

Code `b87629b` (agy 1 vòng, không sửa tay). Selftest 2487 đạt, 9 lỗi → 2523 đạt, 0 lỗi.

## Nguyên nhân và cách sửa
- 3 ca số phiếu đặt hàng và lịch: CSDL mẫu đã có 2 đơn; kỳ vọng giờ tính từ SQL của test, khối lịch không còn dừng sớm.
- 3 ca cấu hình HĐĐT: dữ liệu mẫu không mã hóa; `await` chạy sai luồng khi selftest (app thật không bị).
- 1 ca danh sách HĐĐT: ghi chữ vào cột số `TDONHANG.SOHD`, khối này trước đó chưa từng chạy.
- Phiếu nhập kho (lỗi app): khung hẹp thì ô Tìm còn 39px ở 125% DPI; hàng tìm nay tách 2 dòng khi hẹp.
- Phiếu kiểm kê (lỗi app): `ToolbarFit` chỉ co khi đổi cỡ; nay co ngay lúc mở nếu đang tràn (ảnh hưởng mọi thanh dùng nó, chỉ khi tràn).

## Chưa kiểm
- Bấm thử trong app; hộp phóng to ở màn rộng (bố cục 1 dòng giữ theo code, chưa chụp); tỷ lệ 100% và 150%.

## Lưu ý
- Tên vài ca đổi theo, bảng tên cũ và mới nằm trong `D:\Working\fnb-agy-work\_tmp\sua-selftest-1612\AGY-NOTES-r1.md` (ngoài repo).
