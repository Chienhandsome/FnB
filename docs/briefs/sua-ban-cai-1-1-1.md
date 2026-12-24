# Brief: Sửa ba lỗi bản cài Kivaro FnB 1.1.1

Base `9271ddd`, 24/12/2026. Claude viết, trên nhánh `claude/sua-ban-cai-kivaro-5fc0da`; Chiến duyệt đưa vào main 24/12.

## Đã làm
- **Logo góc trên bên trái bị nhiễu:** ảnh trong `app.ico` đúng, nhưng mọi cỡ nén PNG nên .NET Framework đọc sai. Lưu lại cỡ 16–128 dạng BMP 32 bit, hình giữ nguyên; cỡ 256 vẫn PNG. Không sửa `BrandLogo`.
- **Phiên bản:** nguồn duy nhất là `AppVersion.Number` trong `AssemblyInfo.cs`. `Build-Installer.ps1` đọc số từ exe vừa build, bỏ tham số `-Version`; `.bat` không hỏi số nữa; tệp Setup ghi cả FileVersion. `AssemblyVersion` giữ 1.0.0.0 (không hiện cho khách).
- **Màu cảm ứng:** `TouchPalette` lấy màu từ bảng màu đang chọn thay cho màu app gốc ghi cứng. Bàn: xanh ngọc có khách, tím đã in tạm tính (bảng Tím Oải Hương dùng cam), trắng trống. Đỏ chỉ còn ở hủy/xóa. Màu người dùng tự đặt cho khu vực, nhóm, món vẫn được giữ.

## Đã kiểm
- Build Debug, Release; `Test-Rules.ps1` ĐẠT; chụp 36 màn cảm ứng và khung chính ở 125% bằng bản chép CSDL.
- Bộ cài 1.1.1 build được; logo và số phiên bản kiểm trên bản đã làm rối.
- Năm bảng màu còn lại: sơ đồ bàn ba trạng thái (bản đã sửa), gọi món, thanh toán, menu.

## Chưa kiểm
- Selftest (chưa xin chạy); cài thật lên máy; màn 100%, 150%; bấm tay.
- Màn báo cáo cảm ứng chưa chụp.
- Bản 1.1.1 build lúc 10:16 ngày 24/12 (trước khi sửa) trùng số với bản này: đừng gửi nhầm.
