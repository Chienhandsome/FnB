# Spec: Thùng rác phiếu thu, phiếu chi

- Trạng thái: **ĐÃ DUYỆT** (Chiến 16/12: "Duyệt"). Chiến 16/12: "giống thùng rác màn danh mục mặt hàng, làm tương tự". Base `0aa4626`.
- Loại: **nặng** (đổi cách xóa phiếu, đụng tiền trong báo cáo). Đổi quyết định T4 "xóa cứng" của `phieu-thu-chi.md`, theo chốt 14/12 (có lại thùng rác).

## 1. Màn Danh mục phiếu thu, Danh mục phiếu chi
- Cây lý do thu chi có nút **"Thùng rác"** ở cuối. Chọn nút này thì lưới hiện phiếu trong thùng rác của đúng loại (thu hoặc chi).
- Trong thùng rác **không lọc theo ngày, cửa hàng đang chọn** (để không sót phiếu đã xóa); vẫn giữ giới hạn cửa hàng của tài khoản. Ô Tìm kiếm vẫn dùng được.
- "Thêm mới", "Chỉnh sửa" mờ. "Xóa (Del)" là xóa vĩnh viễn. Menu chuột phải: **Khôi phục**, **Xóa vĩnh viễn**. In và Xuất Excel giữ như lưới thường, riêng In mờ.

## 2. Luật
- **Xóa** (nút, menu, Delete): hỏi "chuyển tới thùng rác" (`RecycleText.MoveConfirm`), đặt `TTHUCHI.STATUS = -30`, ghi `USERMODIFIEDID`, `TIMEMODIFIED`, lưu vết.
- Phiếu đang bị chặn xóa (cọc, bill, lương, thẻ, thu công nợ, tạm ứng, số dư đầu kỳ, chuyển quỹ) **vẫn chặn** như hiện nay.
- **Shift+Delete** ở lưới thường, hoặc Xóa trong thùng rác: xóa vĩnh viễn như hiện nay, **chỉ quản trị**.
- **Khôi phục**: về `STATUS = 30`. Số phiếu đã xóa không bị cấp lại (bộ cấp số đếm cả phiếu `-30`); nếu vẫn trùng số với phiếu đang dùng thì báo, không khôi phục.
- Quyền chuyển thùng rác và khôi phục: quyền Xóa phiếu hiện có.

## 3. Tiền: phiếu trong thùng rác không được tính ở đâu cả
Tồn quỹ, công nợ, thẻ trả trước, bán hàng đã lọc `-30`. Các chỗ **chưa lọc**, phải thêm lọc:
| Chỗ | File |
|---|---|
| Kết quả kinh doanh (chi theo lý do) | `Data/BusinessResultRepository.cs` |
| Hoạt động trong ngày (khối thu chi) | `Data/DailyActivityRepository.cs` |
| Báo cáo doanh thu (thu khác, chi khác) | `Data/RevenueReportRepository.cs` |
| Báo cáo SQL công nợ khách, nhà cung cấp, sổ thu chi | `Data/SqlReportB1Sql.cs` |

Mấy câu này chép theo app gốc (gốc không lọc `STATUS`). Bản mới trước giờ xóa cứng nên chưa lệch; chuyển sang xóa mềm mà không lọc thì số tiền sai. App gốc có tính phiếu trong thùng rác hay không: **[CHƯA XEM]**.

## 4. Ngoài phạm vi
- Thùng rác lý do thu chi: giữ ở hộp "Danh mục lý do thu chi" (nút "Thùng rác" đã có).
- Cây kho ở màn Nhập, Xuất, Chuyển kho, Kiểm kê; phiếu kho; màn Tạm ứng lương, thẻ trả trước.

## 5. Nghiệm thu
- [ ] Xóa phiếu: mất khỏi lưới, hiện ở Thùng rác; Tồn quỹ, công nợ và 4 nhóm báo cáo ở §3 không còn tính phiếu đó.
- [ ] Khôi phục: phiếu về lưới, các số ở trên trở lại như cũ.
- [ ] Phiếu liên kết: vẫn bị chặn xóa.
- [ ] Người không phải quản trị: không xóa vĩnh viễn được.
