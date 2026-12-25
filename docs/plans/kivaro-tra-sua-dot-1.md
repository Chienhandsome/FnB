# Kế hoạch: Kivaro Trà Sữa, đợt 1 (tách vỏ, bộ cài)

Spec: [`specs/kivaro-tra-sua/tach-vo.md`](../specs/kivaro-tra-sua/tach-vo.md). Tiêu chí: A1–A6, E2. Lập 25/12/2026 trên `5026aa2`.

## Điều kiện bắt đầu
Phiên máy chủ, máy con đang làm đợt 3 (25/12), đã sửa `ServerInstaller.cs`. Chờ đợt 3 lên `main` rồi lấy base mới, dò lại bảng ở `tach-vo.md` §3 vì đợt 3 có thể thêm chỗ ghi cứng.

## Cách chọn bản (đã thử)
- Không dùng `Directory.Build.targets`: `installer/Build-Installer.ps1 -Edition TraSua` truyền `DefineConstants=TRACE;TRASUA` và thư mục đầu ra `bin\ReleaseTraSua\` (TẠM 1).
- Lệnh build truyền thêm `OutputPath=bin\ReleaseTraSua\` và `IntermediateOutputPath=obj\ReleaseTraSua\` để hai bản không lẫn tệp.
- Chỉ `AppBrand` và `AssemblyInfo` được dùng `#if TRASUA`.
- `Test-AgyScope.ps1` chặn `agy` thêm tệp cấu hình MSBuild, nên tệp `.targets` do Claude thêm.

## Các bước
| # | Việc | Ai | Xong khi |
|---|---|---|---|
| 1 | Thêm tệp `.targets`; `AppBrand` có đủ giá trị ở `tach-vo.md` §2 | Claude | Hai bản build 0 lỗi |
| 2 | Chuyển mọi chỗ ghi cứng về `AppBrand`, giá trị bản FnB giữ nguyên từng chữ | agy | Tìm trong mã không còn chỗ ghi cứng |
| 3 | Web điện thoại: tên bản điền lúc trả trang | agy | `invalid.html` hiện đúng tên từng bản |
| 4 | Ảnh nền: `Assets/tra-sua/login-bg.png`, bản trà sữa đóng gói thành `login-bg.png` | Claude | Chụp màn đăng nhập hai cỡ |
| 5 | `.iss` và `Build-Installer.ps1 -Edition`, AppId mới cho bản trà sữa | Claude | Ra hai tệp cài |
| 6 | Script thêm dữ liệu mẫu vào bản chép `TEMPLATE.FDB`: khu Tại quầy, nhóm và món mẫu, ẩn menu | Claude | Tạo dữ liệu mới bán được ngay |
| 7 | Cài cả hai bản trên một máy, chạy cùng lúc, gỡ một bản | Claude | A1, A2 |

Khai báo size, đường, đá, topping của món mẫu cần tệp `_TRASUA`, nên thêm vào dữ liệu mẫu ở đợt 2.

## Kiểm
- So bản FnB trước và sau: AppId, thư mục, registry, cổng, tên khóa, mã key phải y hệt.
- Chỉ build, không chạy selftest. Cần chạy thì hỏi Chiến trước.
