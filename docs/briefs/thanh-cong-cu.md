# Thanh công cụ tùy chỉnh (03/12/2026)

Spec: `docs/specs/thanh-cong-cu.md`. Base `0fd525f`. Đã commit 03/12.

## Đã làm
- Bỏ nút "Báo cáo"; thêm nút "Tùy chỉnh" cuối thanh.
- Mới: `Infrastructure/ToolbarSettings.cs`, `UI/Shell/ToolbarLayout.cs`, `UI/Dialogs/ToolbarCustomizeDialog.cs`.
- Sửa: `MainMenuBuilder`, `MainForm`, `IconToolbar` (tooltip khi nhãn bị cắt), `IconCatalog`.

- 03/12: 3 nút cố định căn sát phải (`IconToolbar`).

## Đã kiểm
- Build đạt; ảnh dựng thanh (1366×768) và hộp tùy chỉnh.
- Lưu/đọc lại bằng script: mặc định, bỏ hết, ID lạ, vạch thừa, tài khoản khác.

## Chưa kiểm
- Bấm tay trên app: thêm/lên/xuống/lưu, mở màn từ nút mới và nút báo cáo.
- Tài khoản thiếu quyền; DPI 125/150%.
- Chưa bổ sung biểu tượng riêng cho mục đang dùng hình mặc định.
- Không viết/chạy selftest (Chiến dặn).
