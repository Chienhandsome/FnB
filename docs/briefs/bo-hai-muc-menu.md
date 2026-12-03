# Bỏ hẳn "Lịch sử tương tác hệ thống" và "Thiết kế giao diện màn cảm ứng"

Chiến chốt 03/12/2026. Base `084e33d`, **commit `b297329`** (chưa push).

## Đã làm
- `Shell/MainMenuBuilder.cs`: gỡ hai mục khỏi menu Quản trị; "Thiết kế giao diện màn cảm ứng" (dòng SMENU) bị chặn ở menu, thanh công cụ, Truy cập nhanh. DB không đổi.
- Tách thanh công cụ và Truy cập nhanh sang `Shell/MainMenuBuilder.Toolbar.cs` (file cũ quá 500 dòng).
- Sửa một ca trong `SelfTest.HeThong.cs` theo menu mới.
- `docs/viec-con-lai.md` (mới): danh sách việc còn lại.

## Đã kiểm
- Build đạt. Dựng menu trên bản copy CSDL: Quản trị, thanh công cụ, Truy cập nhanh không còn hai mục.

## Chưa kiểm
- Không chạy selftest. Chưa bấm tay.
