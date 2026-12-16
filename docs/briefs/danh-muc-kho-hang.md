# Brief: Danh mục kho hàng
- Spec: `docs/specs/danh-muc-kho-hang/` (Claude tự duyệt 27/11, câu hỏi đã chốt ở #20).
- **27/11 đã code, push `b4bb293`** (#40): màn CatalogView, hộp Thêm/Sửa/Xóa, trùng Tên, Cửa hàng bắt buộc, cờ âm kho chỉ lưu, xóa chặn khi còn tham chiếu (6 cột), lưu vết, xuất Excel, menu. Claude sửa 1 lỗi (cắt chuỗi lưu vết 255).
- **Chưa kiểm:** bấm thật, 125% DPI, quyền Thủ kho.
- **16/12 mở dạng hộp thoại** (Chiến báo app gốc là hộp thoại; Claude tự sửa, base `def0e0d`): menu mở `CatalogHostDialog` (`Dialogs/ScreenFactory.HostedDialogs.cs`), giữ nguyên `CatalogView`. Build + Test-Rules đạt. Chưa kiểm: bấm thật; các danh mục khác (cũng mở tab) có phải hộp thoại ở app gốc không.
- **16/12 làm lại như app gốc** (spec `giao-dien.md` Chiến duyệt, push `82a09a6`; code agy 1 vòng, push `c5df143`): `WarehouseCatalogView` (ảnh + tên, Giá trị mặc định, Thùng rác) mở từ menu và nút "Danh mục"; bỏ chế độ kho trong `CatalogView` và Xuất excel; dòng thư mục/phân cách (ITEMTYPE 1, 2) bị bỏ qua ở mọi chỗ chọn kho. Build + Test-Rules đạt, xem ảnh `--render-screen`.
- **16/12 Chiến thử hộp kho: ổn** (không nêu từng mục).
- **Còn chưa kiểm:** selftest (không chạy; ca kho đã viết lại), đổi bảng màu lúc chạy, 150% DPI, quyền chỉ Xem.
