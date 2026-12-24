# Đợt 1: đọc gói, ẩn và chặn ở giao diện

Base khi viết: `008f911`. Đợt này **không sửa** `SystemConfig.cs`, `TableService.*`, `BillAdjustService.*`, thanh toán, kho (thuộc đợt 3).

## 1. Tệp mới
| Tệp | Việc |
|---|---|
| `Services/Licensing/FeatureGate.cs` | `Has(part)`, `HasAll(parts)`, `RequireMessage`, sự kiện `Changed` |
| `Services/Licensing/FeatureMap.cs` | Bảng tĩnh: mã menu, mã báo cáo, tên công tắc → phần |
| `UI/MainForm.Features.cs` | Dựng lại menu, thanh, trang chủ; đóng tab; tắt màn phụ |

- Gán theo **mã** (`SMENU.ID`, `SREPORT.ID`), không theo tên. Đã so `DATA.fdb` với `TEMPLATE.FDB`: mã trùng nhau, tên có chỗ khác.
- Mục có mã lạ (khách tự thêm báo cáo) coi là Cơ bản.
- Mục cần hai phần (công nợ nhà cung cấp) phải có đủ cả hai.

## 2. Tệp sửa
| Tệp | Sửa |
|---|---|
| `KivaroKey.cs` | Thêm `Features`, `Allows`; gán khi key hợp lệ |
| `LicenseGate.cs` | Báo cho `FeatureGate` sau mỗi lần nạp lại key |
| `MainMenuBuilder.cs`, `ExtraMenu.cs`, `ReportMenuTreeBuilder.cs` | Lọc theo phần, cạnh chỗ lọc quyền. Nhóm rỗng tự mất |
| `ScreenFactory.cs` | Chặn ở cửa vào chung, hiện câu báo |
| `Touch/*` | Nút Tồn kho; hộp chọn mở thẳng màn |
| `QuickAccessView.cs`, `HomeStatsService.cs` | Bỏ ô và bỏ truy vấn |
| `ConfigViewModel.cs`, `ConfigDialog` | Bỏ mục và tab của phần chưa có |
| `RemoteOrderRouter.cs` | Một chỗ kiểm `/kds`, `/cd`, `/tv` |
| `MainForm.cs` | `_model` bỏ `readonly`, tách đoạn dựng menu thành hàm |
| `MainForm.CustomerDisplay.cs`, `TouchModeRunner.cs`, `EInvoiceAutoQueue`, `AppFoodPoller` | Thêm điều kiện phần |

`QuickAccessView.cs` (443 dòng), `MainForm.cs` (463), `ScreenFactory.cs` (499), `RemoteOrderRouter.cs` (479) đã sát 500 dòng: phần thêm để ở tệp partial mới.

## 3. Thứ tự làm
1. Key và `FeatureGate`, kèm bảng gán.
2. Menu, báo cáo, cửa mở màn, cảm ứng.
3. Trang chủ, cấu hình hệ thống.
4. Lệnh web và việc nền.
5. Nhận gói mới khi đang mở app.

## 4. Kiểm
- Build 0 lỗi, `Test-Rules.ps1` đạt.
- Mở app Debug với khóa thử và `KAZUKO_LICENSE_ENFORCE=1` trên bản chép CSDL, đủ 3 gói và gói Cơ bản + `KHO`. Chụp menu, trang chủ, báo cáo, cấu hình, cảm ứng.
- Nghiệm thu đợt này: G1, G2, G3, G5, G6, G14 (phần giao diện), G15, G17. G4 và G7–G13 thuộc đợt 3.
- Key thử ký bằng cặp khóa thử tự tạo, để ngoài repo. Không dùng, không xin khóa bí mật thật.
- Selftest: không chạy nếu Chiến chưa đồng ý.

## 5. Rủi ro
- Dựng lại menu khi app đang mở là chỗ dễ lỗi nhất: phím tắt, huy hiệu AppFood, HĐĐT đang gắn vào menu cũ.
- `MainForm.*`, `RemoteOrderRouter.cs`: phiên máy con sẽ chạm ở đợt 3 của họ. Lấy main mới trước khi bắt đầu và trước khi giao.
