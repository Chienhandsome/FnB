# Bố cục dialog Mặt hàng (tab thông tin)

## Đã làm (07/12/2026)
- Lỗi: tọa độ chép từ app gốc, font/control bản mới to hơn nên nhãn cột phải đè ô nhập, nút ảnh đè ô tên, nhãn và radio bị cắt chữ.
- Dàn lại cột trong `Dialogs/ProductEditDialog.InfoLayout.cs` (mới, tách khỏi `ProductEditDialog.cs`); thêm vào `.csproj`.
- Dialog rộng hơn: `ContentWidth96` 636 → 760, chiều rộng khởi tạo 652 → 776. Chiều cao giữ nguyên.
- Lệch có chủ đích so với bảng 1.2 của spec (kích thước theo app gốc).

## Chưa kiểm
- Build khi commit: 0 lỗi (MSBuild); `Test-Rules.ps1` ĐẠT.
- Chưa xem giao diện thật ở 100% / 125% / 150% DPI; tab Định lượng và tab Khác theo chiều rộng mới.
- Chưa chạy selftest.

## 12/12/2026: sửa theo ảnh sếp (base `305deff`, chưa commit)
- Lỗi thấy khi chụp trên màn hình thật ở 125% (giống ảnh sếp): hai nhãn "Giá 2" (seed `DienGiaiGia3` = "Giá 2" của app gốc), hàng cách 26px nên ô bo góc gần chạm nhau, nhãn thấp hơn chữ trong ô.
- `ProductEditDialog.InfoLayout.cs`: xếp theo hàng `RowY(i)` cách 30px; nhãn căn giữa theo chiều cao thật của ô (`AlignInfoLabels`, chạy lại khi tab bố trí); Loại mặt hàng 2 cột x 2 hàng cho vừa chiều cao cố định.
- `SystemConfig.DienGiaiGia3`: đúng chữ seed sai "Giá 2" thì hiện "Giá 3" (áp cả cột lưới danh mục và chọn giá ở bán hàng); tên người dùng tự đặt thì giữ.
- Thêm `preview.mathang` vào `ScreenFactory` và biến `KAZUKO_RENDER_ONSCREEN=1` cho `--render-screen` (chụp trên màn hình thật; `DrawToBitmap` không vẽ viền bo góc vì viền vẽ ở vùng khung).
- Đã kiểm: build đạt, Test-Rules ĐẠT, apply --check đạt (riêng và cùng 2 patch kia); ảnh chụp 125% trước/sau.
- Chưa kiểm: 100% và 150% (máy dev cố định 125%); mặt hàng có dữ liệu, tài khoản không có quyền xem giá nhập; tab Định lượng, Khác.
