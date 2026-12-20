# Giao diện

Dùng theme và control sẵn có, không hard-code màu, cỡ chữ. Nút đóng hộp ghi **"Đóng"** (chốt 12/12).

## Ô Lý do (`RewardPenaltyEditDialog._reason`)

- Gắn `LookupCatalogLink` qua `CatalogLinks.RewardPenaltyReasons` (mới): **Thêm** mở hộp Thêm, lưu xong tự chọn; **Sửa** mở hộp Sửa cho mục đang chọn; **Tải** nạp lại; **Danh mục** mở hộp danh mục, đóng thì nạp lại và giữ mục đang chọn.
- Hàm nạp dùng chung với lúc mở phiếu (`LoadActiveReasons`), không nạp trùng logic.
- Gỡ dòng "Không gắn" tương ứng trong [`anh-xa-combo.md`](../combo-chan-them-tai-danh-muc/anh-xa-combo.md); ô còn tùy chọn (có thể để trống).

## Hộp danh mục

Khuôn `ProvinceCatalogView` / [`danh-muc-kho-hang`](../danh-muc-kho-hang/giao-dien.md), mở trong `CatalogHostDialog`:
- Tiêu đề "Lý do thưởng phạt", dòng phụ "Cho phép bạn quản lý và chỉnh sửa danh mục lý do thưởng phạt" (như app gốc).
- Nút: Thêm mới, Xóa, Chỉnh sửa, Làm mới, Thùng rác; ô "Giá trị mặc định".
- Danh sách phẳng chỉ có **tên** (và ghi chú nếu rộng đủ); không cuộn dọc ở 1366×768.
- Phím: Insert thêm, F4 sửa, Del xóa, F5 tải lại; nhấp đúp là Sửa; chuột phải cùng các lệnh.
- Chỉ có quyền Xem: mở chỉ đọc. Nút đủ lớn cho cảm ứng.

## Hộp Thêm/Sửa

- Tiêu đề "Lý do thưởng phạt" + dòng "Thêm lý do thưởng phạt" / "Chỉnh sửa lý do thưởng phạt" (gốc dùng "Chỉnh sửa" cho cả hai).
- Trường: **Tên lý do thưởng phạt ***, **Ghi chú**. Nút **Ghi dữ liệu** (như gốc) và **Đóng**; Enter ghi, Esc đóng. Bản mới theo mẫu Tỉnh thành dùng "Lưu" thì giữ "Lưu" cho thống nhất (hỏi Chiến nếu muốn đúng gốc).
- Không cuộn dọc, đúng DPI cao.
