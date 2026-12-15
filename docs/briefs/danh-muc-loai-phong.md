# Brief: Danh mục loại phòng (DLOAIPHONG)

Spec: [danh-muc-loai-phong/](../specs/danh-muc-loai-phong/index.md) (ĐÃ DUYỆT 14/12, Q1 chặn xóa khi còn dùng, Q2 quyền Danh mục bàn khu vực).

## Lịch sử
- 26/11: viết spec rồi đánh dấu TẠM BỎ: mã dùng chung `No1System_OnCustomSeeMenu` chỉ hiện menu này ở bản HOTEL.
- 14/12: Chiến mở lại, chốt Q1 (chặn xóa khi còn tham chiếu), Q2 (quyền Danh mục bàn khu vực). Spec đã duyệt.
- 14/12 tối: Claude làm patch (bên dưới).

## Đã làm (Claude, chưa commit)
- Patch `D:\fnb-claude\patches\danh-muc-loai-phong.patch` (base `f124920`, 21 file, +936/−5).
- Patch nối tiếp `danh-muc-loai-phong.sau-muc-dich.patch`: dùng khi đã áp `muc-dich-dat-danh-muc.patch` trước (hai patch cùng thêm dòng kề nhau ở `CatalogLinks.cs` và `Kazuko_FnB.Data.csproj`).
- `RoomTypeRepository`: đọc, thêm, sửa, xóa cứng; tên bắt buộc, không trùng theo collation cột; chặn xóa, báo số bàn và số phiếu sửa chữa đang dùng; `SORTORDER` ghi số nguyên (lịch Theo dõi đặt phòng ép kiểu cột này sang INTEGER, ghi chữ sẽ làm lịch lỗi).
- `RoomTypeCatalogView`: hộp "Danh mục" của ô chọn (15/12 bỏ khỏi menu HOẠT ĐỘNG theo Chiến, như app gốc). Nút Thêm/Sửa/Xóa/Làm mới, ô tìm F3, nhấp đôi để sửa, cột Tên, Màu chữ, Màu nền (ô màu thật), Ghi chú. Nút theo quyền "Danh mục bàn khu vực"; chỉ có quyền Xem thì Sửa thành Xem.
- `RoomTypeEditDialog`: Tên + Ảnh cùng hàng, Màu chữ, Màu nền, Hiển thị (xem trước), Ghi chú. Thêm mới: nền trắng, chữ đen.
- Gắn Thêm/Tải/Danh mục cho ô loại phòng ở Theo dõi đặt phòng, hộp sửa bàn, báo sửa chữa.
- Menu: bỏ "Danh mục loại phòng" khỏi danh sách ẩn; route trong `ScreenFactory.RoomType.cs`. Ghi `docs/khac-app-goc.md`.
- `Controls/DataColor.cs`: đổi số ARGB lưu trong dữ liệu thành màu (Test-Rules cấm `Color.FromArgb` ngoài Theme/Controls).

## Kiểm
- Build MSBuild đạt; Test-Rules `-Root wt3` ĐẠT (1 cảnh báo: `BookingCalendarView.cs` 1283 → 1284 dòng, thêm 1 dòng gọi gắn link). Bản ghép với patch Mục đích đặt cũng build + Test-Rules đạt.
- Trên bản chép CSDL: thêm "  VIP  " → lưu "VIP", chữ đen nền trắng, STATUS 30, SORTORDER 1; "vip" bị chặn trùng; tên trống bị chặn; sửa chính nó không báo trùng; màu lưu và đọc lại khớp; lịch đặt phòng đọc đủ 2 loại và đúng màu; xóa loại không dùng được; xóa loại đang gắn 2 bàn bị chặn ("đang được dùng ở 2 bàn").
- Hộp sửa: gõ tên thì ô xem trước đổi chữ; đổi màu nền/màu chữ thì ô xem trước đổi đúng màu (kiểm màu thật của control).
- Ảnh: tab (Cam Nắng, Cà Phê), hộp thêm mới, hộp sửa.

## Còn lại / chưa kiểm
- Chưa bấm tay popup Thêm/Tải/Danh mục ở ba ô chọn; chưa kiểm phiếu sửa chữa (`TSUACHUA`) chặn xóa bằng dữ liệu thật.
- Chưa kiểm 1366×768 trong app thật và người dùng không có quyền.
- Ô bắt buộc theo chuẩn chung: nền vàng thay dấu "*".
