# Brief: bố cục Điều chỉnh hóa đơn theo app gốc

Spec: `docs/specs/dieu-chinh-hoa-don-bo-cuc.md` (Chiến duyệt 15/12/2026). Nguồn: `temp/fix.md` dòng 57. Base: 2c3ac73.

## Đã làm (Claude tự code, không agy)
- Thanh lọc một hàng ngang trên cùng cả màn (Từ, Đến, Tải dữ liệu, Lọc, + Hủy phiếu / Xuất HĐĐT ở Quản lý bán hàng). Áp cả hai chế độ.
- Điều chỉnh hóa đơn: vạch chia mặc định giữa màn (`PlaceMainSplit`). Quản lý bán hàng giữ tỉ lệ cũ.
- Danh sách: 18 cột mặc định đúng thứ tự gốc (`DefaultBillColumns`, đổi DisplayIndex, không đổi thứ tự đổ dữ liệu); 11 cột còn lại ẩn, bật lại qua "Cột hiển thị". Đổi nhãn "Tiền giảm giá giờ", "Tỉ lệ giảm giá giờ" như gốc.
- Đầu phiếu 3 hàng × 2 cặp: Giờ vào/Ngày, Bàn (chỉ đọc)/Số phiếu, Khách (F12)/Số khách. Áp cả hai chế độ.
- Khối tổng tab dọc TỔNG / GHI CHÚ như Sử dụng dịch vụ (file mới `SalesManageView.Totals.cs`); Phí DV / Thuế chỉ hiện khi bật CoPhiDichVu / CoThueSuat; ghi chú bill ở tab GHI CHÚ.
- Điều chỉnh hóa đơn: "Trả đồ" trên thanh nhỏ trên lưới món, cột nút ẩn. Quản lý bán hàng giữ nút ở cột.
- Selftest `ViecNhe1512` mục 3 sửa theo vị trí nút mới.
- Bỏ có chủ đích (ghi `khac-app-goc.md`): bộ chọn mặt hàng, nút "+", giờ ra, nút Bắt đầu ở chế độ Điều chỉnh.

## Đã kiểm
- Build MSBuild, Test-Rules ĐẠT.
- Ảnh `--render-screen` preview.billadjust / preview.salesmanage 1360×760 trên bản chép DB có bill hôm nay: đúng bố cục, không cắt chữ.
- Selftest 15/12: 2328 đạt / 3 lỗi. 2 lỗi DH26 do dữ liệu DB gốc (đã biết). ST2-3 nhãn "%" 24>22 px: đã nới cột lên 28, chưa chạy lại bộ.

## Chưa kiểm
- Chưa test tay bấm chọn bill → tên bàn, Trả đồ, ghi chú tab GHI CHÚ lưu được (ảnh dựng không nạp chi tiết bill).
- Nghiệp vụ không đổi (không đụng Commit/EditLines).
