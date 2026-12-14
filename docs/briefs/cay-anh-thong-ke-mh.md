# Cây nhóm Thống kê mặt hàng bán hiện ảnh nhóm (13/12/2026)

Chiến báo: cây nhóm ở Thống kê mặt hàng bán chưa hiện icon nhóm (Danh mục đã có từ commit 056e309).

Đã làm (base b227e5a, CHƯA COMMIT):
- `ItemSalesGroupNode.ImageId`; `ItemSalesRepository.LoadProductGroups` đọc SIMAGEID khi bảng có cột.
- `ItemSalesView.TreeImages.cs` (mới): ImageList cho TreeView, nhóm có ảnh hiện ảnh 18px, nút khác ô trống. `ItemSalesView.cs` thêm 1 dòng gọi.
- Lỗi gặp khi làm: Dispose ảnh ngay sau ImageList.Images.Add làm cây trống (ImageList dùng ảnh gốc tới khi tạo handle) → đã bỏ Dispose.

Đã kiểm: build (thư mục tạm), Test-Rules ĐẠT (cảnh báo ItemSalesView.cs 1116 → 1117), chụp preview.itemsales: Đồ ăn, nước ép, Tra sua có ảnh.
Chưa kiểm: bấm tay, đổi theme. Các cây nhóm màn khác (Tồn kho...) chưa rà. Selftest không chạy.
