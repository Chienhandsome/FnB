# Brief: icon nút Làm mới + Thùng rác (15/12/2026)

- Spec: `docs/specs/nut-lam-moi-icon.md` (2ecacee, bổ sung §4 thùng rác 992a491). Code agy: `f522b14` (main).
- Chiến báo nút Làm mới ở Danh mục hóa đơn hủy (và nhiều màn) chưa có icon; icon thùng rác cần sửa, chọn "thống nhất mọi nút".
- Đã làm:
  - 17 màn còn thiếu gắn icon `refresh` cho nút Làm mới / Tải lại / Tải dữ liệu, cộng chỗ icon vào bề rộng, giữ Tag.
  - Icon mới `Assets/icons/empty_trash.png` (tím, vẽ từ flat-color-icons). Gắn cho nút "Thùng rác" ở 5 danh mục nhỏ (ĐVT, Tỉnh thành, Mục đích đặt, Loại phòng, Loại mặt hàng) và nút nhỏ trên cây ở Khách đặt hàng (thay glyph E777 trông như mũi tên làm mới).
  - `FlatButton.DrawIconAndText`: nút không chữ thì pad = 0 để icon nằm giữa.
  - Selftest mới `SelfTest.NutLamMoiIcon.cs`; cập nhật kỳ vọng 3 nút trong `SelfTest.NutChuanConLai1.cs`.
- Đã kiểm: build đạt, Test-Rules đạt (qua Publish), dựng ảnh Hóa đơn hủy, Khách đặt hàng, Tồn quỹ.
- Chưa kiểm: selftest (chưa chạy theo quy tắc); ảnh 5 danh mục nhỏ và các màn AppFood/KDS/Remote; 125% DPI.
- Ngoài phạm vi: nút "Tải lại TV", nút glyph trên `FilterTree`, màn cảm ứng, menu chuột phải, nút Thùng rác trên cây CatalogView (là nút cây, không phải nút bấm).

## Đợt 2 (15–16/12): Tải lại TV, màn cảm ứng, mục Thùng rác trên cây — `2df76bf`
- Spec §5 (25b2095). `TouchButton` thêm thuộc tính `Icon` (null = vẽ như cũ); icon `refresh` cho TẢI DỮ LIỆU (TouchReportForm), REFRESH (TouchStockForm), LÀM MỚI (TouchTablePickerDialog), "Tải lại TV". `FilterTree.ResolveNodeIconName`: "Thùng rác" → `empty_trash`.
- Kiểm phạm vi lượt agy bị chặn 124 file ngoài worktree, đều do Chiến build/gỡ/cài bộ cài 1.0.2 và mở app lúc agy chạy; Chiến duyệt đẩy.
- Đã kiểm: đọc diff, build đạt. Chưa kiểm: không có preview dựng ảnh cho màn cảm ứng/TV/cây danh mục; selftest `SelfTest.NutLamMoiIcon2.cs` chưa chạy.
