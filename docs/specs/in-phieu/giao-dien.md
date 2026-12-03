# Chỗ bấm in

## App gốc (đã kiểm 03/12, bản chép)
- Hộp Phiếu thu, Nhập kho, Chuyển kho, Kiểm kê: hai nút "Lưu & In" và "Lưu & Xem in" ở góc trái dưới; bật được cả khi phiếu chưa lưu. Hộp phiếu kho ghi phím Ctrl+P: In.
- "Lưu & Xem in" mở hộp "IN BÁO CÁO" (Mẫu in, Xem trên màn hình / máy in / excel / pdf), rồi cửa sổ "XEM BÁO CÁO".
- Mẫu chọn sẵn thấy được: phiếu thu "Mẫu 80 1 liên", phiếu nhập "A4".
- Danh mục phiếu thu: nút "In" trên thanh và mục chuột phải "In danh sách" là **in cả lưới** (hộp "Cấu hình trang in"), không in phiếu. Màn Quản lý nhập kho cũng có nút "In".

## Bản mới
- Hộp phiếu thu, chi, nhập, xuất, chuyển, kiểm kê: thêm "Lưu & In", "Lưu & Xem in"; dùng lại `PrintTemplateDialog`, `FormPrintCoordinator`.
- Phiếu đã lưu mở ra sửa: hai nút in được phiếu đó.
- Danh sách phiếu thu chi và phiếu kho: thêm nút "In" và mục "In danh sách" dùng `ListPrintCoordinator` (bị sót ở `../in-danh-sach.md` đợt 2).

## Chưa kiểm
- "Lưu & In" in thẳng hay hỏi mẫu.
- Hộp Phiếu chi, Xuất khác (cho là giống bốn hộp đã xem).
- Phiếu trả hàng, phiếu thu công nợ in bằng mẫu nào.
- Danh sách xuất, chuyển, kiểm kê có nút "In" hay không.
