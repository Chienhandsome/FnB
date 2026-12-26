# Brief: Chuyển sang Kivaro FnB

Spec [theo-kivaro](../specs/theo-kivaro/index.md), Chiến duyệt 24/12/2026. Cả 5 đợt đã lên main: 1 `b763fc9`, 2 `54a2552`, 3 `5d40d96`, 4 `4b8e23e`, 5 `8660fc1`. Đợt 1 agy viết, từ đợt 2 Claude viết. Chưa có khách nào nên bỏ hẳn mã KZ1.

## Đã có
- **Key, dùng thử (1):** `KivaroKey`, mốc 7 ngày lưu 3 nơi (tệp chung, HKCU, CSDL), `LicenseGate`.
- **Màn (2):** khai báo, chờ kích hoạt, dán key, khóa, nhắc hạn; desktop và cảm ứng. Khóa thì order điện thoại, KDS, TV trả 503.
- **Dữ liệu (3):** nút Xuất dữ liệu ở màn khóa; điền thông tin cửa hàng vào cấu hình còn trống.
- **Thương hiệu (4):** tên, logo, bảng màu Kivaro mặc định, nút phẳng; tiền `12,000` (gõ chấm hay phẩy vẫn là dấu thập phân); cổng 8240–8260 tự nhảy; chân hóa đơn "Powered by KIVARO"; câu lỗi bỏ chữ kỹ thuật, chi tiết ở `%LOCALAPPDATA%\Kivaro FnB\Logs`.
- **Bộ cài (5):** `installer/KivaroFnB.iss`, AppId `{E83A74E9-…}` **không bao giờ đổi**; `SafetyBackup` sao lưu trước khi nâng cấp cột và trước khi gỡ; `SingleInstance` mỗi chế độ mở một lần; app đang chạy thì không cho cài đè hoặc gỡ.
- **Màn đăng nhập theo mẫu Salon/Beauty/Nail (24/12, `f93645c`):** khung kính mờ gọn bên phải (`LoginForm.Layout.cs`, `Controls/FrostedCard.cs`), nút Thoát, bỏ thanh trên (Chiến sửa). Thử ngầm ở 125%: hai trang, báo sai mật khẩu, Thoát, Esc. Ảnh nền FnB của Chiến ở `Assets/login-bg.png` (muốn đổi ảnh thì ghi đè đúng tên này); chưa xem ở 100% và 150%.

## Đã kiểm
- Key trên bản Release đã làm rối (AC26): số liệu KV §11 đúng, bỏ qua `KIVARO_KEY_URL`/`KIVARO_KEY_XML`. Máy chủ giả đủ trạng thái (đợt 1, 2). Xuất dữ liệu đối chiếu lệch 0 trên 2 bản chép DB.
- 10 mẫu hóa đơn dựng bằng dữ liệu thật: chân hóa đơn 1 lần, tiền đúng dạng.
- Bộ cài 1.1.0: cài/gỡ sạch (`Test-Installer.ps1` ĐẠT); cài đè giữ cấu hình và CSDL; bấm Đóng hoặc sai mật khẩu thì không gỡ (AC25); đúng thì có tệp `.gbk`; mở lần hai đưa cửa sổ lên; sao lưu lỗi thì không nâng cấp cột.

## Chưa kiểm
- Máy chủ thật (KV §10 dòng 8, 9, 10, 13): cần hẹn. Chưa gọi lần nào.
- Selftest: 26/12 đạt hết (2664 đạt, 0 lỗi), xem [sua-41-loi-selftest](sua-41-loi-selftest.md).
- Cổng 8240 bận nhảy 8241 khi chạy thật (AC24, cần quyền quản trị); cài chung máy với Kivaro Bán hàng (AC15); mở lần hai khi app đang ở khay.
- Bấm tay toàn app; màn 150%; khôi phục từ bản đã xuất; dữ liệu rất lớn; KV §9 "chức năng đã tắt ẩn hẳn" chưa soát hết.

## Lưu ý
- Bản Debug (F5) không khóa. Muốn thử: đặt `KAZUKO_LICENSE_ENFORCE=1` và `KIVARO_KEY_URL`.
- Số phiên bản chỉ sửa ở `AppVersion.Number` (`Kazuko_FnB.UI/Properties/AssemblyInfo.cs`); bộ cài đọc từ exe. Xem [sua-ban-cai-1-1-1](sua-ban-cai-1-1-1.md). Bộ cài chưa có chữ ký số.
