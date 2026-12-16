# Combobox tra cứu: thanh chân Thêm / Tải / Danh mục

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 07/12/2026 với đề xuất mặc định cho Q1–Q5; loại **nặng** vì đụng quyền và mở nhiều màn danh mục theo workflow-agy §10.1)
- Thêm nút **Sửa**, đổi màu và icon thanh chân (16/12): xem [`../icon-menu-o-nhap-nut-combo/index.md`](../icon-menu-o-nhap-nut-combo/index.md).
- 16/12 (Chiến yêu cầu trong chat): ô **Kho** ở bộ lọc Tồn kho / Tồn nhiều kho cũng có thanh chân; "Tất cả các kho" không Sửa được.
- Nguồn: Chiến chốt 07/12 trong chat; ảnh app gốc dialog Mặt hàng (ô Nhóm mặt hàng có thanh chân). Hành vi chi tiết của ba nút nằm trong thư viện No1Lib, chưa đọc được từ mã: dựa vào lời Chiến mô tả và phải đối chiếu app gốc khi nghiệm thu (xem [`nghiem-thu.md`](nghiem-thu.md) §Câu hỏi mở).

## Bối cảnh

Ở app gốc, mọi ô chọn từ một danh mục (nhóm, khách hàng, nhà cung cấp, kho, đơn vị tính…) khi xổ danh sách ra đều có thanh chân ba nút **Thêm / Tải / Danh mục**. Người dùng đang nhập dở một phiếu mà thiếu mục thì thêm ngay, tải lại, hay mở cả danh mục mà không phải thoát dialog. Bản viết lại chỉ có `LookupCombo` trơn (xem [`DynamicForm.cs`](../../../Kazuko_FnB/Kazuko_FnB.UI/DynamicForm.cs)), thiếu thanh chân này.

## Mục tiêu

`LookupCombo` có thanh chân ba nút dùng chung; mỗi combo gắn vào danh mục tương ứng, nên thêm mục mới hoặc sửa danh mục giữa chừng thì ô chọn cập nhật ngay, giữ nguyên dữ liệu đang nhập của dialog.

## Phạm vi

Làm:
- Thanh chân Thêm / Tải / Danh mục trong danh sách xổ của `LookupCombo` (một cài đặt dùng chung).
- Gắn thanh chân cho các combo **chọn dữ liệu từ danh mục** trong dialog nhập liệu và màn nhập (bảng ánh xạ ở [`anh-xa-combo.md`](anh-xa-combo.md)).
- Quyền: nút mờ theo quyền của danh mục đích.

Không làm:
- Bộ lọc ở thanh trên các màn danh sách (`BookingListView._customer`, `PurchaseListView._supplier`, `QuoteListView._customer`, `BookingCalendarView._cboType`).
- Combo giá trị cố định không có danh mục (loại hàng, loại đồ, biểu tượng…): **không hiện thanh chân** (Chiến chốt 07/12).
- Đổi cấu trúc CSDL, đổi nghiệp vụ lưu của các dialog Thêm/Danh mục có sẵn.
- `ImageCombo` và `ComboBox` thường (chỉ `LookupCombo`).

## Các file phần

| File | Nội dung |
|---|---|
| [`nghiep-vu.md`](nghiep-vu.md) | Hành vi từng nút, quyền, chọn lại mục, lồng dialog |
| [`giao-dien.md`](giao-dien.md) | Hình thức danh sách xổ và thanh chân, bàn phím, cảm ứng, theme |
| [`anh-xa-combo.md`](anh-xa-combo.md) | Danh mục đích của từng combo: Thêm mở dialog nào, Danh mục mở màn nào |
| [`nghiem-thu.md`](nghiem-thu.md) | Tiêu chí nghiệm thu, kế hoạch chia đợt, rủi ro, câu hỏi mở |
