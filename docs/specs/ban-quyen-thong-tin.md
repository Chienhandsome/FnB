# Spec: Đăng ký bản quyền và Thông tin phần mềm

- Trạng thái: **ĐÃ DUYỆT 03/12/2026** (Q1: chưa có liên hệ, hiện câu dự phòng; Q2, Q3: theo đề xuất). Đã code.
- Base: `origin/main` @ `04317ab`
- Nguồn: chụp bản chép app gốc 03/12/2026 (không bấm Cập nhật, không bấm tải mã; 3 CSDL gốc không đổi). Mã hai màn nằm trong `No1Lib.Sys` bị làm rối, không đọc được.

## Quyết định của Chiến (03/12/2026)

| # | Quyết định |
|---|---|
| B1 | Đăng ký bản quyền **chỉ làm giao diện**, chưa kích hoạt được. |
| B2 | Hết 30 ngày dùng thử **chưa chặn gì**. |
| B3 | Thông tin liên hệ ghi của **KAZUKO** (không dùng Tân An Phát). |

## App gốc (đã thấy)

- Menu TRỢ GIÚP: "Đăng ký bản quyền...", "Thông tin phần mềm". Cả hai mở hộp thoại, không mở tab.
- Hộp **Đăng ký**: tiêu đề "Đăng ký bản quyền"; "Phiên bản: 7.2.0.0", "Ngày phát hành: 20-09-2018".
  - Tab "Đăng ký bản quyền": "Mời bạn điền thông tin nhận được từ email chúng tôi gửi"; Họ và tên, Đơn vị, Mã máy + nút "Xem", Mã đăng ký + nút tải từ mạng; liên kết "Lấy thông tin từ cấu hình" (điền tên công ty vào Họ và tên, địa chỉ vào Đơn vị).
  - Tab "Mua key thế nào": "Bạn vào đường dẫn:" + website; "Hoặc liên lạc trực tiếp với chúng tôi qua:" công ty, email, Facebook, điện thoại.
  - Nút "Cập nhật", "Thoát".
- Hộp **Thông tin phần mềm**: banner "PHẦN MỀM QUẢN LÝ NHÀ HÀNG"; Phiên bản, Ngày phát hành, Phiên bản nền 1.5.0; nhóm "Thông tin đăng ký": Họ và tên / Đơn vị ("Chưa đăng ký"), Mã đăng ký ("Bạn còn 5 ngày dùng thử."), Phiên bản ("Dùng thử"), Bảo hành ("Chưa đăng ký"); liên kết "Đăng ký"; logo, "(C)TAP-2021", email, nút "Đóng".

## Bản mới

Hai mục `help.license`, `help.about` mở **hộp thoại** (đăng ký ở `ScreenFactory`, cùng kiểu "Đổi mật khẩu"). Không phân quyền. Dùng token + `ThemeManager`, không cuộn dọc ở 1366×768 / 150% DPI, nút đủ lớn để chạm.

### Hộp Đăng ký bản quyền
- Hai tab, nhãn và câu chữ như app gốc.
- **Mã máy:** nút "Xem" hiện mã của máy này, bôi chọn và chép được. Cách sinh: SHA-256 của (`MachineGuid` của Windows + serial BIOS), đổi thành 5 nhóm 5 chữ số (`12345-12345-12345-12345-12345`). **Không trùng mã máy của app gốc** (không biết thuật toán).
- "Lấy thông tin từ cấu hình": đọc `SCONFIG` `CompanyName`, `CompanyAddress` (chỉ đọc). Trống thì để trống.
- "Cập nhật": thiếu Mã đăng ký thì báo "Mời bạn nhập mã đăng ký"; có mã thì báo "Phiên bản này chưa hỗ trợ kích hoạt bản quyền." **Không lưu gì** (không CSDL, không file).
- **Bỏ nút tải mã từ mạng** (không có máy chủ).
- "Thoát", Esc: đóng.

### Hộp Thông tin phần mềm
- Banner chữ "PHẦN MỀM QUẢN LÝ NHÀ HÀNG" trên nền màu chủ đạo (không dùng ảnh, logo app gốc); tên "KAZUKO F&B".
- Phiên bản = `AssemblyFileVersion` (hiện `1.0.0.0`); Ngày phát hành = một hằng số trong mã (đề xuất: ngày làm đợt này). Bỏ "Phiên bản nền".
- Họ và tên, Đơn vị, Bảo hành: "Chưa đăng ký". Phiên bản: "Dùng thử".
- Mã đăng ký: "Bạn còn N ngày dùng thử." theo `TrialRules.DaysLeft`; N = 0 thì "Đã hết hạn dùng thử."
- Nút "Đăng ký" ở chân hộp: mở hộp Đăng ký bản quyền. "Đóng", Esc: đóng.
- Chân hộp: "(C) KAZUKO-2026", email.

### Thông tin liên hệ
Gom vào một lớp hằng số duy nhất. Dòng nào để trống thì ẩn trên cả hai hộp.

## Câu còn mở (trả lời khi duyệt)

- **Q1.** Tên công ty, website, email, Facebook, điện thoại của KAZUKO là gì? Chưa có thì tab "Mua key thế nào" chỉ ghi "Liên hệ KAZUKO để mua bản quyền."
- **Q2.** Đồng ý cách sinh mã máy ở trên?
- **Q3.** Phiên bản `1.0.0.0` và ngày phát hành đề xuất có đúng ý không?

## Không làm

Kiểm/cấp/lưu mã, chặn khi hết hạn, bản quyền máy tính bảng, đổi schema, đổi thanh trạng thái.

## Nghiệm thu

1. Hai mục menu mở đúng hộp, không còn tab "sẽ được bổ sung".
2. "Xem" ra mã đúng dạng, mở lại app vẫn cùng mã.
3. "Lấy thông tin từ cấu hình" điền đúng `CompanyName`, `CompanyAddress`.
4. "Cập nhật" báo đúng hai câu; không file hay bản ghi nào bị ghi.
5. Số ngày ở hộp Thông tin khớp thanh trạng thái.
6. Đổi bảng màu thì hai hộp đổi theo; 150% DPI không bị cắt chữ.
7. Build MSBuild đạt; mỗi file `.cs` ≤ 500 dòng, đã thêm `Compile Include`. Selftest chỉ chạy khi Chiến đồng ý.
