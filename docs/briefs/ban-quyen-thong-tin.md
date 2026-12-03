# Brief: Đăng ký bản quyền + Thông tin phần mềm

- Spec: `docs/specs/ban-quyen-thong-tin.md` (đã duyệt 03/12/2026). Base `04317ab`. Đã commit trên `main`, **chưa push**.
- Đã làm: `Dialogs/LicenseDialog.cs`, `Dialogs/AboutDialog.cs`, đăng ký `help.license`/`help.about` ở `ScreenFactory`; `Infrastructure/MachineCode.cs`, `ProductInfo.cs` (thêm tham chiếu `System.Management`).
- Chỉ giao diện: "Cập nhật" không lưu gì; hết hạn không chặn.
- Đã kiểm: MSBuild đạt; ảnh `--render-screen` bảng màu Mặc định (mã máy ra giống nhau qua hai lần chạy, lấy thông tin từ bản chép DB).
- Chưa kiểm: bấm tay từ menu, hai câu báo của "Cập nhật", nút "Đăng ký", Esc, đổi bảng màu, 150% DPI, 1366×768. Selftest không chạy.
- Còn: thông tin liên hệ KAZUKO (điền `ProductInfo.cs`); `ScreenFactory.cs` đã chạm 500 dòng, mục sau phải đặt ở file partial khác.
