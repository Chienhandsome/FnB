# Brief: soát và sửa UI nhóm 6 (12/12/2026)

Base `584f9fe`. Chưa commit. Danh sách + trạng thái: `docs/work/soat-ui-nhom-6.md` (12 lỗi); ảnh `docs/work/soat-ui/n6-*.png`, `n6-*-sau.png`.

## Đã sửa
- NG1/NG2 `Dialogs/GroupEditDialog.cs`: lề trái 16px, ô Ảnh 170px, bỏ ":", ô Tên canh giữa hàng.
- ND1/ND2 `Dialogs/UserEditDialog.cs`: `ActiveControl = _user` (hết dải xanh ở ô Nhân viên), lề trái 16px.
- CK1 `Controls/ToolbarFit.FitLabel`: nhãn tổng co theo chữ, gắn 6 `*ListView` (nhập/xuất/chuyển kho, kiểm kê, tạm ứng, thu chi, công nợ).
- XD1/KP1/BQ1/TT1: bỏ ":" ở Xóa dữ liệu, Khôi phục CSDL ("Tệp sao lưu/khôi phục"), Đăng ký bản quyền, Thông tin phần mềm.

## Chờ quyết
TT2 (dòng Mã đăng ký hiện số ngày dùng thử), TV1 (tiêu đề nhóm ảnh màu hệ thống), GC1 (nút viết tắt ghi chú nhanh).

## Đã kiểm
Build đạt; Test-Rules ĐẠT; chụp 125% 8 màn sau sửa.

## Chưa kiểm
Bấm tay; bản cảm ứng (TouchDataWipeForm, TouchReLoginDialog) còn nhãn có ":"; selftest chưa chạy.
