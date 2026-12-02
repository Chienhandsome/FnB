# Brief: Menu Báo cáo B6 (28 báo cáo kho tự sinh)

- Spec: [`docs/specs/bao-cao/b6-kho-tu-sinh.md`](../specs/bao-cao/b6-kho-tu-sinh.md).
- **Đã push `ccc0006` lên main** (agy 1 vòng 1138 s; Claude tự sửa 1 ca selftest).
- Làm: bổ sung máy tự sinh cho cấu hình kho dạng cũ (suy cha từ dòng khóa ngoại phía trên khi không có PARENTID, dòng COLID rỗng là bảng gốc, cột trùng DATAFIELD ánh xạ theo thứ tự, nhóm lưới theo phần ngày, ô lọc chữ); nối 28 mục lá nhập, xuất khác, chuyển kho, kiểm kê, xuất bán. D1–D3 như B5; D4 (Chiến chốt 02/12) ẩn cột tiền với người không có quyền "Xem giá nhập" ở nhập, xuất khác, chuyển kho, xuất bán.
- Kiểm: build 0 lỗi; selftest 1666/0 → 1675/0 (9 ca B6); ca B5 vẫn đạt.
- Giữ y hệt app gốc: "Danh sách phiếu chuyển kho theo NV nhập" (e6af21c3) có mẫu chép từ "theo NV xuất" nên nhóm theo NV xuất (ca B6-2 do Claude sửa kỳ vọng); 3 báo cáo tổng hợp mặt hàng nhập cộng dồn đơn giá (`SUM(DONGIA)`). Chiến muốn sửa thì làm riêng.
- Còn: chưa đối chiếu số với app gốc bằng giao diện; ca Payroll UI vẫn bật hộp thoại chặn selftest.