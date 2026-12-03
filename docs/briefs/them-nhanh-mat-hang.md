# Brief: Thêm nhanh mặt hàng từ Excel (nhap-excel.md đợt 2, 03/12/2026)

- Commit `851f2c8` (agy neon-high 3 vòng, hội thoại `6fcaf307`). Base `99f43c7`.
- "Thêm excel" / "Thêm nhanh (excel)" ở Danh mục mặt hàng: xuất mẫu, ghép cột, xem trước, thuộc tính chung, xóa dòng lỗi, ghi một giao dịch. Selftest 1719/1 -> 1734/0.
- Đã sửa trước push: agy đổi luật so trùng tên (bỏ dấu) ở cả hộp mặt hàng/nhóm hiện có, một phần do prompt của Claude ghi "theo collation". Nay giữ luật cũ: không phân biệt hoa thường, CÓ dấu.
- **Chiến cần xem:** tên khác dấu được coi là hai mặt hàng/nhóm khác nhau; loại có định lượng nhập được mà không có dòng định lượng; nhóm/đơn vị để trống vẫn lưu; trùng trong file có câu báo riêng; cột Trạng thái trên lưới bị cắt chữ (rê chuột mới đủ).
- Chưa kiểm: bấm tay với hộp chọn file thật; 125/150% DPI; file lớn hàng trăm dòng.
