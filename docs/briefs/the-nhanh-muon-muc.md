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
