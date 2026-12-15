# Spec: Việc nhẹ 15/12 (temp/fix.md)

- Trạng thái: **ĐÃ DUYỆT** (Chiến 15/12 "Duyệt, giao luôn"). Loại nhẹ, giao agy một vòng.
- Nguồn: các dòng chưa gạch trong `temp/fix.md` ngày 15/12.

## 1. Thêm nhanh bàn: cho trùng tên giữa các khu vực
- Hiện tại: hộp Thêm nhanh bàn (`Kazuko_FnB.UI/Dialogs/QuickAddRoomDialog.cs`, khoảng dòng 240) gọi `RoomRules.FindBatchDuplicate(allNames)` trên **mọi** tên vừa sinh của mọi khu vực, nên tầng 1 và tầng 2 cùng sinh "Bàn 1" bị báo trùng.
- Cần: kiểm trùng trong lần sinh **theo từng khu vực** (như `RoomRepository.QuickAddRooms` đang làm với khóa `AreaId|tên`, và như luật lưu bàn `trung-ten-ban-khu-vuc.md`). Trùng trong cùng một khu vực vẫn báo `RoomText.QuickAddDuplicate`.
- Không đổi luật lưu bàn một bàn, không đổi cấu trúc DB.

## 2. Sử dụng dịch vụ: ô Khách hàng ngay dưới Giờ vào
- Hiện tại (`Kazuko_FnB.UI/ServiceOrderView.Layout.cs`, đầu phiếu): 4 hàng; "Khách hàng (F12)" nằm riêng hàng 4, kéo ngang cả khung.
- Cần (theo ảnh `temp/Ảnh chụp màn hình 2026-12-15 092008.png` Chiến gửi): "Khách hàng (F12)" + ô chọn khách lên **cột trái, hàng 2, ngay dưới "Giờ vào"**; ô chọn khách rộng bằng ô Giờ vào + nút Bắt đầu. Cột phải giữ Ngày / Số phiếu / Số khách như cũ. Bỏ hàng thứ 4, khung đầu phiếu thấp đi tương ứng.
- Nhãn "Khách hàng (F12)" không bị cắt chữ ở 1366×768 @ 125% DPI; nhãn cột trái căn như "Giờ vào". Phím F12 và mọi xử lý của ô khách giữ nguyên. Không hard-code màu/cỡ chữ.

## 3. Quản lý bán hàng: cột nút dọc giống Sử dụng dịch vụ
- Mẫu: cột nút giữa màn Sử dụng dịch vụ (`ServiceOrderView.ActionColumn.cs`, `ServiceOrderView.Compact.cs`, brief `docs/briefs/sddv-cot-nut-icon-tren-chu.md`): `FlatButton.IconAboveText = true`, `IconSize = 14`, cỡ chữ gọn, chiều cao 42px (54px cho nút có phím tắt 2 dòng) ở 96 DPI, bề rộng theo dòng chữ dài nhất, màu vai trò Phương án B (token ThemeTokens): Thêm = add, Giảm/Thanh toán = primary, Xóa = danger, In = print, Thống kê = edit, các nút còn lại = neutral.
- Cần: cột nút dọc của màn Quản lý bán hàng (`SalesManageView.cs`, `SalesManageView.Layout.cs`, `SalesManageView.Compact.cs`: 5 nút xếp dọc ở `SalesManageView.Layout.cs` khoảng dòng 295: `<< Thêm`, `Giảm >>`, `Xóa`, `% theo nhóm`, `Trả đồ`) làm cùng kiểu đó, dùng lại code của SDDV nếu được (không chép trùng logic đo). Nút nào chưa có icon thì chọn icon Segoe MDL2 hợp nghĩa như SDDV.
- Không đổi chức năng, phím tắt, quyền, thứ tự nút. Thanh nút ngang (Tải dữ liệu, Hủy phiếu, Xuất HĐĐT, +, −, Đặt SL…) và 2 nút dưới cùng `Thanh toán (F11)`, `In lại bill (F8)` giữ nguyên.

## 4. Theme Cam Nắng: màu cam tươi hơn
- Chiến chọn phương án C 15/12: trong `Kazuko_FnB.UI/Theme/BuiltInThemes.cs`, bảng `Orange` ("Cam Nắng") đổi `Primary` từ `(189, 82, 5)` thành `Color.FromArgb(226, 106, 28)` (#E26A1C). Các token khác và các theme khác giữ nguyên.
- Nếu có chỗ nào (selftest, tài liệu theme) so sánh cứng giá trị Primary cũ của Cam Nắng thì cập nhật theo.

## 5. Nghiệm thu
- [ ] Thêm nhanh: tầng 1 và tầng 2 cùng sinh "Bàn 1".."Bàn 5" thì lưu được cả 10 bàn; cùng khu vực sinh trùng thì vẫn báo.
- [ ] SDDV: "Khách hàng (F12)" ở ngay dưới "Giờ vào", khung đầu phiếu còn 3 hàng, F12 vẫn mở chọn khách.
- [ ] QLBH: cột nút dọc icon trên chữ, màu theo vai trò như SDDV, không cắt chữ ở 1366×768 @ 125% DPI.
- [ ] Cam Nắng: nút chính và đầu cột lưới dùng #E26A1C.
