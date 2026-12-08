# Brief: Sử dụng dịch vụ, bố cục theo app gốc

- Base `29574ac`, commit 07/12 trên `8120ee7` (Chiến bảo commit). Chiến chốt 07/12: các nút app gốc không có ở cột nút gom vào nút "Khác ▾"; thêm menu chuột phải.
- Bố cục mới: bốn cột chạy hết chiều cao (sơ đồ bàn | hóa đơn | cột nút | chọn món). Cột chọn món rộng ~34% khung phải (240–460px ở 96 DPI).
- Đầu phiếu: giờ vào và Bắt đầu bên trái; Ngày, Số phiếu, Số khách xếp dọc bên phải; Khách hàng (F12) một dòng. Bỏ ô giờ ra (spec cắt tiền giờ).
- Đáy hóa đơn: hai tab dọc TỔNG / GHI CHÚ (`Controls/VerticalTabStrip.cs`). Ghi chú bill chuyển vào tab GHI CHÚ. Tổng tiền xếp dọc canh phải. Dòng Phí DV và Thuế chỉ hiện khi bật `CoPhiDichVu` / `CoThueSuat`, như `SetupViTriTongCong` của gốc.
- Cột nút một cột: Chuyển bàn, Gộp bàn, Số lượng, Thêm, Giảm, Xóa; khoảng đệm; % theo nhóm, In chế biến, Khác ▾, Thanh toán (F11), Thống kê (F9). Thiếu chiều cao thì vẫn tự xếp hai cột như cũ.
- Khác ▾: In tạm tính, In lại bill (F8), TT chung, Hủy bill. Các nút này không còn trên màn, chỉ giữ làm lệnh (`FlatButton.RaiseClick`).
- Menu chuột phải lưới hóa đơn (theo gốc): Chuyển một phần / Chuyển tất cả sang hóa đơn khác (thay nút Chuyển món), Sao chép ô/dòng, Tự động dãn cột, Cột hiển thị (bỏ cột giá khi thiếu quyền), Xuất Excel, In danh sách.
- Chọn món: thêm cột ĐVT, tiêu đề "Giá bán", cây nhóm chiếm khoảng 1/3 chiều cao.
- Selftest: 3 chỗ `PerformClick` của nút đã rời màn đổi sang `RaiseClick`.
- Đã kiểm: build, Test-Rules, chụp ngoài màn 1900×820 và 1366×640 ở 96 DPI (1366×640 cột nút vẫn 1 cột, không cuộn ngang).
- Chưa kiểm: 125% DPI, bấm thật các mục menu, tab GHI CHÚ khi đang có bill, selftest (chưa chạy).
- Còn: patch riêng cho menu chuột phải của cây nhóm và lưới mặt hàng ở cột chọn món (Thêm mới, Chỉnh sửa, Xóa, Thùng rác, Đổi tên... theo gốc).
- 08/12 Chiến: "các nút còn to quá", rồi "bỏ sàn 44": bỏ sàn 44px cảm ứng ở màn này. Nút cột và Bắt đầu = 30×DPI, thanh nút dòng = 28×DPI, Thanh toán = 36×DPI (125%: 37 / 35 / 45px; trước 55 / 55 / 70px). Ca selftest của màn này đổi ngưỡng 44 → 28px (hộp thoại khác giữ 44). Chưa chụp ở 125%, chưa chạy selftest.
- 08/12 Chiến: "style lại các field ở center pane, chưa thấy bo góc": bọc ô đầu phiếu (Giờ vào, Ngày, Số phiếu, Số khách, Khách hàng), ô phần tổng và ô Số lượng cột nút bằng `FieldFrame` (helper `Framed` trong ServiceOrderView.cs). `FieldFrame` nay pha xám cả khi chỉ ô con bị khóa (ảnh hưởng nhẹ các màn khác cùng dùng). Combo trong khung khi bị khóa được phủ nhãn cùng nền (Windows tự vẽ combo khóa, bỏ qua BackColor). Ô Ghi chú nhiều dòng chưa bọc. Đã chụp màn thật 125% (DrawToBitmap vẽ sai thứ tự lớp, không dùng để kiểm nhãn phủ). Chưa chạy selftest.
- 08/12 Chiến: "bổ sung menu chuột phải cho item bàn" (ảnh menu gốc): gộp 2 menu cũ (bàn trống/đang dùng) thành một menu theo app gốc (`Khu vực control` mnu_Opening), file `TableMapView.Menu.cs`: Mở bàn, Mở bàn từ đặt trước, Thanh toán (F11), Refresh | Chuyển bàn, Gộp bàn | Thanh toán chung, In tạm tính (mục thêm của bản viết lại) | Hủy hóa đơn. Mục không dùng được thì mờ: mở bàn khi bàn chưa có bill; các mục còn lại khi bàn đang dùng/tạm tính. "Mở bàn từ đặt trước" chưa làm (Q11, nghiệp vụ cọc) nên báo chưa hỗ trợ. Không có icon như gốc (menu chung không dùng icon). Đã chụp màn thật 2 trạng thái; chưa chạy selftest.
