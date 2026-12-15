# Brief: G2 bố cục hộp Phiếu nhập kho

Patch `D:\fnb-claude\patches\g2-phieu-nhap-kho.patch`, base `f124920`. Chưa áp, chưa commit.

## Đã làm (bố cục theo mẫu `g2-mau-de-xuat.html` Chiến duyệt 14/12; không lấy màu, gradient, nút phẳng của mẫu)
- `PurchaseEditDialog.cs`: khối "Tổng tiền & Thanh toán" thành cột phải cao hết thân hộp (rộng tối thiểu 330px ở 96 DPI); khung trên bọc trong "Thông tin phiếu"; lưới mặt hàng và lưới chi tiết nằm bên trái, dưới khung trên.
- Hàng tổng tiền cao cố định (40px, Tổng cộng 54px), phần trống dồn xuống đáy; "Tổng cộng" chữ đậm 15, màu `Primary` (`PurchaseEditDialog.Helpers.cs`).
- Không đổi công thức, sự kiện, ô nào bật/tắt.

## Kiểm
- Build ĐẠT, Test-Rules ĐẠT (`PurchaseEditDialog.cs` 481 dòng). Ảnh trước/sau: scratchpad `anh/g2-truoc-sau.png`.
- Nút "Xóa dòng (F8)" đỏ đậm đúng chuẩn (trong ảnh chụp ngoài app phải gọi tô theme tay mới thấy, trong app tô lúc Load).

## Chưa kiểm
- Màn 1366×768 và 125% DPI (lưới trái hẹp hơn do cột phải cao hết); hộp Xem (chỉ đọc) và Sửa có dữ liệu; Phiếu nhập hàng khác dùng chung hộp này. Selftest không chạy.
