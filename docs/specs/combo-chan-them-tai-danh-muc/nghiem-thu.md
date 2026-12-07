# Nghiệm thu, kế hoạch, rủi ro, câu hỏi mở

## Tiêu chí nghiệm thu

1. Combo có liên kết danh mục: xổ ra thấy danh sách và thanh chân **Thêm / Tải / Danh mục** đúng hình thức [`giao-dien.md`](giao-dien.md); combo không liên kết xổ như cũ.
2. **Thêm:** mở đúng dialog Thêm của danh mục; Lưu → combo nạp lại và chọn đúng mục vừa tạo; Thoát không lưu → không đổi; dữ liệu dialog chứa combo giữ nguyên.
3. **Tải:** thêm một bản ghi bằng màn khác rồi bấm Tải → mục mới có trong danh sách; mục đang chọn giữ nguyên.
4. **Danh mục:** mở dialog Danh mục đúng danh mục; sửa/xóa/thêm trong đó rồi đóng → combo nạp lại, mục đang chọn giữ nếu còn, bỏ chọn nếu đã xóa.
5. Quyền: tài khoản không có quyền Thêm → Thêm mờ; không có quyền Xem → Danh mục mờ; Tải luôn sáng; tooltip nêu lý do.
6. Các combo cùng danh mục trong cùng dialog (ví dụ `_unit` và `_bigUnit`) cùng nạp lại sau Thêm/Danh mục.
7. Bàn phím: F4/Alt+Xuống xổ, Tab xuống ba nút, Enter bấm, Esc đóng; gõ chữ lọc vẫn chọn được mục; chạm được (nút ≥ 36 px ở 96 DPI).
8. Đổi bảng màu lúc chạy, 100% và 125% DPI: popup đúng màu, không cắt chữ, không tràn màn hình.
9. Combo chỉ đọc (dialog xem) không có thanh chân; bộ lọc ở màn danh sách không đổi.
10. Mỗi danh mục trong [`anh-xa-combo.md`](anh-xa-combo.md) cột `C` đã gắn đủ; mục `?` chỉ gắn sau khi Chiến chốt.
11. Build `Kazuko_FnB.slnx` Debug: 0 lỗi, không cảnh báo mới; không SQL trong View; không hard-code màu; file `.cs` mới ≤ 500 dòng.
12. Đối chiếu với app gốc (Chiến thao tác hoặc ảnh): Sử dụng dịch vụ → sửa → Khách hàng → Danh mục cho ra dialog tương đương.

## Kế hoạch (chia đợt, giao agy theo [`workflow-agy.md`](../../workflow-agy.md); selftest chỉ chạy khi Chiến bảo)

- **Đợt A — hạ tầng + mẫu:** thanh chân trong `LookupCombo` (popup tùy biến, liên kết danh mục, quyền), một lớp dựng dialog Danh mục chứa `CatalogView`, gắn thử cho **Nhóm mặt hàng** (ô trong dialog Mặt hàng). Dừng cho Chiến bấm thử so với app gốc.
- **Đợt B — gắn hàng loạt các danh mục có sẵn** (cột `C`), chia 2–3 cụm: (1) Khách hàng, Nhân viên, NCC, nhóm các loại; (2) Kho, Cửa hàng, Khu vực, Phòng, Ca, Ngân hàng, Lý do; (3) các màn nhập (Sử dụng dịch vụ, Bán hàng, phiếu).
- **Đợt C — danh mục chưa có** (Đơn vị tính, Mục đích đặt, Tỉnh thành…): chỉ sau khi Chiến trả lời Q2.

## Rủi ro

- Cửa sổ xổ tùy biến thay cho popup của `ComboBox` dễ lỗi tiêu điểm, autocomplete, cuộn: Đợt A làm kỹ và thử với nhiều dialog.
- Dialog lồng nhau (Thêm → dialog khác → Thêm…) và `Saved` bắn khi dialog gốc đang bận: handler phải an toàn như đã làm ở đợt dialog Lưu làm mới.
- Danh mục Đơn vị tính chưa có màn riêng trong bản mới (Q2).
- Sao chép sai ánh xạ danh mục (combo trỏ nhầm danh mục): kiểm từng cụm với dữ liệu mẫu.

## Câu hỏi mở: Chiến chốt 07/12 = lấy đề xuất mặc định cho cả Q1–Q5

Q1 giữ mục đang chọn; Q2 chưa gắn gì, làm sau bằng spec riêng (Đợt C hoãn); Q3 các ô `?` chưa gắn cho tới khi xác nhận; Q4 gắn; Q5 không gắn. Q1 chưa có bằng chứng từ app gốc, kiểm khi nghiệm thu.

- **Q1.** Sau **Danh mục** đóng, mục đang chọn giữ nguyên (đề xuất) hay chuyển sang dòng đang chọn trong màn danh mục?
- **Q2.** Danh mục chưa có trong bản mới (Đơn vị tính, Mục đích đặt, Tỉnh thành, Bảng giá, Mẫu): làm danh mục đó (spec riêng), hay combo đó chỉ có nút Tải, hay chưa gắn gì? Đề xuất: chưa gắn gì, làm sau.
- **Q3.** Các ô `?` ở [`anh-xa-combo.md`](anh-xa-combo.md) (Loại phòng, Nhóm phòng, Lý do thưởng phạt, đối tác voucher, ký gửi) trỏ vào danh mục nào.
- **Q4.** `ServiceOrderView._cboCustomer` và `SalesManageView._cboCustomer` là ô nhập đầu màn (không phải bộ lọc): gắn thanh chân (đề xuất, vì ví dụ app gốc nằm ở Sử dụng dịch vụ).
- **Q5.** Thanh chân có hiện ở ô lọc khách hàng của màn Đặt phòng/Báo giá/Nhập hàng hay không (đề xuất: không).
