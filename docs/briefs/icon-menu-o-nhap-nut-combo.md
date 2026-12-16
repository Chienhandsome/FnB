# Brief: icon menu chuột phải, ô nhập textfield, nút Sửa combobox

Spec: [`../specs/icon-menu-o-nhap-nut-combo/index.md`](../specs/icon-menu-o-nhap-nut-combo/index.md).

## Đã làm (16/12)
- Spec duyệt và push `fa6b8d6`.
- Đợt 1 icon menu chuột phải: `8694d78` (agy `claude-sonnet-5-5-high`; Claude thêm 4 luật nhãn và 8 PNG).
- Model agy (Chiến chốt vì Gemini sắp hết hạn mức; ngoại lệ quy tắc 4 `model-agy.md`, chỉ việc này): đợt 1, 2 Sonnet; đợt 3 `claude-opus-5-5-high`.

- Đợt 2 ô nhập: `f165946` (agy `gemini-4-neon-high`; Sonnet hết hạn mức 5 giờ, không đổi file nào).
- Lưu ý có sẵn từ trước: khoảng trắng cuối ở "Bắt đầu bằng" bị cắt khi lưu; nay "Dữ liệu mẫu" cũng hiện đúng như vậy.

## Còn
- Đợt 3 (nút Sửa combobox), model `claude-opus-5-5-high`.
- Chiến bấm thử đợt 1, 2.

## Chưa kiểm
- Không chạy selftest. Chưa xem ở 125% DPI, chưa mở app: ảnh menu dựng từ bản build với mục mẫu.
- Mục không khớp bảng (tên cột trong "Sắp xếp theo", tên tab tràn) hiện ô glyph cam mặc định.
- Đợt 2 chưa mở trên màn thật (chỉ hộp Thêm nhanh bàn và lưới mẫu), chưa xem 125%.
