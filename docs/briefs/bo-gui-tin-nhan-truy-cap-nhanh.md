# Bỏ "Gửi tin nhắn tới khách hàng" khỏi Truy cập nhanh (03/12/2026)

Base `0fd525f`. Đã commit 03/12.

## Đã làm
- `Shell/MainMenuBuilder.cs`: thêm `QuickHiddenTitles` và lọc khi dựng thẻ Truy cập nhanh (`BuildQuickGroups`).
- Menu thả xuống, thanh công cụ không đổi.

## Đã kiểm
- Build x86 đạt, không có lỗi CS.
- Chưa chạy app/selftest xác nhận thẻ không còn hiện (Chiến dặn selftest gộp lúc khác).

## Chưa rõ
- Mục này có cờ TOOLBAR trong DB hay không; nếu có, nó vẫn hiện trên thanh công cụ.
