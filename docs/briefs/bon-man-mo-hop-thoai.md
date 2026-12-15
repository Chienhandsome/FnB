# Brief: 4 danh mục mở dạng hộp thoại (#6)

Yêu cầu: [yeu-cau-14-12-toi.md](../work/yeu-cau-14-12-toi.md) mục "Đã duyệt thêm" #6.

## Đã làm (Claude, chưa commit)
- Patch `D:\fnb-claude\patches\bon-man-mo-hop-thoai.patch` (base `f124920`, 4 file, +55).
- `ScreenFactory.HostedDialogs.cs`: Tồn quỹ, Tồn kho ban đầu, Công nợ KH ban đầu, Công nợ NCC ban đầu mở bằng `CatalogHostDialog.ShowForControl` (giữ màn có sẵn), gọi trong `TryOpen` trước khi tạo tab. `CreateView` giữ nguyên.
- `CatalogHostDialog.OnFormClosing`: màn có `IConfirmCloseView` thì hỏi trước khi đóng bằng nút X.

## Kiểm
- Build đạt; Test-Rules `-Root wt3` ĐẠT. Ảnh hộp Tồn quỹ, Tồn kho ban đầu, Công nợ KH ban đầu.

## Còn lại / chưa kiểm
- Chưa bấm menu thật; chưa kiểm hỏi đóng khi còn dòng chưa lưu.
