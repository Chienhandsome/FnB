# Brief: Danh mục hộp thoại (cùng giao diện Kho hàng)
- Spec: `docs/specs/danh-muc-hop-thoai/index.md` (Chiến duyệt 16/12, 4 đợt).
- **Đợt 1 xong, push `ffc9523`** (agy 1 vòng): Lý do thu chi, Tài khoản ngân hàng, Ca làm việc mở hộp gọn từ menu và nút "Danh mục"; khung chung `SimpleCatalogView` (Kho hàng chuyển sang dùng). Gỡ 3 chế độ này khỏi `CatalogView` (mất Xuất excel, cột Hệ thống/Loại/giờ ca: xem trong hộp Sửa).
- Dòng thư mục/phân cách (ITEMTYPE 1, 2) của 3 bảng bị bỏ qua ở ô chọn. Claude sửa: bỏ 2 ô lọc báo cáo agy thêm ngoài yêu cầu, trả lại bộ lọc ca ở tính lương, thêm `using`, xóa 4 file cũ.
- Build + Test-Rules đạt, xem ảnh `--render-screen` 3 hộp.
- **Chưa kiểm:** selftest (không chạy; ca đã viết lại), bấm thật, đổi bảng màu lúc chạy, 150% DPI, quyền chỉ Xem.
- **Còn:** đợt 2 (Nhân viên, Cửa hàng), đợt 3 (ĐVT, Loại mặt hàng, Tỉnh thành, Loại phòng, Mục đích đặt, Phương thức đặt), đợt 4 (Khu vực, các nhóm).
