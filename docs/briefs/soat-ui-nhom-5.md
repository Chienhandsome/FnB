# Brief: soát và sửa UI nhóm 5 (12/12/2026)

Base `2b681a6`. Chưa commit. Danh sách + trạng thái: `docs/work/soat-ui-nhom-5.md` (13 lỗi); ảnh `docs/work/soat-ui/n5-*.png`, `n5-*-sau.png`.

## Đã sửa
- CB1/CB2 `CancelledBillView.cs`: nút "Làm mới"; dải lưu ý nền pha Primary.
- IS1/IS2 `ItemSalesView.cs`: nhãn "Lọc" + ô gộp `FlowLayoutPanel`; mục đầu "Tất cả cửa hàng" (sửa assert `SelfTest.cs` dòng 4051).
- OS1/OS2 `OpeningStockView*.cs`, `OpeningDebtView.cs`: nhãn không ":", chữ chân màn không lặp "Tổng giá trị".
- SE1 `Controls/ToolbarFit.cs` (mới): nén lề chữ/khoảng cách nút khi thanh hẹp; gắn cho 8 `*ListView` (thay `BookingListView.Fit.cs` của nhóm 4, đã xóa).
- SE2 `Controls/FilterTree.Arrange`: tiêu đề cây nằm giữa ô lọc và cây (4 màn dùng).
- AL1 `ActivityLogView.Filters.cs`: nút chế độ không chọn nền nhạt.

## Không sửa / chờ quyết
CB3 (theo spec), IS3, ID1, SE3, báo cáo FastReport; mục "Refresh" trong menu chuột phải (~30 chỗ, cần xem gốc).

## Đã kiểm
Build đạt; Test-Rules ĐẠT; chụp 125% trên màn hình 7 màn sau sửa.

## Chưa kiểm
Bấm tay; 4 màn danh sách còn lại có ToolbarFit (tạm ứng, thu chi, công nợ, kiểm kê) chưa chụp lại; selftest chưa chạy (đã sửa 1 assert).
