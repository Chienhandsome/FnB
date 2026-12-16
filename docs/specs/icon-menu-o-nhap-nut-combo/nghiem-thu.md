# Nghiệm thu, kế hoạch, rủi ro

## Tiêu chí
Menu:
- [ ] Mọi mục và menu con của mọi menu chuột phải có icon; phím tắt, mũi tên, dấu chọn không bị đè (100% và 125%).
- [ ] Menu chính trên cùng không đổi.

Ô nhập:
- [ ] Mỗi lưới ở [`giao-dien.md`](giao-dien.md) §2: ô gõ được có khung textfield, ô chỉ đọc không có; gõ, Enter, Tab, mũi tên như cũ.
- [ ] Lưới chỉ xem (danh mục, báo cáo, danh sách phiếu) không xuất hiện khung nào.
- [ ] Hàng đang chọn và cả 5 bảng màu: chữ trong khung đọc được.
- [ ] Thêm nhanh bàn: 3 ô mỗi hàng là textfield; gõ 1, 12, B ở "Tầng 1" với độ dài 2 sinh B01…B12; lỗi và trùng báo như cũ.

Combobox:
- [ ] Bốn nút đúng thứ tự, màu, icon; không cắt chữ.
- [ ] Sửa đổi tên mục đang chọn: combo vẫn chọn mục đó, hiện tên mới, số liệu đang nhập không đổi.
- [ ] Sửa mờ khi chưa chọn hoặc không có quyền Sửa.
- [ ] Đủ 24 danh mục mở đúng hộp sửa với đúng bản ghi.

Chung:
- [ ] MSBuild cấu hình mặc định đạt; `tools/check/Test-Rules.ps1` đạt.

## Kế hoạch implement
Mỗi đợt một task giao agy, Claude kiểm theo `docs/workflow-agy.md`.
1. Icon menu: `ThemedContextMenu.cs`, `ContextMenuIcons.cs` (mới), PNG mới, `.csproj`.
2. Ô nhập: `GridInputStyle.cs` (phần vẽ tách file mới nếu quá 500 dòng), `QuickAddRoomDialog.cs`, selftest đang đọc `GridForTest`.
3. Nút Sửa: `LookupCatalogLink.cs` (thêm mở sửa, quyền sửa), `LookupFooterPopup.cs` (tách phần thanh chân vì đang 473 dòng), `LookupCombo.Footer.cs`, `CatalogLinks.Edit.cs` (mới), `ProductEditDialog.CatalogLink.cs`, `ProductGroupEditDialog.cs`; thêm một dòng dẫn link ở spec combo cũ.

Không có migration.

## Rủi ro
- `ReplaceItemsAndSelect` chỉ bắn sự kiện đổi lựa chọn khi mã đổi, nên sửa tên không làm hộp phiếu tính lại. Mặt trái: đổi giá, mức giảm, hệ số quy đổi của mục đang chọn trong hộp sửa thì hộp phiếu chưa tự lấy số mới (giống nút Tải hiện nay); đợt 3 không đổi hành vi này (tiền là lõi).
- Vẽ lại ô áp cho mọi lưới: lưới quên đặt `ReadOnly` sẽ lộ khung, cần sửa đúng lưới đó.
- Selftest đang đếm 3 nút thanh chân và đọc lưới Thêm nhanh phải sửa theo; chỉ chạy selftest khi Chiến đồng ý.
- Hộp sửa Khu vực/Bàn mở ngoài màn danh mục không có danh sách để Trước/Sau: kiểm khi làm đợt 3.
- App gốc không có nút Sửa nên không đối chiếu được.

## Câu hỏi mở
- Lưới nhiều hàng không đặt được ô nhập thật cho từng ô, nên **vẽ khung giống textfield** (riêng Thêm nhanh bàn dùng ô thật). Chiến duyệt cách này?
