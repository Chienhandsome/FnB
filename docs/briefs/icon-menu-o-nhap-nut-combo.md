# Brief: icon menu chuột phải, ô nhập textfield, nút Sửa combobox

Spec: [`../specs/icon-menu-o-nhap-nut-combo/index.md`](../specs/icon-menu-o-nhap-nut-combo/index.md).

## Đã làm (16/12), đủ 3 đợt
- Spec `fa6b8d6`.
- Đợt 1 icon menu chuột phải: `8694d78` (issue #144).
- Đợt 2 ô nhập trên lưới, Thêm nhanh bàn: `f165946` (issue #145).
- Đợt 3 nút Sửa combobox 24 danh mục: `0b7fc2c`.
- Model: đợt 1 `claude-sonnet-5-5-high`; đợt 2, 3 `gemini-4-neon-high` (hạn mức Claude trên agy hết; đợt 3 Chiến chọn không chờ Opus).

## Còn
- Chiến bấm thử cả 3 đợt.
- Selftest toàn bộ trên `13340da` (16/12, Chiến đồng ý): 2523 đạt, 0 lỗi; không có ca mới cho 3 đợt này.

## Chưa kiểm
- Chưa mở app, chưa xem 125% DPI: ảnh dựng từ bản build (menu mẫu, lưới mẫu, popup mẫu, hộp Thêm nhanh bàn thật).
- Nút Sửa: chưa bấm thử hộp nào; hộp tiền (thanh toán, thu nợ, trả nợ, phiếu kho) chỉ kiểm qua đọc code (cùng mã thì không phát sự kiện chọn).
- Sửa giá, giảm giá, quy đổi trong hộp Sửa không tự áp lại vào phiếu đang nhập (giống nút Tải).
- Khoảng trắng cuối ở "Bắt đầu bằng" bị cắt khi lưu (có từ trước).
