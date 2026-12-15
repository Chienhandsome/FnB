# Brief: Nút theo chuẩn ở các màn còn lại (việc 55)

Spec `docs/specs/nut-chuan-man-con-lai.md` (Claude tự duyệt §10.1 loại nhẹ, commit `e3df9bc`). Làm qua agy `gemini-4-neon-high`, không chạy selftest.

## Đã làm
- Nhóm 1 `nut-chuan-man-con-lai-1` (main `5fe9a40`, issue #135): 5 danh mục nhỏ (ĐVT, Tỉnh thành, Mục đích đặt bàn, Loại phòng, Loại mặt hàng), Khách hàng thân thiết, Bảng lương, Công nợ ban đầu, Báo cáo tự động, Báo cáo SQL, In mã vạch, Kiểm soát order, Nhật ký: Thêm xanh lá, Sửa xanh dương, Xóa đỏ, Excel xanh rêu, In tím, icon; Làm mới/Tải lại thêm icon. fix(claude): nhãn tổng ở Khách hàng thân thiết co giãn để không che nút Làm mới ở 125% DPI.
- Nhóm 2 `nut-chuan-man-con-lai-2` (main `44f365e`, issue #136): thanh nút dòng chi tiết trong hộp Đặt bàn, Báo giá, Nhập kho, Xuất khác/Chuyển kho, Kiểm kê, Khu vực. Sửa chung `ThemeApplier.Apply`: chụp danh sách con trước khi duyệt (trước đó control đứng sau lưới có thanh cuộn mảnh bị bỏ sót khi tô theme).
- Cột nút dọc: chỉ Sử dụng dịch vụ và Quản lý bán hàng có, cả hai đã theo chuẩn (việc 81); không màn desktop nào khác cần đổi.

## Chưa kiểm
- Selftest `SelfTest.NutChuanConLai1/2.cs` chưa chạy. Ảnh dựng mới xem: Khách hàng thân thiết, Công nợ ban đầu, Báo giá, Phiếu nhập kho, Quản lý nhập kho.
- Sửa `ThemeApplier` đụng mọi màn: màn nào trước đây vô tình không được tô nay sẽ được tô; cần mở thử vài màn có lưới.
- Có từ trước: Quản lý nhập kho (và có thể các danh sách phiếu kho khác) ở 125% DPI bị nhãn tổng che nút cuối; ô Tìm ở Phiếu nhập kho hẹp.
