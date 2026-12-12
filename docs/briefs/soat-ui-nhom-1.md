# Brief: soát và sửa UI nhóm 1 (12/12/2026)

Base `f0fc630`. Chưa commit. Danh sách lỗi + trạng thái: `docs/work/soat-ui-nhom-1.md`, ảnh trước/sau `docs/work/soat-ui/`.

## Đã sửa
- Đăng nhập (`LoginForm.cs`): tiêu đề thẻ không lặp "Đăng nhập" ("Chào mừng bạn" / "Thiết lập dữ liệu"); nút ngay dưới ô tích, dòng lỗi dưới nút; thẻ 528 → 504.
- Danh mục (`CatalogView.Fit.cs` mới, `CatalogView.cs`): thanh nút nén dần khi hẹp, không tràn mép phải (áp mọi danh mục có thanh nút); cột "Loại mặt hàng" nới theo nội dung sau khi nạp (`DataBindingComplete`).
- `Program.cs`: `--render-login`, `--render-main`, `--render-screen` dùng chung `SaveSnapshot`, cả ba chụp trên màn hình được với `KAZUKO_RENDER_ONSCREEN=1`.

## Không sửa / chờ quyết
- M4 thẻ số liệu "—": đúng spec C8; đề xuất chữ "Chưa gắn cửa hàng", chờ Chiến.
- M5: không phải lỗi. C2 (kiểu ô nhập): làm riêng. C1, M1-M2, L1: đưa vào buổi gặp sếp.

## Đã kiểm
Build đạt; Test-Rules ĐẠT (cảnh báo `LoginForm.cs` 831 → 837); chụp 125% trên màn hình: thẻ đăng nhập 2 tab, danh mục mặt hàng cửa sổ 1300 px.

## Chưa kiểm
Hiện dòng lỗi đăng nhập (sai mật khẩu); tab CSDL chế độ máy chủ; thanh nút ở danh mục khác (khách hàng, bàn) và ở 100%/150%; kéo hẹp cửa sổ thật.
