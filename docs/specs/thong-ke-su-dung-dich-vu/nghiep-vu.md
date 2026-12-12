# Thống kê (F9): nghiệp vụ

Nguồn: `Thống kê__1f516fe7/code.cs`, `Hóa đơn nhà hàng__f3f7bb77/code.cs` (dòng 2631), `docs/deep/hoat-dong-ban-hang.md` (dòng 424, 598, N48). Truy vấn 3 lưới của gốc nằm trong cấu hình lưới lưu trong CSDL (không đọc trực tiếp được); bản cảm ứng của app mới đã dựng lại và đối chiếu (`TouchStatsRepository`), **dùng lại nguyên**.

## 1. Vào hộp (F9 hoặc nút Thống kê)

1. Kiểm quyền: phải có quyền **xem** `ThongKeTrongSuDungDichVu` (`43402cbf-c1b8-4a96-b10f-31b233925801`) **hoặc** `InLaiBill`. Thiếu cả hai thì báo "không có quyền truy cập" (như gốc nhà hàng), không mở hộp.
2. In nốt phiếu chế biến chưa in của bàn đang chọn (gốc gọi `ThucHienInCheBien(true)` trước khi mở). Cách in dùng lại `DoKitchenPrint` của màn chính.
3. Mở hộp dạng hộp thoại (modal). Đóng bằng Thoát/Esc thì không đổi gì. Chọn **Mở** thì hộp đóng với kết quả OK và trả mã hóa đơn (§5).

## 2. Bộ lọc

| Điều khiển | Quy tắc |
|---|---|
| Ngày | Mặc định ngày của máy chủ CSDL (`CURRENT_TIMESTAMP`), không phải ngày máy trạm. Đổi ngày thì tải lại cả 3 tab. |
| Tài khoản | Mặc định chính người đang đăng nhập. Có quyền **xem** "Xem thống kê của các tài khoản khác" (`6baaab2b-8d9f-4a7c-8644-d50651829421`) thì hiện ô chọn tài khoản; không có thì ẩn ô và chỉ hiện tên mình. |

Lọc dữ liệu (dùng lại `TouchStatsRepository`, tham số `userId` lấy từ ô tài khoản thay vì `session.UserId`):
- Hóa đơn và Mặt hàng: hóa đơn bán (`LOAI = 0`), `STATUS = 30`, `DATHANHTOAN = 30`, `NGAY` trọn ngày chọn, `USERTHANHTOANID` = tài khoản chọn. Mặt hàng bỏ dòng con của combo và dòng xuất vật tư.
- Thu chi: `STATUS = 30`, `NGAY` trọn ngày chọn, `USERCREATEDID` = tài khoản chọn.

## 3. Ô tổng (một công thức, ghi ở đây)

Cộng cột từng hóa đơn: TIỀN MẶT, CHUYỂN KHOẢN, THẺ (ATM), VOUCHER, THẺ TRẢ TRƯỚC, TRỪ TÍCH LŨY, CÔNG NỢ, THANH TOÁN. Từ tab Thu chi: tổng THU, tổng CHI; ô THU CHI = THU − CHI.

**TỔNG = TIỀN MẶT + THẺ + CHUYỂN KHOẢN + tổng THU − tổng CHI.** Không cộng voucher, thẻ trả trước, trừ tích lũy, công nợ (gốc cố ý như vậy, N48). Đã có sẵn `TouchStatsCalculator.ComputeSummary`; không viết lại.

Định dạng tiền: `n2` khi `SystemConfig.GiaBanLeUsd` bật, ngược lại `n0`. Giờ BẮT ĐẦU/KẾT THÚC hiển thị `HH:mm`.

## 4. Quyền "Thống kê trong Sử dụng dịch vụ"

Không có quyền **xem** `ThongKeTrongSuDungDichVu` (chỉ có `InLaiBill`) thì hộp vẫn mở nhưng:
- Ẩn khung các ô tổng, ẩn tab Mặt hàng và Thu chi, ẩn nút In báo cáo.
- Tab Đơn hàng: các cột tiền (TỔNG CỘNG, TIỀN HÀNG, KHÁCH ĐƯA, TRẢ LẠI, TIỀN THANH TOÁN, VOUCHER, THẺ TRẢ TRƯỚC, TRỪ TÍCH LŨY, TIỀN MẶT, CHUYỂN KHOẢN, THẺ, CÔNG NỢ) đưa về **0 ngay lúc đọc** (không chỉ ẩn lưới), để không lộ số qua lưới hay in.

## 5. Mở bill

Nút **Mở** bật khi có dòng được chọn ở tab Đơn hàng; double-click dòng hoặc Enter cũng là Mở. Gốc: hộp trả OK + `SelectedID`, rồi màn Sử dụng dịch vụ gọi `Reload(SelectedID)`, tức **nạp đúng bill đó vào chính màn Sử dụng dịch vụ**, bill đã thanh toán nên ở dạng chỉ xem (nút thao tác tắt, xem `IsDaThanhToan`), không sang màn Quản lý bán hàng. **Chiến chốt 12/12: làm theo gốc.**

## 6. In báo cáo

Nút **In báo cáo** (chỉ khi có quyền §4) in mẫu `STEMPLATE` có `SFORMID = 1f516fe7-3b71-4cbf-a3e8-61ad116bfa79` qua `ShiftClosingPrintCoordinator` (đã có cho cảm ứng): đổ 3 bảng (hóa đơn, mặt hàng, thu chi) cùng tham số Ngày, Tiền mặt, Trừ tích lũy, Chuyển khoản, Tiền thẻ, Voucher, Thẻ trả trước, Tổng thu, Tổng chi, Thanh toán, Tiền nợ, Tổng cộng. Dữ liệu in là dữ liệu đang hiển thị (đúng ngày và tài khoản đang chọn).
