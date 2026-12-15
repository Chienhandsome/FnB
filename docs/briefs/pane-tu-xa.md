# Brief: Pane "Trạng thái & cài đặt" màn Từ xa (#9)

Patch `D:\fnb-claude\patches\pane-tu-xa.patch`, base `f124920`. Chưa áp, chưa commit.

## Đã làm (theo mẫu Chiến duyệt 14/12, `docs/work/yeu-cau-14-12-toi.md` #9)
- `Remote/RemoteToggleSwitch.cs` (mới): công tắc lớn "Cho phép order từ xa" dạng rãnh + núm, bật màu `Success`, tắt xám nhạt; vẫn là `CheckBox` nên `Checked/CheckedChanged` và logic bật/tắt giữ nguyên.
- `Remote/RemoteOrderView.Style.cs` (mới): chỉ "Lưu cổng" là nút cam đặc; Cài đặt mạng, Kiểm tra, Đổi mã kết nối, Tài khoản VietQR viền cam nền trắng; "Hướng dẫn" nền cam nhạt; "Đổi mã kết nối" chữ đậm, màu đậm hơn; tiêu đề nhóm Kết nối (icon `link`) và Quản lý (icon `settings`).
- `RemoteOrderView.cs`: đổi kiểu `_chkEnabled`, gọi `ApplyLeftPaneStyle` trong `ApplyTheme`. Hàng công tắc cao 44px.
- Khung trạng thái đổi màu (xanh lá chạy / xám tắt / đỏ lỗi) đã có sẵn (`RemoteStatusPill`), giữ nguyên.
- Mọi màu lấy từ `ThemeTokens`.

## Kiểm
- Build ĐẠT, Test-Rules ĐẠT. Ảnh trước/sau: scratchpad `anh/remote-truoc-sau.png`.

## Chưa kiểm
- Icon nhóm: công cụ chụp ngoài app không thấy (đường dẫn `Assets/icons` theo thư mục exe), cần xem trong app.
- Trạng thái đang chạy (công tắc xanh, khung xanh) và lỗi: chưa chụp. Bấm công tắc bằng chuột và phím Space. Đổi 5 bảng màu. Selftest không chạy.
