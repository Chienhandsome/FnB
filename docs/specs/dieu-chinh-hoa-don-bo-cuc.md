# Điều chỉnh hóa đơn: bố cục theo app gốc

Nguồn: `temp/fix.md` dòng 57 ("màn điều chỉnh hóa đơn khác app gốc"). Trạng thái: Chiến duyệt 15/12/2026, đã làm (xem `docs/briefs/dieu-chinh-hoa-don-bo-cuc.md`).
Spec nghiệp vụ giữ nguyên: [`quan-ly-ban-hang-dieu-chinh-hoa-don.md`](quan-ly-ban-hang-dieu-chinh-hoa-don.md). Spec này **chỉ sửa bố cục/hiển thị**, không đổi tiền, giá, kho, công nợ, quyền.

## Đối chiếu (Claude mở app gốc bản chép 15/12, bill 122600001 bàn 1)

| | App gốc | Bản viết lại hiện tại |
|---|---|---|
| Thanh lọc | Một hàng ngang trên cùng, cả chiều rộng: Từ, Đến (khóa ở chế độ này), Tải dữ liệu, Lọc | Xếp dọc trong pane trái (Từ / Đến / Lọc / nút), chiếm 4 hàng |
| Tỉ lệ hai bên | Danh sách bill khoảng 1/2 màn | Danh sách khoảng 1/3 |
| Cột danh sách (mặc định hiện) | 18 cột: Số phiếu, Ngày, Bàn, Bắt đầu, Kết thúc, Giờ thanh toán, Tổng cộng, Khách hàng, Tiền giảm giá, Tỉ lệ giảm giá, Tiền hàng, Khách đưa, Trả lại, Tiền giảm giá giờ, Tiền mặt, Số khách, Số order, Tỉ lệ giảm giá giờ | 29 cột, thứ tự khác (Số phiếu, Ngày, Mã khách, Khách hàng, Tổng cộng, … Bàn ở gần cuối) |
| Đầu phiếu | Giờ vào, giờ ra (khóa), tên bàn, Ngày, Số phiếu, Số khách, Khách hàng (F12) | Giờ vào, Ngày, Số phiếu, Số khách, Khách (F12), Ghi chú; không có giờ ra, tên bàn |
| Nút dòng | Thanh nhỏ trên lưới món: "+" (không tác dụng) và "Trả đồ" | Nút "Trả đồ" ở cột nút dọc bên phải lưới |
| Khối tổng | Tab dọc TỔNG / GHI CHÚ dưới lưới (Tiền hàng, Giảm giá % + tiền, Tổng cộng ô vàng); ghi chú bill ở tab GHI CHÚ | Khối phẳng: Tiền hàng, Giảm giá, Tiền, Phí DV, Tiền phí, Thuế, TỔNG CỘNG; Ghi chú ở đầu phiếu |
| Bộ chọn mặt hàng | Có (Tìm F3, cây nhóm, danh sách, Số lượng, "<< Thêm") nhưng **không thêm được** ở chế độ này (đã thử bấm Thêm, nhấp đúp) | Không có |
| In lại bill | Ẩn khi đã chọn bill | Không có (khớp) |
| Hủy phiếu | Không có | Không có (khớp) |

## Làm (chỉ chế độ Điều chỉnh hóa đơn trừ khi ghi khác)

1. **Thanh lọc ngang** trên cùng, cả chiều rộng, như gốc: Từ, Đến, Tải dữ liệu, Lọc. Áp cho **cả** Quản lý bán hàng (cùng form; ở đó Từ/Đến mở được).
2. **Danh sách rộng khoảng 1/2** (vạch chia mặc định giữa màn, vẫn kéo được).
3. **Cột mặc định** đúng 18 cột và thứ tự gốc ở trên; các cột còn lại (Mã khách, Tiền thuế, Tỉ lệ thuế, Voucher, Thẻ trả trước, Trừ tích lũy, Chuyển khoản, Thẻ ATM, Tiền giờ, Phí dịch vụ, Tỉ lệ phí dịch vụ) **ẩn mặc định**, bật lại được qua menu "Cột hiển thị" đã có. Áp cho cả hai chế độ (cùng lưới gốc).
4. **Đầu phiếu** thêm tên bàn (chỉ đọc) cạnh giờ vào; chuyển **Ghi chú** bill xuống tab GHI CHÚ của khối tổng.
5. **Khối tổng** dùng cùng kiểu tab TỔNG / GHI CHÚ của màn Sử dụng dịch vụ bản mình (đã làm theo gốc); dòng Phí DV / Thuế hiện/ẩn theo cùng luật như màn đó.
6. **"Trả đồ"** đặt trên thanh nhỏ ngay trên lưới món (như gốc), bỏ khỏi cột nút dọc.

## Không làm (khác có chủ đích, đề xuất)

- **Bộ chọn mặt hàng**: gốc hiện nhưng không dùng được ở chế độ này. Đề xuất **không đưa vào** (chỉ chiếm chỗ, dễ gây hiểu nhầm là thêm được món). Ghi vào `khac-app-goc.md`.
- **Nút "+" không tác dụng** trên thanh lưới món: không đưa vào, cùng lý do.
- Giờ ra và nút "Bắt đầu" (khóa, thuộc tính tiền giờ đã cắt ở v1): không đưa vào.

## Nghiệm thu

1. `--render-screen preview.billadjust` và `preview.salesmanage` (DB có bill hôm nay): thanh lọc một hàng ngang; danh sách khoảng nửa màn; 18 cột đúng thứ tự gốc.
2. Chọn bill: đầu phiếu có tên bàn; Ghi chú nằm ở tab GHI CHÚ; khối tổng dạng tab như Sử dụng dịch vụ; "Trả đồ" ở thanh trên lưới món.
3. Nghiệp vụ không đổi: đổi khách, trả đồ, cập nhật bill cho kết quả DB y như trước (selftest SalesManage hiện có vẫn đạt, chạy khi Chiến đồng ý).
4. 1366×768 không cuộn dọc; build, Test-Rules đạt; file mới ≤ 500 dòng.
