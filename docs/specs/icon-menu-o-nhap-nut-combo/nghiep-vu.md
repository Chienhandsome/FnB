# Nút Sửa trên thanh chân combobox

## 1. Hành vi
- Bấm Sửa: đóng danh sách, mở **hộp sửa** của danh mục cho **mục đang chọn** trong combo (modal, chủ là hộp chứa combo).
- Đóng hộp sửa: nạp lại danh sách, giữ mục đang chọn lúc bấm Sửa (hiện tên mới); mục không còn (bị xóa trong hộp sửa) thì bỏ chọn. Combo cùng danh mục trong hộp đó nạp lại theo.
- Người dùng chuyển sang bản ghi khác bên trong hộp sửa rồi lưu: combo vẫn giữ mục lúc bấm Sửa.
- Dữ liệu đang nhập dở của hộp chứa combo không mất và không bị tính lại chỉ vì nạp lại cùng một mục (giá, giảm giá, nợ, quy đổi đơn vị).

## 2. Khi nào nút mờ
- Chưa chọn mục nào (hoặc dòng rỗng).
- Không có quyền **Sửa** trên chức năng của danh mục đích (cùng chức năng đang dùng cho quyền Thêm trong `CatalogLinks`).
- Tỉnh thành không gắn quyền ở app gốc: chỉ mờ khi chưa chọn.
- Trạm chế biến: theo quyền cấu hình đang dùng cho Thêm.
- Combo chỉ đọc: không mở được popup (giữ như hiện nay).

Tooltip nêu lý do mờ.

## 3. Danh mục phải nối (24)
| Hộp sửa nhận mã | Hộp sửa nhận cả bản ghi (phải đọc theo mã trước) |
|---|---|
| Khách hàng, Nhân viên, Nhà cung cấp, Thẻ trả trước, Cửa hàng, Khu vực, Phòng/Bàn, Ca làm việc, Tài khoản ngân hàng, Lý do thu chi, Kho hàng | Nhóm khách hàng, Nhóm mặt hàng, Nhóm NCC, Nhóm voucher, Nhóm thẻ trả trước, Nhóm wifi, Phương thức đặt, Mục đích đặt, Loại phòng, Loại mặt hàng, Đơn vị tính, Tỉnh thành, Trạm chế biến |

- Đọc bản ghi theo mã dùng repository/service sẵn có, không đưa SQL vào View.
- Đọc không thấy bản ghi (máy khác vừa xóa): báo một câu, nạp lại danh sách.
- Hộp sửa mở từ combo giữ nguyên hành vi như mở từ màn danh mục (kể cả mục hệ thống không cho sửa).
- Nhóm mặt hàng khai báo ở 2 chỗ (`CatalogLinks` và `ProductEditDialog.CatalogLink.cs`), phải nối cả hai.
