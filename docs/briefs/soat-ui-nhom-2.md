# Brief: soát và sửa UI nhóm 2 (12/12/2026)

Base `46590b2`. Chưa commit. Danh sách + trạng thái: `docs/work/soat-ui-nhom-2.md`; ảnh `docs/work/soat-ui/n2-*.png` (trước) và `n2-*-sau.png`.

## Đã sửa
- Sử dụng dịch vụ (`ServiceOrderView.Layout.cs`): 2 ô đầu phiếu thành cột Percent; khung hẹp không còn nút "Bắt đầu" đè nhãn "Ngày".
- Phiếu nhập kho (`PurchaseEditDialog.cs`): thêm hàng đệm Percent cuối bảng đầu phiếu, "Ghi chú" lên sát "Nhân viên nhập".
- Phiếu nhập kho (`PurchaseEditDialog.Lines.cs`): ô Tìm/ĐVT chia 60/40 phần còn lại; khung trái = max(500, 46% bề ngang).
- Phiếu thu/chi (`DynamicForm.cs`, chỉ `PhieuThuDialog` dùng): nhãn cùng cột thẳng mép trái; bỏ dấu ":" cuối nhãn.

## Hộp Thanh toán (đợt 2, base `6c9eb10`)
- `Dialogs/PaymentDialog.Preview.cs` + `preview.payment`: hộp với bill mẫu 125.000đ (không có trong CSDL) để chụp.
- `Controls/NumberBox.cs`: lề chữ 4px mỗi bên bằng EM_SETMARGINS, đặt lại mỗi lần xếp (áp mọi ô số, không đổi kích thước).
- `PaymentDialog.cs`: nhãn bỏ ":", "Phải thanh toán" chữ thường đậm, tiêu đề phụ không lặp "Bàn".
- H3 không sửa (đúng spec nhập số). H2, H6 chờ chốt cách làm nổi bật.
- Chưa kiểm: hộp ở chế độ thanh toán chung, sửa hóa đơn đã trả; ô số ở các màn khác sau khi thêm lề (đã xem phiếu nhập, Mặt hàng).

## Không sửa / chờ quyết
S3 là dữ liệu thử. S2, E4, T2 chờ sếp/Chiến. T1 cần bố cục riêng. S8, P1, P2 phải xem app gốc. Hộp Thanh toán chưa soát.

## Đã kiểm
Build đạt; Test-Rules ĐẠT (cảnh báo `DynamicForm.cs` 525 -> 530); chụp 125% trên màn hình 4 màn sau sửa.

## Chưa kiểm
Bấm tay; khung Sử dụng dịch vụ rộng 1920 (ô đầu phiếu giãn rộng); phiếu nhập khi kéo thanh chia; 100%/150%.
