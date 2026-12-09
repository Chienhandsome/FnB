# Brief: HĐĐT tự động sau thanh toán

Spec: [`docs/specs/hddt-tu-dong/`](../specs/hddt-tu-dong/index.md) (Chiến duyệt 09/12). Issue #100.

## Đã làm (09/12, agy 2 vòng, commit `942bdb1`, base `775ec6c`)
- File HĐĐT nâng lên schema 3: `HDDT_KETNOI.CHEDO`, `MOCTUDONG`; bảng `HDDT_TUDONG`.
- Cấu hình kết nối: nhóm Chế độ phát hành (Thủ công / Tự động sau thanh toán), hộp xác nhận lần đầu bật, chặn MobiFone và nhà cung cấp chưa hỗ trợ, bỏ Đang dùng thì về Thủ công, nhật ký "Đổi chế độ".
- Hàng đợi nền `EInvoiceAutoQueue` (60 s + `Wake` sau `ExecutePayment`), luật thuần `EInvoiceAutoRules` (thử lại 2/5/15/30/60 phút rồi mỗi giờ, tối đa 8 lần → Cần xuất tay).
- Danh sách HĐĐT: cột Tự động, lọc Cần xuất tay, nút Thử tự động lại; huy hiệu số trên menu HĐĐT và thẻ Truy cập nhanh; toast góc dưới phải.
- Vòng 2: quét bill đọc 2 tập ID một lần mỗi vòng (trước đó mở kết nối cho từng bill); bỏ việc chiếm nút menu gốc HĐĐT.

## Selftest luật thuần (09/12, Claude viết, chưa commit)
- `Diagnostics/SelfTest.EInvoiceAuto.cs`: 40 ca cho `EInvoiceAutoRules`: lịch thử lại, bảng §6, quyết định trước khi gọi, đổi chế độ, Thử tự động lại, hậu tố "(tự động)". Chạy 09/12: 40/40 đạt.
- Cả bộ: 1931 đạt, 13 lỗi, đều ở ca khác (Lưu vết UI, Sao lưu/Phục hồi, Sao lưu tự động, Ghi chú nhanh GCN-7). Không có mốc gần đây nên chưa biết lỗi có từ trước hay không.

## Chưa kiểm
- AC1, AC3–AC5, AC14, AC15 (CSDL, luồng nền, màn hình) chưa kiểm; chưa có ảnh màn có dữ liệu.
- Chưa thử với nhà cung cấp thật.

## Còn lại
- Chiến bấm thử với `--hddt-gia-lap` trên bản sao DB (các MST 0000000001–4, Order từ xa, tắt/mở app).
