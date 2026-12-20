# Brief: thanh chân 4 nút cho ô lọc và combo thường (combo-loc-danh-muc)

Spec: `docs/specs/combo-loc-chan-them-tai-danh-muc/index.md` (ĐÃ DUYỆT 20/12/2026).

## Đã làm
- `073e76e` (Claude): 3 ô lọc `LookupCombo` (Khách hàng ở Đặt phòng và Báo giá, Nhà cung cấp ở Nhập kho) + `CatalogLinks.ForFilter`.
- `83f5e8d` (agy, 1 vòng, model `gemini-4-neon-high`): 23 ô `ComboBox` đổi sang `LookupCombo` và gắn `CatalogLink`: Cửa hàng 10, Kho 5, Nhân viên 7, Khu vực 1.
- Sửa file dùng chung `Controls/LookupCombo.Footer.cs`: khi Tải mà mục đang chọn không còn thì chọn lại mục "Tất cả"; combo anh em cùng `CatalogKey` nạp bằng hàm nạp riêng của mình.
- Selftest mới `SelfTest.ComboFilter.cs`, `.Part2.cs` (5 ca). Các ca cũ chỉ đổi kiểu ép `StoreRecord`/`Choice` sang `LookupItem`.
- Build 0 lỗi; selftest 2540 → 2545 đạt, 1 lỗi có sẵn ở mốc, không lỗi mới.

## Chưa kiểm
- Chưa bấm thử trong app (nhất là AppFood, TvDeviceEditDialog, UserEditDialog, TouchUserEditForm; màn cảm ứng).
- agy bản 1.6.1 (mốc cũ ghi 1.5.17): quyền chặn vẫn đạt kiểm phạm vi, nhưng chưa thử lại các ca chặn quyền như `kinh-nghiem.md` §4.

## Không làm
Người dùng, Nhóm người dùng, ô Đơn vị ở dòng thêm hàng, ô cố định, ô sinh động, cột combo trong lưới: xem spec.
