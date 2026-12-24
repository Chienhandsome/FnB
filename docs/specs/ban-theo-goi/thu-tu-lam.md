# Thứ tự làm

Phiên [máy chủ và máy con](../may-chu-may-con/index.md) đang sửa giao dịch, thanh toán, kho và sau đó là `SystemConfig.cs`. Chia để hai bên không sửa cùng tệp cùng lúc.

| Đợt | Việc | Tệp chính | Điều kiện bắt đầu |
|---|---|---|---|
| 1 | Đọc `features`, `FeatureGate`, bảng gán phần; lọc menu, thanh, báo cáo, cấu hình, trang chủ, cảm ứng; chặn lệnh web; dựng lại khi đổi gói | `KivaroKey.cs`, `Licensing/*`, `Shell/*`, `ConfigViewModel.cs`, `ScreenFactory`, `QuickAccessView`, `HomeStatsService`, `RemoteOrderRouter.cs`, `MainForm.License.cs` | Chiến cho bắt đầu |
| 2 | Phần B không chạm tiền: ô tỉnh, ảnh, định lượng dễ nhập, đơn vị, thanh mặc định | `RegisterForm`, `LookupCombo`, `ProductEditDialog*`, `ImageUtil`, `TEMPLATE.FDB` | Chiến cho bắt đầu |
| 3 | Ép tắt công tắc; T1–T6; chặn voucher, thẻ, điểm, nợ ở lớp dịch vụ; trả món báo bếp | `SystemConfig.cs`, `TableService.*`, `BillAdjustService.*`, `MaterialRegenService`, `PurchaseService`, `KitchenPrintCoordinator.*` | **Đợt 1 của máy con đã lên main** |
| 4 | Link Internet | `Services/Remote/*`, màn Từ xa | Đợt 3 của máy con (họ sửa máy chủ web) |
| 5 | Nghiệm thu với máy chủ thật, chụp ảnh, bản cài mới | – | Chiến hẹn |

- **Chưa bán gói thấp trước khi xong đợt 3.** Sau đợt 1 app mới ẩn, chưa chặn hết phần tiền và kho.
- `SystemConfig.cs`: máy con sửa ở đợt 3 của họ (giữ giá trị cũ khi lỗi mạng), bên này sửa ở đợt 3 của mình. Ai lên main trước thì bên kia lấy về rồi mới sửa.
- `MainForm.*` và `RemoteOrderRouter.cs`: máy con cũng sẽ chạm. Bên này chỉ thêm lời gọi ngắn, phần thân để ở tệp mới.
- Sửa `TEMPLATE.FDB` ở đợt 2 là đổi tệp dữ liệu mẫu đi kèm bộ cài, không phải `DATA.FDB` gốc. Trình cách làm trước khi sửa.
- Mỗi đợt: build, `Test-Rules.ps1`, bấm thử trên bản chép CSDL. Selftest chỉ chạy khi Chiến đồng ý.

## Còn chưa rõ
- Cột giá vốn, nợ, điểm trong từng mẫu báo cáo và mẫu in: soát ở đợt 1.
- Các màn hệ thống có dịch vụ riêng ở cảm ứng: soát lại khi làm G3.
- Mã gói cho máy con (`clients=N`): chờ Khôi (chốt 14).
