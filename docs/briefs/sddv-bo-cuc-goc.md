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
