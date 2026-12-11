# Nút bánh răng cho Đang mở, Thống kê, Tìm món

- Trạng thái: **ĐÃ DUYỆT** (Chiến, 11/12/2026; tab "Mặt hàng" giữ bảng)
- Nối tiếp [banh-rang.md](banh-rang.md): hộp "Thiết lập cột hiển thị", cách vẽ ô và cách lưu giữ nguyên như file đó
  (§2, §3, §4). File này chỉ thêm lưới.
- Nguồn: ảnh bản gốc hộp Đang mở và màn Thống kê (có bánh răng); `ts_layout.xml` (ba màn đều dùng `TSDataView`).

## 1. Lưới thêm

| Lưới | Khóa lưu | Dòng × cột mặc định | Cột (trái / phải) |
|---|---|---|---|
| Đang mở | `touch.openBills` | 5 × 2 | trái: Bàn; phải: Tổng tiền |
| Thống kê, danh sách hóa đơn | `touch.statsBills` | 8 × 2 | trái: Số hóa đơn, Bàn; phải: Tổng cộng |
| Thống kê, dòng của hóa đơn | `touch.statsLines` | 8 × 1 | trái: Đơn giá, Số lượng, Tên hàng, Ghi chú, Giảm giá %, Thành tiền |
| Tìm món, kết quả | `touch.searchItem` | 5 × 4 | trái: Mặt hàng; phải: Giá bán |

- Số dòng, số cột mặc định lấy theo bản mới đang chạy.
- Nút bánh răng đặt góc dưới phải của lưới, như năm lưới đã làm.

## 2. Quy tắc
- Chưa bấm Cập nhật thì bốn lưới hiện **y như bây giờ**, gồm vị trí số lượng ở cột trái của dòng hóa đơn.
- Không có quyền xem giá: cột tiền để trống, kể cả khi người dùng đã chọn cột đó.
- Màu theo trạng thái hoặc dữ liệu giữ nguyên (hóa đơn đang chọn, màu món, món tạm khóa, dòng tặng khuyến mại).
- Chỉ đổi cách hiển thị: không đổi số tiền, thứ tự dữ liệu, hay thao tác chạm.

## 3. Không làm
- Hai tab "Thu chi" và "Mặt hàng" của Thống kê: bản mới đang vẽ dạng bảng nhiều cột, giữ nguyên, không thêm bánh răng.
- Không đọc `tsgrid.dat` của app gốc, không đổi CSDL.

## 4. Nghiệm thu
- [ ] Chưa đổi gì: bốn lưới hiện như trước.
- [ ] Mỗi lưới có bánh răng; đổi số dòng/cột, cột, định dạng rồi Cập nhật: lưới đổi ngay, tắt mở lại vẫn giữ.
- [ ] Thoát: không đổi gì. Ẩn hết cột: bị chặn.
- [ ] Đổi thiết lập một lưới không ảnh hưởng lưới khác.
- [ ] Không có quyền xem giá: không lưới nào hiện tiền.
- [ ] Build 0 lỗi, không cảnh báo mới; `Test-Rules.ps1` đạt; file mới không quá 500 dòng. Selftest chỉ chạy khi Chiến
  đồng ý.

## 5. Câu hỏi mở
1. Bản gốc cũng có bánh răng ở danh sách mặt hàng bán (dạng ô, 2 cột). Muốn y hệt thì phải đổi tab "Mặt hàng" từ bảng
   sang ô, tức đổi giao diện đang có. Đề xuất: chưa làm.
2. Danh sách cột của bản gốc ở bốn lưới này chưa đối chiếu (cần mở app gốc). Bảng §1 dùng các trường bản mới đang hiện.
3. Bánh răng ở Tìm món suy từ việc màn gốc dùng cùng loại lưới, chưa có ảnh.
