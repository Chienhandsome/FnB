# Tab dưới, cây bên trái, ô lọc màn phiếu

Spec: [`../specs/tab-duoi-cay-trai/index.md`](../specs/tab-duoi-cay-trai/index.md). Trạng thái 03/12/2026: **đã implement P0–P4, build sạch, commit `084e33d`** (chưa push). Base `7dce2fa`.

## Đã làm
- P0: xem tab, cây, ô lọc trên bản chép app gốc (mã băm CSDL trong `POS TAP/Database` không đổi).
- Tab dưới dựng theo siêu dữ liệu: `DetailRepository{,.Columns,.Rows}.cs`, `DetailTabsHost`; gắn cho Mặt hàng, Bàn, Khách hàng, Nhà cung cấp, Voucher, Thẻ trả trước, 4 màn phiếu kho, phiếu thu/chi.
- Cây trái dùng chung `Controls/FilterTree.cs`; ô lọc tách ra `*ListView.Filters.cs`, lọc thêm ở `ListFilterSql.cs`.
- Nhập kho mặc định "Tháng này", thêm Nhân viên nhập; Xuất kho bỏ ô Nhà cung cấp (sửa 1 dòng selftest); Chuyển kho thêm 2 ô nhân viên.
- Bỏ tab "Khu vực" rỗng viết tay.

## Khác spec / quyết định
- Giữ tab chi tiết viết tay ở cả 4 màn phiếu kho (đổi tên, đúng vị trí).

## Còn mở
- Tab hóa đơn của Xuất, Chuyển, Kiểm kê vẫn hiện tiền khi không có "Xem giá nhập" (mới ẩn ở Nhập). Chiến chốt 03/12: không sửa thêm.
- Tiêu chí chưa đạt hoặc chưa thử: xem `nghiem-thu.md` §1.

## Chưa kiểm
- App gốc: màn Thẻ trả trước, Voucher; thứ tự sắp xếp; cột cây Chuyển kho; vị trí cột mã.
- Bản mới: chạy tay F5, 150% DPI, hộp thêm/sửa mở từ cây, tab chi tiết viết tay với phiếu có dòng.
- Không chạy selftest; ca UI cũ có thể lệch vì Nhập kho đổi khoảng ngày mặc định.
