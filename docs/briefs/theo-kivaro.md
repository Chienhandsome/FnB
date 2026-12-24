# Brief: Chuyển sang Kivaro FnB

24/12/2026, base `3cce3bc`. Spec [theo-kivaro](../specs/theo-kivaro/index.md): **Chiến duyệt 24/12**; đợt 1 (`b763fc9`), 2 (`54a2552`), 3 (`5d40d96`) đã lên main; dừng chờ hẹn thử máy chủ thật.

- Chiến chốt: theo Kivaro toàn bộ; chưa có khách nào nên bỏ hẳn mã KZ1.
- Đã thử `KivaroKey.cs` nguyên bản với số liệu KV §11, không gọi mạng: đúng mã máy, key mẫu hợp lệ 25/12/2026 và khóa 03/02/2027, sửa 1 ký tự và sai phần mềm đều bị từ chối.
- Logo đã tải từ kivarosoft.tech vào `DONG_BO_KIVARO/logo/`; ảnh mẫu các màn ở `DONG_BO_KIVARO/man-mau/`.
- Còn: ảnh nền đăng nhập FnB (nếu có), đợt 4 và 5, thử máy chủ thật (dòng 8, 9, 10, 13 của KV §10).
- Chưa kiểm: máy chủ `admin.kivarosoft.tech` (chưa gọi lần nào).

## Đợt 1 (24/12, `b763fc9`, agy viết 1 vòng, Claude kiểm)

- Có: `KivaroKey` (theo mẫu, đổi sang Newtonsoft, ghi tệp nguyên tử, khóa liên tiến trình), `TrialStore`/`TrialRules` 7 ngày lưu 3 nơi, `LicenseGate` theo bảng trạng thái, thư mục `Kivaro FnB` thay `KAZUKO FnB`/`KazukoFnB`. Bỏ KZ1 và `tools/license`.
- Đã chạy trên DLL build, PowerShell 32-bit: AC1–4 với số liệu KV §11; máy chủ giả 127.0.0.1 đủ PENDING/ACTIVE/REVOKED/UNKNOWN, trang HTML, JSON lạ, 429, key MANUAL (12/12 đạt); mốc dùng thử và AC19 trên bản chép DB (9/9 đạt).
- Chưa kiểm: selftest mới `KivaroKeyTests` đã viết nhưng chưa chạy (chờ Chiến đồng ý); chưa bấm tay; HKCU chưa thử ghi thật.
- Bộ cài vẫn dùng tên và thư mục cũ tới đợt 5: **không phát hành bộ cài trước đó**.
- Chiến chốt 24/12: từ đợt 2 Claude tự viết code, không giao agy.

## Đợt 2 (24/12, `54a2552`, Claude viết)

- Có: màn khai báo, chờ kích hoạt, dán key, màn khóa, nhắc hạn (desktop và cảm ứng); khóa thì order điện thoại, KDS, TV trả 503. Đang sao lưu, khôi phục, tính lại giá thì chờ xong mới khóa (`IBusyForm`).
- Đã chạy bằng máy chủ giả: khai báo, chờ, kích hoạt, khóa, mở khóa, chữ đang gõ còn nguyên; đã xem ảnh các màn.
- Bản Debug (F5) không khóa, không nhắc. Muốn thử: đặt `KAZUKO_LICENSE_ENFORCE=1` và `KIVARO_KEY_URL`.

## Đợt 3 (24/12, `5d40d96`, Claude viết)

- Có: nút Xuất dữ liệu ở màn khóa (bản sao `.gbk` kèm tệp phụ, 9 tệp Excel); điền thông tin cửa hàng vào ô cấu hình còn trống hoặc còn chữ mẫu; mã số thuế ở dòng ẩn, điền sẵn khi tạo cấu hình HĐĐT.
- Đối chiếu trên 2 bản chép DB: tồn kho, công nợ, hóa đơn (đầu phiếu, chi tiết), thu chi lệch 0. Sai mật khẩu hoặc không phải quản trị thì không xuất; hỏng một tệp thì báo tên tệp.
- Chưa kiểm: selftest (`KivaroKeyTests`, `RegistrationTests`, `ShopInfoTests`); bấm tay nút Xuất và ô mã số thuế HĐĐT; Chọn dữ liệu rồi mở lại app; nhắc hằng ngày; màn 150%; khôi phục lại từ bản sao đã xuất; dữ liệu rất lớn.
