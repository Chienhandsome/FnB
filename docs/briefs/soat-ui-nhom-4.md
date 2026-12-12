# Brief: soát và sửa UI nhóm 4 (12/12/2026)

Base `b8bf873`. Chưa commit. Danh sách + trạng thái: `docs/work/soat-ui-nhom-4.md` (17 lỗi); ảnh `docs/work/soat-ui/n4-*.png`, `n4-*-sau.png`.

## Đã sửa
- BK1 Khách đặt hàng: `BookingListView.Fit.cs` (mới) nén lề chữ (22 → 10px) rồi khoảng cách (5 → 2px) khi thanh nút hẹp; gọi ở `Resize` của thanh.
- BK2/BK3: cây `HideSelection = false`; tiêu đề "Phương thức đặt" `BringToFront` để nằm dưới ô lọc, trên cây.
- SM1 Quản lý bán hàng: `SalesManageView.NoBill.cs` (mới) nhãn phủ cả khung phải khi chưa có bill (`_workingBill == null`), gọi trong `ApplyModeAndControlStates`.
- G1/G2 Cấu hình: `ConfigDialog` cột nhãn theo nhãn dài nhất của trang (28%-50%), bỏ ":" cuối nhãn khi hiển thị (cả hàng ảnh).
- P1/P2: Đổi mật khẩu lề trái 16px, nhãn không ":"; Sao lưu "Sao lưu tới".
- L1 Tích điểm: cột Số phiếu lưới hóa đơn `Fill`.

## Không sửa / chờ quyết
SM3 (do cửa sổ chụp hẹp), SM2, G3, U1, U2, L2, QE1, SM4 (xem danh sách).

## Đã kiểm
Build đạt; Test-Rules ĐẠT; chụp 125% trên màn hình 5 màn sau sửa.

## Chưa kiểm
Bấm tay (chọn bill rồi bỏ chọn ở Quản lý bán hàng: nhãn phải ẩn/hiện đúng); các trang cấu hình khác (nhãn dài) sau khi đổi cột nhãn; 100%/150%.
