# Menu chuột phải cho mọi bảng (DataGridView) chưa có (20/12/2026)

Chiến: "ở đâu có component table là thêm hết". Không giao agy. Base `1b70a07` (origin/main). Chưa commit.

## Đã làm
- `Controls/GridContextMenu.cs` (mới): `Build` dựng menu 6 mục (Sao chép ô/dòng, Tự động dãn cột, Cột hiển thị, Xuất Excel, In danh sách);
  `AttachDefault` gắn một lần cho mỗi bảng.
- `ThemeApplier.ApplyGrid` gọi `GridContextMenu.AttachDefault`, nên mọi DataGridView đi qua theme đều có menu, không phải sửa từng màn.
- Bảng đã có menu riêng không bị đè: chuột phải thả ra thì đợi xong mọi xử lý chuột của màn (BeginInvoke); chỉ hiện menu mặc định khi
  `ContextMenuStrip == null` và không có `ThemedContextMenu` nào bắt đầu mở (đếm `ThemedContextMenu.OpeningCount`, tính cả lần bị hủy).
- `ActivityLogView.GridMenu.cs` dùng lại `Build` (bỏ bản chép trùng).
- Tên file Excel / tiêu đề in lấy từ tiêu đề cửa sổ chứa bảng.

## Đã kiểm
- Build MSBuild Debug OK; `Test-Rules.ps1` ĐẠT.

## Selftest (20/12)
- Thêm `Diagnostics/SelfTest.GridMenu.cs` (5 ca: chuột trái, chuột phải bảng thường đủ 6 mục, lần hai không trùng, bảng có ContextMenuStrip riêng, bảng tự mở menu ở MouseDown). Gửi thông điệp chuột thật bằng PostMessage.
- Ca đầu lộ lỗi thật (menu hiện đôi khi menu màn gắn trước); sửa bằng `IMessageFilter` ghi mốc ở WM_RBUTTONDOWN.
- Kết quả cuối: 2535 đạt, 1 lỗi: `ComboFooterB1 (f)` Voucher.PartnerMustBeNull, không liên quan menu (nhiều khả năng do sửa dở CatalogLinks của việc khác trong cây, chưa chứng minh).
- Rà tĩnh: mọi DataGridView đều đi qua ThemeApplier (RolesPanel được hộp chứa tô theme).

## Chưa kiểm
- Chưa bấm tay chuột phải. Cần xem: bảng có menu riêng không hiện hai menu; bảng nhập sửa dòng (hộp nhập phiếu/khuyến mãi) không vướng khi đang sửa ô;
  hộp thoại tiêu đề rỗng.
- Bảng cảm ứng `TouchPagedGrid` (không phải DataGridView) không có menu này, cố ý.
- Việc còn: `DetailGridMenu` (menu pane dưới) vẫn là menu riêng, giữ nguyên.

## Menu chung cho cây (TreeView) — 20/12
- `Controls/TreeContextMenu.cs`: Sao chép tên nhánh, Mở rộng tất cả, Thu gọn tất cả; gắn từ `ThemeApplier` và `FilterTree.ApplyTheme` (cây con của FilterTree không đi qua ThemeApplier). Cùng cách đếm menu như bảng, không đổi nút đang chọn.
- `SelfTest.TreeMenu.cs` 5 ca. Selftest: 2540 đạt, 1 lỗi cũ (`ComboFooterB1 (f)`). Ca cây có ContextMenuStrip chỉ kiểm menu mặc định không hiện (TreeView gốc có thể không sinh WM_CONTEXTMENU từ thông điệp giả).
- Chưa làm: ListView `ImageLibraryDialog` (cần menu riêng); cây nhóm cần Thêm/Sửa/Xóa (UserManagerDialog...) chờ đối chiếu app gốc. Chưa bấm tay.
