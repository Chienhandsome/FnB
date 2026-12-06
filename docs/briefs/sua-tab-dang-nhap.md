# Sửa thanh tab đăng nhập (05/12/2026)

Base `f99e849`. Trạng thái: commit `902edac`. Chiến chọn mẫu B trong hai phác thảo (A gạch chân, B nền nhạt + ô chọn tô màu).

## Đã làm
- `Controls/SegmentedTabs.cs`: bỏ viền khung, viền ô chọn và bóng; bỏ thuộc tính `BorderColor` (chỉ form đăng nhập dùng).
- `LoginForm.cs`: nền thanh = thẻ trắng pha 11% màu chủ đạo; ô chọn tô màu chủ đạo, chữ `OnPrimary`; ô kia chữ mờ.
- Thao tác chuột, phím mũi tên, khung chấm khi dùng bàn phím giữ như cũ.

## Đã kiểm
- Build đạt; `--render-login` bảng màu Cam Nắng (tab Đăng nhập), Cà Phê, Matcha, Xanh Biển (tab Cơ sở dữ liệu).

## Chưa kiểm
- Selftest chưa chạy. Chưa bấm tay trong app thật.
