# Brief: Icon cây thư mục (#12)

Yêu cầu: [yeu-cau-14-12-toi.md](../work/yeu-cau-14-12-toi.md) #12.

## Đã làm (Claude, chưa commit)
- Patch `D:\fnb-claude\patches\icon-cay-thu-muc.patch` (base `f124920`, 17 file, +245/−9).
- `Controls/TreeGroupImages.cs`: tách từ `ItemSalesView.TreeImages.cs` (ImageList, ô trống để thẳng hàng; cây không nhóm nào có ảnh giữ như cũ). Dùng ở Tồn kho, Công nợ (KH/NCC), Tích điểm, hộp chọn nhóm mặt hàng (Khuyến mãi).
- `Controls/FilterTree.Images.cs`: `SetItemImages` cho cây kho ở Phiếu nhập, Phiếu kho, Kiểm kho.
- Đọc thêm `SIMAGEID`: nhóm KH/NCC (Công nợ), nhóm KH (Tích điểm), nhóm mặt hàng (Tồn kho), kho (`LoadAllowedWarehousesIn`).
- Cây Danh mục và Thống kê mặt hàng bán đã có ảnh từ trước; không đụng.

## Kiểm
- Build đạt; Test-Rules ĐẠT. Ảnh trước/sau cây Tồn kho và cây kho Phiếu nhập trên bản chép CSDL.

## Còn lại / chưa kiểm
- Chưa chụp Công nợ, Tích điểm, hộp chọn nhóm KM.
