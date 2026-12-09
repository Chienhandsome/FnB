# Brief: HĐĐT tự động sau thanh toán

Spec: [`docs/specs/hddt-tu-dong/`](../specs/hddt-tu-dong/index.md) (Chiến duyệt 09/12). Issue #100.

## Đã làm (09/12, agy 2 vòng, commit `942bdb1`, base `775ec6c`)
- File HĐĐT nâng lên schema 3: `HDDT_KETNOI.CHEDO`, `MOCTUDONG`; bảng `HDDT_TUDONG`.
- Cấu hình kết nối: nhóm Chế độ phát hành (Thủ công / Tự động sau thanh toán), hộp xác nhận lần đầu bật, chặn MobiFone và nhà cung cấp chưa hỗ trợ, bỏ Đang dùng thì về Thủ công, nhật ký "Đổi chế độ".
- Hàng đợi nền `EInvoiceAutoQueue` (60 s + `Wake` sau `ExecutePayment`), luật thuần `EInvoiceAutoRules` (thử lại 2/5/15/30/60 phút rồi mỗi giờ, tối đa 8 lần → Cần xuất tay).
- Danh sách HĐĐT: cột Tự động, lọc Cần xuất tay, nút Thử tự động lại; huy hiệu số trên menu HĐĐT và thẻ Truy cập nhanh; toast góc dưới phải.
- Vòng 2: quét bill đọc 2 tập ID một lần mỗi vòng (trước đó mở kết nối cho từng bill); bỏ việc chiếm nút menu gốc HĐĐT.

## Chưa kiểm
- Không chạy selftest (Chiến chọn chỉ build); chưa có selftest cho `EInvoiceAutoRules`.
- AC1–AC16 chưa kiểm, chỉ đọc code. Chưa có ảnh màn có dữ liệu.
- Chưa thử với nhà cung cấp thật.

## Còn lại
- Chiến bấm thử với `--hddt-gia-lap` trên bản sao DB (các MST 0000000001–4, Order từ xa, tắt/mở app).
- Đề xuất: viết selftest cho bảng quyết định và lịch thử lại trước khi bật ở quán.
