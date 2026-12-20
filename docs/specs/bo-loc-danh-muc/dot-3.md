# Đợt 3: bộ lọc ở màn danh sách chứng từ

- Trạng thái: **ĐÃ DUYỆT** (Chiến 16/12/2026: làm 3a, ô lọc đặt ở khung trái). 3b làm tiếp (Chiến: "tiếp", 16/12).
- Quy tắc lọc, hộp thiết lập, lưu cấu hình: như [`nghiep-vu.md`](nghiep-vu.md) và [`giao-dien.md`](giao-dien.md). File này chỉ ghi phần khác.

## 1. Hiện trạng (đọc bản chép CSDL gốc và code, 16/12)

| Màn bản mới | Cấu hình gốc ở | Ô đang cấu hình trong gốc | Dải lọc cố định đang có |
|---|---|---|---|
| Báo giá (`QuoteListView`) | `STABLEDESC` TBAOGIA | Ngày (30 ngày), Số phiếu, Khách hàng | Khung trái: Từ, Đến, Số phiếu, Khách hàng |
| Đặt bàn (`BookingListView`) | `STABLEDESC` TDATHANG | Số phiếu, Ngày (30 ngày), Khách hàng | Khung trái: Số phiếu, Từ, Đến, Khách hàng |
| Phiếu thu/chi (`VoucherListView`) | `STABLEDESC` TTHUCHI | Ngày (30 ngày), Cửa hàng | Khung trái: Từ, Đến, Cửa hàng, Tìm kiếm |
| Nhập kho (`PurchaseListView`) | `SFORM` | Ngày (Tháng này), Kho nhập, NV nhập, NCC, Số phiếu, Kho xuất, Giờ thanh toán, Người thanh toán, Đặt hàng | Từ, Đến, Kho, NV nhập, ô tìm |
| Xuất kho (`StockDocumentListView`) | `SFORM` | Ngày (30 ngày), NV xuất, Kho xuất | Từ, Đến, Kho, NV, ô tìm |
| Chuyển kho (cùng view) | `SFORM` | Ngày (30 ngày), Kho nhập, Kho xuất, NV nhập, NV xuất | Từ, Đến, Kho, NV, ô tìm |
| Kiểm kê (`StockTakeListView`) | `SFORM` | Ngày (30 ngày), Kho nhập | Từ, Đến, Kho, ô tìm |
| Công nợ NCC (`DebtListView`) | `SFORM` | Nhóm NCC | ô tìm |
| Công nợ KH (cùng view) | `SFORM` | (trống) | ô tìm |
| Bán hàng (`SalesManageView`) | không có ở `SFORM` | — | Ngày, Từ, Đến, ô tìm |

Ba màn của 3a vốn đã có khung ô lọc bên trái, đúng các cột gốc cấu hình; chỉ thiếu bánh răng và việc đọc cấu hình. Khoảng ngày mặc định của các màn (30 ngày, Nhập kho là tháng này) đã trùng giá trị ban đầu trong cấu hình gốc.

## 2. Cách làm (Chiến chốt hướng 16/12)

Dải lọc đang có **chính là các ô app gốc đã chọn sẵn**, không phải dải cố định riêng. Vì vậy:

- Các ô lọc của màn đọc từ `FILTERCONFIG`, không viết cứng nữa. Bánh răng thêm, xóa, đổi thứ tự được **mọi ô**, kể cả Ngày, Kho, Nhân viên.
- Mở lần đầu thì thấy đúng những ô gốc đã cấu hình (bảng ở §1). Ô gốc có mà dải bản mới đang thiếu (vd Khách hàng ở Báo giá) sẽ hiện thêm.
- Giá trị ban đầu (vd "30 ngày gần nhất", "Tháng này") lấy từ cấu hình.
- Bỏ ô Ngày khỏi cấu hình thì màn nạp mọi phiếu, không giới hạn ngày (đề xuất, **chưa thử** ở gốc).
- Ô nào đang lọc ngay trong câu truy vấn (ngày, kho, nhân viên…) thì vẫn đưa vào truy vấn; ô còn lại lọc trên dòng đã nạp.
- Ô "Tìm kiếm" ở Phiếu thu/chi, ô tìm nhanh (F3) và nút lệnh giữ nguyên, không thuộc cấu hình.
- Giới hạn cửa hàng theo quyền luôn áp, kể cả khi bỏ ô Cửa hàng.
- Thùng rác: lọc như hiện nay, ô lọc thêm không áp.
- Tổng ở chân lưới tính theo dòng đang hiện.
- Vị trí ô lọc: khung bên trái như gốc và như đợt 1, 2 (màn có cây: nằm trên cây).
- `SFORM`: đọc/ghi `SFORM.FILTERCONFIG`, cột lấy theo `SFORM.STABLEDESCID`.
- Ai được thiết lập: người có quyền Sửa của màn đó.

## 3. Phạm vi

Chia hai phần, mỗi phần duyệt kết quả rồi mới làm tiếp:

- **3a:** Báo giá, Đặt bàn, Phiếu thu/chi (`STABLEDESC`).
- **3b:** Nhập, Xuất, Chuyển kho, Kiểm kê, Công nợ (`SFORM`).

Không làm: Bán hàng (gốc không có cấu hình), màn Báo cáo, đổi CSDL.

## 4. Nghiệm thu

- [ ] Mỗi màn: các ô hiện đúng theo cấu hình gốc, đúng thứ tự, đúng giá trị ban đầu.
- [ ] Xóa một ô ở hộp thiết lập thì ô mất khỏi màn và không còn lọc; thêm lại thì có lại.
- [ ] Với cấu hình gốc, số dòng và tổng bằng đúng trước khi làm (cùng khoảng ngày, kho, nhân viên).
- [ ] Ô mới lọc đúng, VÀ với các ô khác, cây và F3.
- [ ] Mở lại app gốc thấy đúng cấu hình vừa lưu.

Kế hoạch: giao `agy` theo `docs/workflow-agy.md`; Claude kiểm.

## 5. Câu hỏi mở (kèm đề xuất)

- **Q1.** **Chiến chốt 16/12:** ô lọc đặt ở khung trái, bỏ dải ngang.
- **Q2.** **Chiến chốt 16/12:** làm 3a trước.
- **Q3.** Các cột "Đặt hàng", "Giờ thanh toán", "Người thanh toán" ở Nhập kho: cho vào hộp nếu đúng loại cột hỗ trợ, không làm thêm kiểu lọc theo giờ. Đề xuất: đúng vậy.

## 6. Chưa xác minh

- Chưa mở lại app gốc để xem bố cục các màn này.
- Chưa đối chiếu từng màn bản mới với đúng bản ghi `SFORM` của gốc (ghép theo tên form).

## Thêm: Tồn kho, Tồn nhiều kho (Chiến chốt 16/12: "Thêm, lưu riêng")

- App gốc **không có** bánh răng ở hai màn này (đã mở bản chép xem 16/12); đây là phần thêm có chủ đích.
- Sáu tiêu chí có sẵn (Kho, Tồn đến ngày, Loại hàng, Tìm kiếm, "dưới mức tồn tối thiểu", "Ẩn hàng tồn 0") cũng thêm, bỏ,
  đổi thứ tự được (Chiến nói 16/12). Chưa ai thiết lập thì hiện đủ sáu như cũ; bỏ tiêu chí nào thì giá trị về mặc định
  (Kho: kho mặc định; ngày: hôm nay).
- Ngoài ra thêm được cột của mặt hàng (`DMATHANG`, kể cả cột định lượng `DDINHLUONG`).
- Cấu hình lưu ở `SFORM` "Tồn kho", dùng chung hai màn, tách khỏi màn Danh mục mặt hàng. Sáu tiêu chí có sẵn ghi bằng
  Id cố định trong `InventoryView.ConfiguredFilter.cs`, tên khoá bắt đầu bằng `_` (không phải cột CSDL).
- Sửa cấu hình cần quyền Sửa của chức năng "Tồn kho" (Admin luôn được).
