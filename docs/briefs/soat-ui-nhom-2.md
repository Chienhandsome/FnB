# Brief: soát và sửa UI nhóm 2 (12/12/2026)

Base `46590b2`. Chưa commit. Danh sách + trạng thái: `docs/work/soat-ui-nhom-2.md`; ảnh `docs/work/soat-ui/n2-*.png` (trước) và `n2-*-sau.png`.

## Đã sửa
- Sử dụng dịch vụ (`ServiceOrderView.Layout.cs`): 2 ô đầu phiếu thành cột Percent; khung hẹp không còn nút "Bắt đầu" đè nhãn "Ngày".
- Phiếu nhập kho (`PurchaseEditDialog.cs`): thêm hàng đệm Percent cuối bảng đầu phiếu, "Ghi chú" lên sát "Nhân viên nhập".
- Phiếu nhập kho (`PurchaseEditDialog.Lines.cs`): ô Tìm/ĐVT chia 60/40 phần còn lại; khung trái = max(500, 46% bề ngang).
- Phiếu thu/chi (`DynamicForm.cs`, chỉ `PhieuThuDialog` dùng): nhãn cùng cột thẳng mép trái; bỏ dấu ":" cuối nhãn.

## Không sửa / chờ quyết
S3 là dữ liệu thử. S2, E4, T2 chờ sếp/Chiến. T1 cần bố cục riêng. S8, P1, P2 phải xem app gốc. Hộp Thanh toán chưa soát.

## Đã kiểm
Build đạt; Test-Rules ĐẠT (cảnh báo `DynamicForm.cs` 525 -> 530); chụp 125% trên màn hình 4 màn sau sửa.

## Chưa kiểm
Bấm tay; khung Sử dụng dịch vụ rộng 1920 (ô đầu phiếu giãn rộng); phiếu nhập khi kéo thanh chia; 100%/150%.
