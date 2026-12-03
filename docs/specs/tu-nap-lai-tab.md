# Spec: Tự nạp lại dữ liệu khi quay lại tab

- Trạng thái: **ĐÃ DUYỆT 03/12/2026**
- Base: `origin/main` @ `7d367e6`
- Hiện trạng: đổi tab chỉ ẩn/hiện màn (`MainForm.ShowSelectedView`), không đọc lại CSDL.

## Quyết định của Chiến (03/12/2026)

| # | Quyết định |
|---|---|
| R1 | Quay lại tab thì nạp lại, để dữ liệu luôn mới. |
| R2 | Màn đang nhập dở cũng nạp lại, không giữ lại để chờ. |

## Luật

- Mỗi lần **chuyển sang** một tab đã mở thì màn đó đọc lại CSDL. Không cần biết có gì thay đổi, nên thấy cả thay đổi từ máy khác.
- Không nạp lại khi: bấm vào tab đang xem, đóng hộp thoại con (các màn đã tự nạp sau khi lưu), tab vừa mở lần đầu.
- Giữ nguyên: bộ lọc, khoảng ngày, ô tìm kiếm, tab con, sắp xếp. Chọn lại đúng dòng đang chọn nếu còn.
- Danh sách trong ô chọn (kho, khu vực, nhóm…) cũng đọc lại; mục đang chọn mà đã bị xóa thì về mặc định.
- Báo cáo đã bấm Xem thì chạy lại với đúng tham số cũ; chưa bấm Xem thì không tự chạy.
- Đọc lỗi thì giữ dữ liệu đang hiện và báo lỗi.

## Màn đang nhập dở (theo R2): phần chưa lưu BỊ MẤT, không hỏi

| Màn | Mất gì nếu chưa lưu |
|---|---|
| Tồn kho ban đầu | Số lượng, giá vừa gõ |
| Công nợ ban đầu | Số nợ vừa gõ |
| Tính lương | Phần sửa trên bảng chưa lưu |
| Quản lý bán hàng / Điều chỉnh hóa đơn | Phần sửa hóa đơn chưa lưu |
| Thiết kế mẫu | Phần sửa mẫu chưa lưu |

Đây là 5 màn đang có hỏi lưu khi đóng tab (`IConfirmCloseView`). Hộp thoại mở riêng không bị ảnh hưởng vì đang mở thì không đổi tab được.

## Cách làm

- Giao diện chung (`IReloadOnActivate`) cho các màn; `MainForm` gọi khi tab được chọn lại. Màn nào đã có hàm nạp lại thì dùng lại.
- Làm cho mọi màn mở dạng tab; màn tạm "sẽ được bổ sung" và thẻ Truy cập nhanh không cần.

## Nghiệm thu

1. Mở hai tab, sửa tên mặt hàng ở tab A, qua tab B thấy tên mới.
2. Bộ lọc, ô tìm, dòng đang chọn ở tab B còn nguyên.
3. Báo cáo đã xem thì số đổi theo dữ liệu mới.
4. Bấm lại tab đang xem không nạp lại.
5. Màn trong bảng trên: quay lại thấy dữ liệu đã lưu trong CSDL.
6. Build đạt. Selftest: chỉ đề xuất, Chiến đồng ý mới chạy (Chiến dặn 03/12).

## Ngoài phạm vi

Tự cập nhật khi đang đứng yên trên một tab (khi máy khác sửa).
