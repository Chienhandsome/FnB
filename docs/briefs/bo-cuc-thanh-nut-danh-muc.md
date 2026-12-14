# Brief: Tách thanh nút danh mục vào pane phải (không lấn cây trái)

Base `67bec37` (cùng nhánh làm việc với G1). Chưa commit.

## Đã làm
- Thêm control dải tiêu đề [PaneHeaderStrip.cs](../../Kazuko_FnB/Kazuko_FnB.UI/Controls/PaneHeaderStrip.cs) (nền pha nhẹ màu chủ đạo, gạch nhấn chữ tiêu đề, đường ngăn đáy theo `ThemeTokens`, tự đổi theo bảng màu).
- Chỉnh bố cục dùng chung trong [CatalogView.StyleV8.cs](../../Kazuko_FnB/Kazuko_FnB.UI/CatalogView.StyleV8.cs), [CatalogView.cs](../../Kazuko_FnB/Kazuko_FnB.UI/CatalogView.cs) và [CatalogView.Barcode.cs](../../Kazuko_FnB/Kazuko_FnB.UI/CatalogView.Barcode.cs):
  - Đưa `_bar` (thanh nút + ô Lọc) và các thanh lọc phụ (`_prepaidFilterBar`, `_promoFilterBar`, `_rnFilterBar`, `_rpFilterBar`) vào hẳn trong `_gridCard` ở `_split.Panel2`, ngay dưới dải tiêu đề pane phải.
  - Pane trái (`_treeCard`) kéo thẳng lên đỉnh với dải tiêu đề riêng + giữ đúng **3 nút** (`+`, Sửa, Xóa) trong `_groupBar` cùng chiều cao `44px` (96 DPI) để đường ngăn ngang 2 pane khớp nhau. Thu bề rộng mặc định pane trái từ `300` về `250` (96 DPI).
  - Áp đồng bộ cho cả 8 màn danh mục có cây trái (Mặt hàng, Bàn/Khu vực, Khách hàng, NCC, Voucher, Thẻ trả trước, Mật khẩu wifi, Nhân viên) và gọn đẹp cho các danh mục lưới phẳng dùng chung `CatalogView`.
- Cải thiện [CatalogView.Fit.cs](../../Kazuko_FnB/Kazuko_FnB.UI/CatalogView.Fit.cs): ẩn nhãn `"Lọc"` và số dòng (`"6 dòng"`) trên thanh công cụ, tối ưu lề chữ nút theo đúng đệm thực của `FlatButton` để giữ đủ chữ các nút trên màn rộng; ở cửa sổ hẹp nút phụ co vuông gọn (kèm tooltip) và tự xuống hàng 2 cho ô tìm khi cực hẹp để không chồng đè.

## Kiểm
- MSBuild (Debug, cấu hình mặc định): ĐẠT (0 lỗi).
- `tools/check/Test-Rules.ps1`: ĐẠT (0 vi phạm, không làm dài thêm `CatalogView.cs`).
- Chụp và soát ảnh thực tế ở 125% DPI (`1300×720`) và `1917×815` (96 DPI): Mặt hàng (Cam Nắng & Xanh Biển), Khách hàng, Bàn/Khu vực, Thẻ trả trước, Kho hàng, Nhân viên — 2 pane tách rõ, 3 nút trái thẳng hàng với thanh nút phải, không đè `Lọc`.

## Chưa kiểm / còn lại
- Chưa chạy selftest (theo quy định không tự chạy).
- Có file ảnh đề xuất [de-xuat-bo-cuc-danh-muc.png](../../temp/de-xuat-bo-cuc-danh-muc.png) trong `temp/` theo yêu cầu.
