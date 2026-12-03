# Spec: sửa ba lỗi hiển thị thấy khi soát màn 03/12

- Trạng thái: **ĐÃ IMPLEMENT** (`77b59bf`), chờ selftest cuối; issue #79. **ĐÃ DUYỆT** (Claude tự duyệt 03/12/2026, chế độ vắng mặt theo `workflow-agy.md` §10; chỉ hiển thị và in, không đổi số liệu)
- Base: `a66ef15`. Không chạy selftest từng phần (Chiến dặn: một lần khi xong toàn bộ).

## 1. Nhãn ô lọc báo cáo tự dựng
- Hiện: nhãn lấy `FILTERCONFIG.NAME`, ra `TDONHANG.DNHACUNGCAPID`.
- Gốc: nhãn là `SCOLUMN.CAPTION` của cột `FILTERCONFIG.ID` (`No1Lib.Sys` `TreeGridMg.nk1alXTi7F`: `no1Label.Text = sCOLUMNRow.CAPTION`, gọi từ `ReportRunner`). CSDL mẫu: `TDONHANG.DNHACUNGCAPID` = "Nhà cung cấp", `DKHOHANG.NAME` = "Tên kho hàng".
- Làm: `AutoReportColumnMeta` thêm `Caption` (đọc `SCOLUMN.CAPTION`); nhãn = Caption, trống thì `NAME` của FILTERCONFIG, rồi tên cột. Ghi chú lỗi bộ lọc dùng cùng nhãn.

## 2. Báo cáo tự dựng in tràn khổ
- Nguyên nhân: `Printing/AutoReportPrintBuilder.cs` ghi `PaperWidth`, `PaperHeight` rồi mới ghi `Landscape="true"`; FastReport đổi chỗ rộng/cao khi đặt `Landscape`, nên trang thành khổ dọc còn cột chia theo khổ ngang.
- Làm: ghi `Landscape` trước `PaperWidth`/`PaperHeight`. Trang ngang phải là 297×210 mm, lề 10 mm.

## 3. Màn hình ở tỉ lệ 125% và cột nút Sử dụng dịch vụ
- Nguyên nhân 125%: `App.config` không khai `DpiAwareness` nên `Control.DeviceDpi` luôn là 96, mọi hệ số `s` bằng 1 trong khi chữ phóng 125% (đo bằng exe thử cùng manifest: thiếu khai 96, có khai 120).
- Làm: thêm vào `App.config` mục `System.Windows.Forms.ApplicationConfigurationSection` với `DpiAwareness` = `system` (khớp `app.manifest`: theo DPI hệ thống), kèm `configSections` nếu cần.
- Ảnh hưởng toàn app: ở 100% không đổi; ở 125%/150% bố cục giãn theo đúng thiết kế.
- Cột nút giữa của Sử dụng dịch vụ (`ServiceOrderView*.cs`): chiều cao không đủ thì xếp hai cột thay vì cuộn; không bao giờ có thanh cuộn ngang, chữ nút không bị cắt. Nút nào ẩn vì quyền thì không chừa chỗ. Đủ cao thì một cột như cũ.
- Cùng quy tắc không cuộn ngang cho cột nút của Quản lý bán hàng nếu đang có thanh cuộn ngang.
- Không đổi thứ tự nút, luật bật/tắt, quyền, nghiệp vụ.
- Bổ sung khi làm (TẠM, Claude chốt 03/12): vùng chia hẹp hơn 1500 (đơn vị 96 DPI) thì sơ đồ bàn rộng 300 thay vì 30%.

## Tiêu chí nghiệm thu
- [x] Báo cáo "Danh sách phiếu nhập kho theo nhà cung cấp": nhãn lọc là "Ngày", "Nhà cung cấp"…; không nhãn nào chứa dấu `.` dạng `BẢNG.CỘT`.
- [x] Cùng báo cáo: mọi cột nằm trong trang ngang.
- [x] Sử dụng dịch vụ 1366×640 ở 96 DPI, tài khoản admin: mọi nút cột giữa thấy đủ, không thanh cuộn ngang.
- [x] Ở 120 DPI: `DeviceDpi` = 120; nhãn đầu màn Sử dụng dịch vụ không ngắt giữa chữ; không hộp thoại nào lớn hơn vùng làm việc 1920×1032.
- [x] Build không lỗi, không thêm cảnh báo; mỗi file `.cs` không quá 500 dòng.
- [ ] Có ca selftest cho nhãn lọc, thuộc tính trang in và cột nút (đã viết `SelfTest.Display0312.cs`, chưa chạy; chạy ở lần selftest cuối).
