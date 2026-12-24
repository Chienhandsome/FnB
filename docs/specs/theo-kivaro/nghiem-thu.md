# Nghiệm thu và kế hoạch

## 1. Tiêu chí
AC1–AC15 = 15 dòng ở KV §10, giữ nguyên cách thử và kết quả. Dòng AC4 thử bằng key mẫu Karaoke đưa vào FnB.

Thêm cho FnB:
- [ ] AC16: đang gõ món thì bị khóa; mở khóa xong, bàn và chữ đang gõ còn nguyên.
- [ ] AC17: khi khóa, điện thoại order, KDS, TV không dùng được; mở khóa thì dùng lại.
- [ ] AC18: bản cảm ứng có đủ khai báo, chờ, dán key, màn khóa.
- [ ] AC19: tạo CSDL mới khi còn 2 ngày thử: vẫn còn 2 ngày.
- [ ] AC20: ô cấu hình đã có chữ không bị đè; nhân viên thường gửi khai báo thì chờ quản trị đăng nhập mới điền.
- [ ] AC21: máy chủ giả trả trang HTML, mã 429, trạng thái lạ: key không đổi; 429 hiện câu của máy chủ.
- [ ] AC22: không còn chữ KAZUKO ở màn hình, trang web, bản in, bộ cài.
- [ ] AC23: hóa đơn giấy và đầu báo cáo không có mã số thuế cửa hàng.
- [ ] AC24: 8240 đang bận thì chạy ở 8241, mã QR đúng cổng.
- [ ] AC25: gỡ với sai mật khẩu quản trị thì không gỡ.
- [ ] AC26: bản Release không nhận `KIVARO_KEY_URL`, `KIVARO_KEY_XML`; key vẫn kiểm đúng sau khi làm rối mã.

Đã thử 24/12/2026 trên `KivaroKey.cs` nguyên bản, không gọi mạng: AC1–AC4 đúng. Phải thử lại sau khi đưa vào app.

## 2. Cách thử
- Dùng máy chủ giả trên máy dev. **Không gửi khai báo thử lên máy chủ thật.**
- AC8, 9, 10, 13 làm một lần cuối với máy chủ thật, hẹn trước với Chiến.
- Mặc định chỉ build và bấm tay; selftest phải hỏi Chiến trước. Chỗ chưa chạy ghi "chưa kiểm".

## 3. Kế hoạch
Theo thứ tự KV §0. Mỗi đợt là một chức năng riêng: `agy` viết, Claude kiểm.

| Đợt | Việc | Chỗ chạm chính |
|---|---|---|
| 1 | Key, dùng thử, trạng thái, máy chủ giả; thư mục mới | `Services/Licensing`, `TrialRules`, `AppPaths`, `Infrastructure`, `ConfigRepository` |
| 2 | Khai báo, chờ, dán key, màn khóa, nhắc hạn; bản cảm ứng | `AppStartFlow`, `TouchModeRunner`, `MainForm`, `LicenseDialog`, `TouchLicenseForm`, máy chủ order |
| 3 | Xuất dữ liệu, đổ cấu hình | dịch vụ mới, `ConfigRepository`, cấu hình hóa đơn điện tử |
| 4 | Thương hiệu, bảng màu, bỏ chuyển sắc, cổng, soát KV §9 | `ProductInfo`, `Theme/`, các form, `WebApp/`, mẫu in |
| 5 | Bộ cài, gỡ, sao lưu trước nâng cấp | `installer/`, `MainDbUpgradeStep`, `tools/check`, `tools/release` |

Không phát hành bộ cài giữa chừng: chỉ ra bản khi xong đợt 5.

Không đổi schema. `SCONFIG` chỉ thêm dòng dữ liệu.

## 4. Rủi ro
- Khóa cả màn hình giữa giờ bán là theo KV, nhưng quán không thu tiền các bàn đang mở được cho tới khi chủ mở lại.
- Chữ trắng trên `#2E9EA4` có tương phản khoảng 3.2:1, trên dải đầu `#85CED1` còn thấp hơn; mức bảng màu hiện phải đạt là 4.5:1. Nút dùng chữ tối trên `#85CED1` như ảnh mẫu nên không vướng; chữ trắng chỉ dùng cho tiêu đề to, đậm. Phép kiểm tương phản cần ngoại lệ cho bảng Kivaro.
- Khách biết kỹ thuật vẫn có thể xóa cả 3 nơi lưu mốc dùng thử hoặc sửa app; không chống tuyệt đối.
- `LoginForm.cs` đang có sửa đổi chưa commit của Chiến và đã quá 500 dòng: đợt 2 và 4 không được đè.
- Quyền phát hành FastReport, Aspose.Cells, Krypton chưa xác nhận ([brief bộ cài](../../briefs/bo-cai-dat.md)); Aspose chưa có license thì Excel xuất ra có thể bị đóng dấu.

## 5. Cần Chiến
- Ảnh nền đăng nhập riêng cho Kivaro FnB (không bắt buộc): chưa có thì dùng màu trơn kèm logo.
- Hẹn lúc thử với máy chủ thật, sau đợt 3.
