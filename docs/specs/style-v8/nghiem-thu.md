# Style V8: nghiệm thu, kế hoạch, rủi ro

Chi tiết từng phần ở [giao-dien.md](giao-dien.md).

## Đợt làm (control chung trước, mỗi đợt 1 patch)

| Đợt | Việc | File chính |
|---|---|---|
| **V1 Token + nút + chữ** | Token mới §1; `FlatButton.Icon`; tag vai trò §2; `AppFonts` và đổi 92 chỗ font ([giao-dien-them.md](giao-dien-them.md) §1) | `Theme/ThemeTokens.cs`, `Theme/BuiltInThemes.cs`, `Theme/AppFonts.cs` (mới), `Controls/FlatButton.cs`, `ThemeApplier.cs`, `BaseForm.cs`, các file có font |
| **V2 Khung hộp thoại** | §3: thanh tiêu đề tự vẽ, tách phím tắt xuống chân, icon nút chân, nút Đóng xám | `Dialogs/ThemedDialog.cs`, `Dialogs/ThemedDialog.Chrome.cs` (mới, giữ mỗi file < 500 dòng) |
| **V3 Danh mục + lưới** | §5: thanh nút màu có icon, ô Lọc, đầu cột lưới, STT 2 chữ số; khung thẻ, cây nhóm, khung "Thông tin" ([giao-dien-them.md](giao-dien-them.md) §2, §3, §5) | `CatalogView.cs`, `CatalogView.*.Menus.cs`, `ThemeApplier.cs`, `Controls/CardPanel.cs` (mới), `Controls/FilterTree.cs` |
| **V4 Ô nhập** | §4: `Required`, ô khóa, gợi ý; áp theo lô ~10 hộp/lô, bắt đầu từ Phiếu thu/chi | `Controls/InputBox.cs`, `NumberBox.cs`, `DateBox.cs`, các hộp |
| **V5 Màn chính** | Dải tab trên ([giao-dien-them.md](giao-dien-them.md) §4); §6: chụp, so, trình danh sách lệch, sửa sau khi Chiến duyệt | `Controls/DocumentTabs.cs`, `MainForm*.cs`, `Controls/AppBar.cs`, `IconToolbar.cs` |

## Tiêu chí nghiệm thu

- **V1:** đổi bảng màu thì nút vai trò đổi màu theo; mọi cặp nền nút/chữ trắng đạt AA; nút không gắn icon vẽ giống hệt trước; không còn `new Font("Segoe UI"` trong phạm vi §1 của giao-dien-them; 5 màn mẫu (Tồn kho, Sử dụng dịch vụ, Quản lý bán hàng, Phiếu xuất kho, Cấu hình) không cắt chữ.
- **V2:** mở Phiếu thu, Phiếu chi, Mặt hàng, Khách hàng: chỉ còn 1 tiêu đề (thanh tự vẽ); kéo thanh di chuyển được hộp; X, ESC, Alt+F4 đều đóng; thân hộp nền trắng; dòng tiêu đề phụ to đậm, có icon khi xác định được nhóm; dòng phím tắt hiện ở chân và không còn trong mô tả; nút Lưu có icon, Đóng nền xám; ở 125% và 150% DPI không cắt chữ.
- **V3:** Danh mục khách hàng, mặt hàng, nhà cung cấp: thanh nút đúng màu/icon theo bảng §5; phím ghi trong chữ chạy đúng; đầu cột lưới nền `Primary` chữ trắng đậm ở mọi lưới đã mở thử; STT hiện 01, 02…; ô Lọc lọc như ô tìm cũ; 3 khung bo góc có khoảng hở, splitter vẫn kéo được; nút cây đang chọn là viên cam bo tròn; "Thông tin" hiện "Nhãn: giá trị".
- **V4:** ô bắt buộc tô `RequiredFill`, nhãn không còn `*`; ô khóa cùng một kiểu xám; ô đang nhập viền cam 2px; Lưu khi bỏ trống ô bắt buộc vẫn báo lỗi như cũ (không đổi kiểm tra).
- **V5:** tab đang mở có icon, nền trắng; "Đóng tất cả" nền đỏ, vẫn không đóng tab ghim và tab Truy cập nhanh.
- **Mọi đợt:** build đạt (MSBuild cấu hình mặc định); `tools/check/Test-Rules.ps1` ĐẠT; chụp trước/sau Phiếu thu và Danh mục khách hàng ở 2 bảng "Cam Nắng" và "Xanh Biển". Selftest chỉ chạy khi Chiến đồng ý.

## Rủi ro

- **Hộp không viền (V2):** mất bóng/viền hệ thống, Alt+Tab và chuyển màn khác có thể khác; hộp con mở từ hộp con phải vẫn căn giữa hộp cha. Kiểm kỹ 2–3 hộp lồng nhau (Mặt hàng → Nhóm).
- **Tách phím tắt tự động:** mô tả viết không theo mẫu "(…)" thì không tách được, phím tắt vẫn nằm ở mô tả. Đợt V2 liệt kê các hộp không tách được để sửa tay.
- **Đầu cột lưới đổi cả app:** lưới bán hàng, báo cáo cũng đổi theo; nếu Chiến muốn chỉ đổi ở danh mục thì gắn cờ riêng.
- **Chữ nút dài hơn** ("Chỉnh sửa (F4)") làm thanh nút ở màn hẹp bị tràn; dùng `ToolbarFit` đang có để co.

## Câu hỏi đã chốt (13/12/2026)

1. V8-1…V8-4: duyệt theo đề xuất.
2. Đầu cột lưới cam: áp **cả app**.
3. Ô bắt buộc tô vàng, bỏ dấu `*` ở nhãn: có.
4. Chữ đậm: Segoe UI Semibold, không nhúng font.

## Rủi ro thêm (V8-7)

- Đổi font cả app là thay đổi rộng nhất: chữ rộng hơn, nhiều màn có thể cắt chữ. Vì vậy làm ngay đợt V1 để các đợt sau đo bố cục trên font mới.
- Icon "Chưa thiết lập" và "Ghim" không có đúng hình trong bộ hiện tại, dùng icon gần nhất (V8-6 không thêm icon).
