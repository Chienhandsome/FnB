# Nghiệp vụ

## 1. Key
- Dùng `KivaroKey.cs`, đặt ở `Kazuko_FnB.Services/Licensing/`, `product = KIVARO-FNB`, tên `Kivaro FnB`, thư mục `C:\ProgramData\Kivaro FnB`. Phiên bản gửi đi = `Application.ProductVersion`.
- Giữ nguyên địa chỉ máy chủ, khóa công khai, cách tính mã máy, định dạng key và 6 bước kiểm (KV §2–§4).
- Khóa bí mật chỉ ở máy chủ. Không đưa vào repo, app hay bộ cài.
- Bản Debug đổi máy chủ và khóa bằng `KIVARO_KEY_URL`, `KIVARO_KEY_XML`. Bản Release bỏ qua hai biến này.

Sửa so với mã mẫu (không đổi cách hoạt động):
- `Current()` bắt thêm `UnauthorizedAccessException`: không đọc được tệp thì coi như chưa có key, không văng app.
- Bản desktop và cảm ứng có thể mở cùng lúc: ghi `kivaro.lic`, `kivaro-online.json` qua tệp tạm rồi thay, có khóa liên tiến trình.

Bỏ: `LicenseCodec`, `LicenseKeys`, `LicenseStore`, `MachineCode` cũ, `tools/license/`, hai hộp đăng ký cũ.

## 2. Trạng thái của app
Xét theo thứ tự, dừng ở dòng đúng đầu tiên:

| # | Điều kiện | Kết quả |
|---|---|---|
| 1 | `KeyInfo.Valid` | Dùng bình thường |
| 2 | `KeyInfo.Locked` (chủ khóa, mất mạng quá 30 ngày, ngày máy sai) | **Khóa**, kể cả còn ngày thử |
| 3 | Còn ngày dùng thử | Dùng đủ chức năng |
| 4 | Còn lại | **Khóa** |

- Xét khi: mở app, đăng nhập xong, sau mỗi lần hỏi máy chủ, sang ngày mới.
- `LicenseGate.IsBlocked` giữ lại làm lớp chặn thứ hai ở `Services`, đổi nguồn sang bảng trên. Các chỗ đang gọi giữ nguyên.
- Bản Debug mặc định không khóa; `KAZUKO_LICENSE_ENFORCE=1` để thử.

## 3. Khi đang bán mà bị khóa
Theo KV: khóa cả màn hình, không ngoại lệ cho bàn đang mở.
- Màn khóa phủ lên trên, không đóng các cửa sổ bên dưới. Mở khóa thì về đúng chỗ đang làm, chữ đang gõ còn nguyên.
- Không cắt ngang lúc đang ghi CSDL: chờ thao tác đó xong rồi mới phủ.
- Dừng nhận order điện thoại, KDS, TV, màn hình phụ, đơn AppFood, hóa đơn điện tử tự động. Mở khóa thì chạy lại.
- Dữ liệu và bàn đang mở giữ nguyên.

Ví dụ: 19:00 chủ khóa key, quán còn 3 bàn chưa thu. Khoảng 19:10 màn hình khóa, 3 bàn chưa thanh toán được trên app. Chủ mở lại lúc 19:20, khoảng 15 giây sau app tự mở, 3 bàn còn đủ món.

## 4. Hỏi máy chủ
- Nhịp theo KV §2: màn chờ 10 giây, màn khóa 15 giây, chưa kích hoạt 5 phút, đã kích hoạt 10 phút.
- Chạy nền, mỗi lúc một lượt; lượt trước chưa xong thì bỏ lượt sau.
- Chưa khai báo và chưa có key thì không hỏi.
- Mất mạng, trang lạ, trạng thái lạ: không đụng key đang có.
- `UNKNOWN`: hiện lại màn khai báo; key còn hợp lệ thì vẫn dùng.

## 5. Dùng thử
- 7 ngày theo ngày lịch, từ lần đăng nhập thành công đầu tiên. Đăng nhập lần đầu 24/12: ngày 24 còn 7 ngày, ngày 30 còn 1 ngày, ngày 31 khóa.
- Mốc bắt đầu và ngày dùng gần nhất lưu 3 nơi: `C:\ProgramData\Kivaro FnB`, `HKCU\Software\Kivaro FnB`, và một dòng ẩn trong bảng `SCONFIG` của `DATA.FDB` (thêm dòng dữ liệu, không đổi cấu trúc; `CAPTION` rỗng nên không hiện ở màn Cấu hình).
- Lấy mốc **sớm nhất**, ngày dùng gần nhất **trễ nhất**, rồi ghi bù nơi thiếu. Hôm nay = max(ngày máy, ngày dùng gần nhất).
- Tạo CSDL mới, đổi CSDL, gỡ cài lại, lùi ngày: không thêm ngày.
- Hệ quả: chép CSDL đã hết thử sang máy khác thì máy đó cũng hết thử.
- `TEMPLATE.FDB` không được chứa mốc này.
- Dữ liệu dùng thử 30 ngày cũ (`InstallDate`) bỏ, không đọc.

## 6. Khai báo
- Ô, bắt buộc, giới hạn: đúng bảng KV §7. Mã số thuế gõ có dấu gạch hoặc khoảng trắng thì bỏ đi trước khi kiểm và gửi.
- Tra VietQR sau 0.6 giây ngừng gõ, gửi **toàn bộ** mã số thuế (khác `TaxCodeLookupService` hiện chỉ nhận 10 số và cắt 10 số đầu). Thêm hàm riêng, không đổi hành vi màn Nhà cung cấp.
- Tỉnh lấy từ địa chỉ tra được, khớp 34 tên của KV; không khớp thì để trống cho khách chọn.
- Hiện sau lần đăng nhập đầu tiên khi chưa khai báo và chưa có key. "Để sau": mỗi ngày nhắc một lần.

## 7. Đổ vào cấu hình
Chạy sau khi gửi thành công, và ở lần đăng nhập sau nếu người đang dùng không có quyền sửa cấu hình.

| Khai báo | `SCONFIG` |
|---|---|
| Tên cửa hàng | `CompanyName` |
| Địa chỉ + ", " + tỉnh | `CompanyAddress` |
| Điện thoại | `CompanyPhone` |
| Email | `CompanyEmail` |
| Mã số thuế | `CompanyTaxCode`, dòng ẩn như §5 |

- Chỉ điền ô trống hoặc đang là chữ mẫu của dữ liệu trắng. Danh sách chữ mẫu lấy từ `TEMPLATE.FDB` thật khi làm, không đoán.
- Mã số thuế dùng để điền sẵn khi tạo cấu hình hóa đơn điện tử mới, nếu ô đang trống.
- Không in mã số thuế **của cửa hàng** lên hóa đơn giấy và đầu báo cáo.
- Ô có sẵn ghi bằng lệnh của màn Cấu hình, có lưu vết. Dòng ẩn mới cần thêm lệnh INSERT: `ConfigRepository` hiện chỉ UPDATE.

## 8. Xuất dữ liệu ở màn khóa
- Hỏi tài khoản và mật khẩu, phải là quản trị của CSDL đang chọn. Sai thì không xuất.
- Ra `Desktop\Kivaro FnB - Du lieu yyyy-MM-dd HHmm\`:
  - Bản sao `DATA.FDB` và các tệp phụ (`_HDDT`, `_TRAM`, `_APPFOOD`) bằng chức năng sao lưu sẵn có.
  - Excel: hàng hóa, khách hàng, nhà cung cấp, tồn kho, công nợ, hóa đơn (đầu phiếu và chi tiết), thu chi, bàn và khu vực, đặt bàn.
- Số tồn kho, công nợ lấy từ đúng hàm của báo cáo hiện có, không viết công thức mới.
- Chạy nền, có tiến độ. Lỗi một tệp thì báo rõ tệp nào, không báo "xong".
