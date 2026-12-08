# Brief: Sử dụng dịch vụ, menu chuột phải cột chọn món

- Base `7f32363`. Chưa commit. Chiến yêu cầu 08/12 ("làm menu chuột phải cho cột chọn món"), đối chiếu ảnh menu app gốc.
- Cây nhóm: Thêm mới, Thêm con, Chỉnh sửa, Đổi tên (F2, sửa nhãn ngay trên cây), Xóa · Refresh, Mở rộng, Thu gọn.
- Lưới mặt hàng: Thêm mới, Chỉnh sửa, Xóa · Refresh, Sao chép ô, Sao chép dòng · Tự động dãn cột, Cột hiển thị · Xuất dữ liệu Excel, In danh sách.
- Dùng lại `ProductEditDialog`, `ProductGroupEditDialog`, `ProductGroupPickerDialog`, `ProductRepository.DeleteProduct`, `ProductGroupRepository.Delete/Save` như Danh mục mặt hàng; quyền theo chức năng "Danh mục mặt hàng" (Thêm/Sửa/Xóa). Lưu xong làm mới cột chọn món, giữ nhóm đang chọn.
- Khác gốc: một mục "Xóa" (xóa hẳn) thay "Chuyển vào thùng rác" + "Xóa khỏi hệ thống", vì Chiến chốt 21/11 mặt hàng không có thùng rác. Bỏ các mục Danh mục mặt hàng cũng chưa hỗ trợ: Sắp xếp theo, Sao chép (cây), Thùng rác, Biểu tượng, Thuộc tính.
- Thiếu quyền xem giá: "Cột hiển thị" không có cột Giá bán.
- Code: `ServiceOrderView.PickerMenu.cs` (mới), `MenuPickerView.cs` (lộ cây/lưới, `SelectedGroupId`, `SelectGroup`).
- Đã kiểm: build, Test-Rules, dựng màn ngoài màn hình và đọc danh sách mục menu.
- Chưa kiểm: bấm thật từng mục (thêm/sửa/xóa/đổi tên), tài khoản thiếu quyền, selftest (chưa chạy).
