# Sửa bố cục hộp đặt bàn

- Base: `340d7cd`. Đã commit, push `main` (Chiến duyệt 05/12).

## Nguyên nhân (đo vị trí trước khi sửa)
- `SplitContainer` và hai lưới `Dock = Fill` được thêm sau cùng nên chiếm cả khung: khối thông tin, thanh công cụ và hai hàng nút đè lên (mất tiêu đề cột).
- `SplitterDistance = 445` đặt khi khung còn rộng 150 nên lưới trái chiếm 1219/1512, lưới chi tiết còn 289.

## Đã sửa (`BookingEditDialog.cs`)
- `BringToFront` cho khung chia và hai lưới; lưới trái giữ 445 (spec `khach-dat-hang.md` §1.2), phần rộng thêm cho lưới chi tiết.
- Nút "Thêm" nằm gọn trong khung trái; tiêu đề cột cao 44 để hiện hai dòng.
- Nới nhãn bị cắt: Số phiếu, Đặt lúc, Màu, Điện thoại, Mục đích, Yêu cầu khác (lệch vài đơn vị so với tọa độ gốc).
- Thêm màn chụp `--render-screen preview.bookingedit`.

## Đã kiểm
- Build x86 đạt. Selftest 1819/0 (5,7 phút, bản copy CSDL mẫu). Chụp 125% bằng app: không còn đè, không cắt nhãn.
- Đo ở ba cỡ (1536, 1093, 1020 đơn vị) sau bước sửa thứ tự: không còn control đè lên Fill.

## Chưa kiểm
- Chưa bấm tay. Biến thể mở từ lịch (không thanh công cụ) chưa chụp.
- Khi thu nhỏ khỏi tối đa hóa, hai lưới chỉ còn khoảng 2 dòng.
