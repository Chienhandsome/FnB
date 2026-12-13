# Style V8: phần thêm (V8-7)

Quyết định ở [index.md](index.md). Phần hộp thoại, nút, ô nhập, lưới ở [giao-dien.md](giao-dien.md). Viền ô đang nhập và dòng tiêu đề phụ hộp đã ghi ở đó (§3, §4).

## 1. Chữ đậm hơn (V8-8)

- Thêm `Theme/AppFonts.cs`: `Body(size)` = Segoe UI Semibold, `Bold(size)` = Segoe UI Bold, `Light(size)` = Segoe UI thường (chỉ cho chữ phụ, chữ gợi ý).
- `BaseForm` đặt font mặc định `AppFonts.Body(10)`; control con không đặt font riêng thì ăn theo.
- 92 chỗ `new Font("Segoe UI", …)` trong `Kazuko_FnB.UI` (không tính `Diagnostics/`, `Printing/`, `Touch/`) đổi sang `AppFonts.*`, giữ nguyên cỡ chữ. Chữ trong mẫu in (FastReport) không đổi.
- Chữ to hơn thì rộng hơn khoảng 3–5%: màn nào bị cắt chữ thì sửa bố cục trong cùng đợt.

## 2. Khung bo góc kiểu thẻ

- Control mới `Controls/CardPanel.cs` (kế thừa `Panel`): nền `Surface`, bo góc 8px × DPI, viền 1px `Border`, cách khung bên cạnh 8px, nền ngoài là `Background`.
- Áp cho: khung cây nhóm, khung lưới (kèm thanh nút), khung tab chi tiết dưới lưới của `CatalogView`; các màn danh sách khác dùng cùng bố cục cây + lưới thì áp luôn trong đợt V3.
- Thanh chia (splitter) giữa các khung nằm trong khoảng hở 8px, vẫn kéo được.

## 3. Cây nhóm (`Controls/FilterTree.cs`)

- Nút đang chọn: viên `Primary` bo tròn hết chiều cao dòng, chữ `OnPrimary` đậm; rê chuột: viên pha `Primary` 15%.
- Icon 16px trước tên nút, từ `IconCatalog` có sẵn:
  - "Tất cả" → `globe.png`
  - "Chưa thiết lập" → `flash_on.png` (bộ hiện có không có bóng đèn; gần nhất)
  - Nút nhóm thường → không icon (giống ảnh mẫu)
  - "Thùng rác" (nếu màn có) → `delete_row.png`
- 3 nút nhỏ trên cây (Thêm nhóm, Sửa nhóm, Làm mới): ô vuông bo góc 26px, màu theo vai trò `RoleAdd` / `RoleEdit` / `Info`, icon trắng. Màn nào đang có nút nào thì giữ đúng nút đó, không thêm nút mới.

## 4. Dải tab trên (`Controls/DocumentTabs.cs`)

- Tab đang mở: nền `Surface`, chữ đậm, có icon 16px của màn (icon đang dùng trên thanh công cụ / menu cho màn đó); tab khác nền pha nhẹ.
- Tab "Truy cập nhanh": nền pha `Primary` 20%, icon nhà (dùng icon đang có của tab này, nếu chưa có thì `shop.png`).
- Nút "Ghim": nền `Surface`, viền `Border`, icon `link.png` (bộ hiện có không có ghim).
- Nút "Đóng tất cả": nền `Danger`, chữ trắng đậm, có dấu X. Giữ chữ "Đóng tất cả" (ảnh mẫu ghi "Tắt tất cả"; theo quyết định 12/12 dùng "Đóng").

## 5. Khung "Thông tin" dưới lưới

- Mỗi cặp hiện liền một dòng: `Khởi tạo: 15/04/2015 10:24`, nhãn chữ thường, giá trị Semibold.
- Hai cột như hiện tại (trái: Khởi tạo / Sửa đổi gần nhất; phải: Khởi tạo bởi / Sửa đổi bởi). Không đổi dữ liệu hiển thị.

## Không làm trong spec này

Thanh cuộn tự vẽ (mục 9): để sau, vì dễ lỗi cuộn bằng chuột và cảm ứng.
