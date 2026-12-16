# Thẻ Truy cập nhanh mượn mục cho đủ 4 (13/12/2026)

Chiến: thẻ Khách hàng, Công nợ, Hóa đơn điện tử không đủ 4 mục. Chiến duyệt đề xuất.

Đã làm (base b662845, chưa commit):
- `Shell/MainMenuBuilder.QuickBorrow.cs` (mới): thẻ chưa đủ 4 thì mượn mục nhóm khác, chỉ mục có quyền và đang bật theo cấu hình, không trùng.
  - Khách hàng: Khách đặt hàng (Khuyến mại, Voucher, Thẻ trả trước vẫn ưu tiên nếu cửa hàng bật).
  - Công nợ: Danh mục phiếu thu, Danh mục phiếu chi.
  - Hóa đơn điện tử: Điều chỉnh hóa đơn, Danh mục hóa đơn hủy.
- `MainMenuBuilder.cs` gọi `FillQuickBorrowed` sau `ExtraMenu.Add`.

Đã kiểm: build (thư mục tạm), Test-Rules ĐẠT, chụp trang chủ: Công nợ và HĐĐT đủ 4; Khách hàng 3 vì bản CSDL tắt khuyến mại/voucher/thẻ trả trước.
Chưa kiểm: tài khoản ít quyền, bấm các mục mượn. Selftest không chạy.

## Thẻ Khách hàng đủ 4 mục (16/12/2026, base 5bbefab)
- Chiến chọn mục thứ 4: "Công nợ khách hàng" (trùng thẻ Công nợ là chủ ý).
- `Shell/MainMenuBuilder.QuickBorrow.cs`: thẻ Khách hàng mượn thêm mục này sau "Khách đặt hàng".
- Cửa hàng bật khuyến mại/voucher/thẻ trả trước thì các mục đó chiếm chỗ trước, mục mượn có thể không hiện.
- Đã kiểm: build (thư mục tạm), Test-Rules ĐẠT, ảnh `--render-main` admin 1920x1040 Cam Nắng đủ 4 mục.
- Chưa kiểm: bấm tay mục mới, tài khoản ít quyền, theme khác. Selftest không chạy.
