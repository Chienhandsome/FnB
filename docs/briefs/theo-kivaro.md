# Brief: Chuyển sang Kivaro FnB

24/12/2026, base `3cce3bc`. Spec [theo-kivaro](../specs/theo-kivaro/index.md): **Chiến duyệt 24/12**; đợt 1 xong (`b763fc9`), đang làm đợt 2.

- Chiến chốt: theo Kivaro toàn bộ; chưa có khách nào nên bỏ hẳn mã KZ1.
- Đã thử `KivaroKey.cs` nguyên bản với số liệu KV §11, không gọi mạng: đúng mã máy, key mẫu hợp lệ 25/12/2026 và khóa 03/02/2027, sửa 1 ký tự và sai phần mềm đều bị từ chối.
- Logo đã tải từ kivarosoft.tech vào `DONG_BO_KIVARO/logo/`; ảnh mẫu các màn ở `DONG_BO_KIVARO/man-mau/`.
- Còn: ảnh nền đăng nhập FnB (nếu có), 5 đợt code, thử máy chủ thật.
- Chưa kiểm: máy chủ `admin.kivarosoft.tech` (chưa gọi lần nào), chữ mẫu trong `TEMPLATE.FDB`.

## Đợt 1 (24/12, `b763fc9`, agy viết 1 vòng, Claude kiểm)

- Có: `KivaroKey` (theo mẫu, đổi sang Newtonsoft, ghi tệp nguyên tử, khóa liên tiến trình), `TrialStore`/`TrialRules` 7 ngày lưu 3 nơi, `LicenseGate` theo bảng trạng thái, thư mục `Kivaro FnB` thay `KAZUKO FnB`/`KazukoFnB`. Bỏ KZ1 và `tools/license`.
- Đã chạy trên DLL build, PowerShell 32-bit: AC1–4 với số liệu KV §11; máy chủ giả 127.0.0.1 đủ PENDING/ACTIVE/REVOKED/UNKNOWN, trang HTML, JSON lạ, 429, key MANUAL (12/12 đạt); mốc dùng thử và AC19 trên bản chép DB (9/9 đạt).
- Chưa kiểm: selftest mới `KivaroKeyTests` đã viết nhưng chưa chạy (chờ Chiến đồng ý); chưa bấm tay; HKCU chưa thử ghi thật.
- Bộ cài vẫn dùng tên và thư mục cũ tới đợt 5: **không phát hành bộ cài trước đó**.
- Chiến chốt 24/12: từ đợt 2 Claude tự viết code, không giao agy.
