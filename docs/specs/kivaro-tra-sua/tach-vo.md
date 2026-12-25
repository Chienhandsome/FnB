# Tách vỏ

## 1. Chọn bản lúc build
- Bản nào được quyết định **lúc build**, không đọc từ tệp cấu hình, để khách không tự đổi bản được. Mặc định là FnB: F5 và lệnh build cũ không đổi.
- Mọi khác biệt về tên, mã, thư mục, cổng nằm ở **một lớp** `AppBrand` (`Kazuko_FnB.Domain`). Nơi khác chỉ đọc từ đó, không tự kiểm tra bản và không ghi cứng "Kivaro FnB".
- Tính năng trà sữa (hộp chọn ly, tem ly, đơn tại quầy) chỉ bật ở bản trà sữa.

## 2. Bảng giá trị
| | Kivaro FnB (giữ nguyên) | Kivaro Trà Sữa |
|---|---|---|
| Tên hiện cho khách | Kivaro FnB | Kivaro Trà Sữa |
| Mã key | `KIVARO-FNB` | `KIVARO-TRASUA` |
| Tên thư mục và khóa registry | `Kivaro FnB` | `Kivaro Tra Sua` |
| Cổng điện thoại, Wi-Fi | 8240–8260 | 8330–8350 |
| Khóa chống mở hai lần | `KivaroFnB-…` | `KivaroTraSua-…` |
| AppId bộ cài | `{E83A74E9-…}` | mã mới, đã phát hành thì không bao giờ đổi |
| Tệp bộ cài | `KivaroFnB-Setup-x.y.z.exe` | `KivaroTraSua-Setup-x.y.z.exe` |

- Tên thư mục không dấu, vì đường dẫn CSDL đi qua Firebird bản cũ, tránh rủi ro với chữ có dấu.
- Cổng 8330–8350 tránh các dải đã có chủ trong `DONG_BO_KIVARO.md` §1 (cao nhất hiện là 8300–8320).
- Số phiên bản dùng chung một nguồn cho cả hai bản. Tên tệp exe giữ `Kazuko_FnB.exe`.

## 3. Chỗ đang ghi cứng, phải chuyển về `AppBrand`
| Nhóm | Tệp |
|---|---|
| Thư mục dữ liệu, cấu hình | `AppPaths`, `AppSettings`, `KitchenPrintRules` |
| Key, dùng thử | `LicenseUi`, `KivaroKey` (tên khóa chung), `TrialStore`, `LicenseReminders`, `RegistrationRules`, `ShopDataExport` |
| Mở một lần | `SingleInstance` |
| Web điện thoại | `RemoteOrderSettings` (cổng), `RemoteOrderRouter.Helpers`, `WebApp/invalid.html` |
| Máy chủ dữ liệu | `ServerInstaller` (dịch vụ, tường lửa, thư mục), `ServerModeStore` |
| Thông tin exe | `AssemblyInfo` |
| Bộ cài, công cụ | `KivaroFnB.iss`, `Vietnamese.isl`, `Build-Installer.ps1`, `Test-Installer.ps1` |

`KivaroKey.cs` là tệp dùng chung với các phần mềm Kivaro khác: chỉ sửa phần tên khóa, báo lại cho bên giữ bản gốc.

## 4. Hình ảnh
- Ảnh nền đăng nhập lấy từ `img/login-bg-tra-sua.png`, khi đóng gói mang tên `login-bg.png`. Cùng cỡ 1672 × 941 với ảnh FnB nên khung đăng nhập bên phải giữ nguyên.
- Khung đăng nhập nằm đè lên phần màn hình máy tính trong ảnh, chữ "TRÀ SỮA" bên trái phải còn nguyên. Kiểm ở 1366×768 và 1920×1080.
- Logo, biểu tượng và bảng màu Kivaro giữ như FnB. Có biểu tượng riêng thì thay sau.

## 5. Bộ cài
- `Build-Installer.ps1 -Edition TraSua` ra bộ cài trà sữa; không truyền thì ra FnB như hiện nay. Hai bản build ra hai thư mục khác nhau, không lẫn tệp.
- Một tệp `.iss` dùng cho cả hai, các giá trị ở §2 truyền vào. Bản FnB build ra phải giữ nguyên AppId, thư mục và lối tắt.
- Lối tắt: "Kivaro Trà Sữa" (quản lý) và "Kivaro Trà Sữa Bán hàng" (cảm ứng).

## 6. Dữ liệu mẫu
Tệp mẫu không nằm trong git. Bước đóng gói chép `TEMPLATE.FDB`, rồi chạy một script có trong repo để thêm vào **bản chép**:
- Khu vực "Tại quầy" với 30 chỗ "Quầy 01" đến "Quầy 30" ([nghiep-vu.md](nghiep-vu.md) §7).
- Nhóm Trà sữa, Trà trái cây, Topping và vài món mẫu có size, giá, đường, đá, topping.
- Menu: ẩn Đặt bàn, Báo giá, Khách đặt hàng (giữ Sơ đồ bàn), bằng cách tắt dòng menu trong dữ liệu mẫu, không sửa mã.

Script chỉ thêm và sửa nội dung, không đổi cấu trúc. Không đụng `POS TAP/`.
