# AppFood P2a: ShopeeFood, đọc đơn từ trang quản lý (không chính thức)

- Trạng thái: **ĐÃ DUYỆT 06/12/2026**. Chưa code; bước đầu là quan sát trang ShopeeFood (§6), cần người có tài khoản. **10/12: Chiến chưa có tài khoản, gác lại.**
- Nằm trong P2 của [`index.md`](index.md). Dùng khung P1 đã có (`IAppFoodProvider`, `AF_*`, màn AppFood), không sửa khung.

## 1. Bối cảnh

Sếp xác nhận (06/12/2026): hãng không đưa tài liệu API cho phần mềm bên ngoài, cách làm hiện tại là "quét" từ trang/app quản lý của quán. Chưa có quán thử, chưa có tài khoản ShopeeFood, **chưa ai xem trang quản lý thật**. Vì vậy spec này chỉ chốt phạm vi, an toàn và cách kiểm; **cách gọi cụ thể (địa chỉ, tên trường) chưa biết và không được đoán**, phải ghi lại từ lần quan sát đầu tiên (§6).

## 2. Mục tiêu và phạm vi

Làm: **nhúng trang quản lý đơn của ShopeeFood vào tab AppFood** (ô "ShopeeFood", trình duyệt nhúng) để nhân viên **bấm nhận đơn ngay trong app mình** bằng nút của Shopee, và **đọc** đơn từ chính trang đó về danh sách AppFood với nguồn "Hãng". Nhân viên vẫn tự Xác nhận/chuẩn bị/hoàn tất trong phần mềm. Phần mềm **không tự bấm** gì trên Shopee.

KHÔNG làm (P2a): phần mềm tự nhận/từ chối/hủy đơn trên Shopee (chỉ người bấm, trong ô nhúng); đồng bộ thực đơn, giá, hết món; đối soát; bill/kho/công nợ (chờ Q3); vượt CAPTCHA, OTP hay xác thực thiết bị; chạy nền khi chưa ai đăng nhập.

Lý do: người là bên bấm trên Shopee, phần mềm chỉ đọc; hỏng thì quán chỉ mất việc đơn tự về danh sách (vẫn nhận ở ô nhúng và nhập tay), không mất đơn hay bị gán nhầm trạng thái.

**Điều kiện:** hướng nhúng chỉ làm được nếu ShopeeFood có **trang web** cho quán nhận đơn. Nếu chỉ có app điện thoại thì không nhúng được, spec phải đổi (§6 bước 1 kiểm điều này đầu tiên).

## 3. Luồng

1. Tab AppFood có ô **"ShopeeFood"** (trình duyệt nhúng, bố trí cạnh danh sách đơn; chọn xem ô nhúng hoặc chia đôi màn). Lần đầu, admin bấm "Kết nối ShopeeFood" ở tab Cấu hình, ô nhúng mở trang đăng nhập của hãng; **người dùng tự đăng nhập** ngay trong ô (mật khẩu, OTP, CAPTCHA do người làm). Phần mềm **không nhận, không lưu mật khẩu**.
2. Sau khi đăng nhập, phần mềm giữ **phiên** (cookie/token do hãng cấp) mã hóa DPAPI `LocalMachine` giống HĐĐT, lưu trong `AF_KETNOI` (thêm cột bí mật bằng bản nâng cấp phiên bản 2 của file `_APPFOOD.FDB`).
3. **Nhân viên bấm nhận đơn trong ô nhúng** (nút của Shopee). `ShopeeFoodProvider.GetNewOrders()` đọc đơn từ cùng phiên theo chu kỳ (mặc định 30 giây, cấu hình 15–120, giãn cách ngẫu nhiên), đổi dữ liệu hãng sang `AppFoodOrder` (§4), lưu qua `AppFoodService` (chống trùng theo (nền tảng, mã đơn hãng) đã có). Cách đọc (từ nội dung trang hay từ các lệnh gọi của trang) chốt sau quan sát §6.
4. Phiên hết hạn hoặc bị hãng từ chối: ngừng quét, hiện cảnh báo đỏ trên màn AppFood và mục menu, **không tự đăng nhập lại**; người dùng đăng nhập lại ngay trong ô nhúng. Ô nhúng vẫn dùng được để nhận đơn kể cả khi phần đọc đơn về danh sách bị hỏng.
5. Dữ liệu duyệt web của ô nhúng (cookie, bộ nhớ đệm) nằm trong thư mục riêng của app, mã hóa/ACL theo người dùng Windows, xóa được bằng nút "Ngắt kết nối".

## 4. Chuyển đổi dữ liệu

- Mã đơn hãng, mã ngắn, giờ nhận, giờ hẹn, khách, điện thoại, địa chỉ, ghi chú, dòng món (tên, mã món hãng, số lượng, đơn giá, topping), phí ship, giảm giá hãng, hoa hồng, tổng hãng thu hộ: lấy đúng số hãng trả, **không tính lại, không làm tròn**.
- Giữ nguyên dữ liệu gốc trong `AF_DONHANG.DULIEUGOC` để đối chiếu khi hãng đổi định dạng. Ẩn thông tin nhạy cảm (token, cookie) khỏi dữ liệu gốc và nhật ký.
- Trạng thái: đơn mới trên hãng thành **Mới**. Trạng thái khác của hãng (đã nhận, hủy bởi khách...) chỉ ghi vào nhật ký, không tự đổi trạng thái trong phần mềm ở P2a, trừ **đơn hãng/khách hủy** thì đánh dấu để nhân viên thấy (đề xuất: chuyển Hủy, bên hủy "Hãng"/"Khách", có lý do nếu hãng cho).
- Thiếu hoặc lạ trường bắt buộc (mã đơn, dòng món): **không lưu đơn**, ghi nhật ký "định dạng lạ" kèm dữ liệu gốc đã làm sạch, hiện cảnh báo để báo Chiến. Không lưu đơn thiếu.

## 5. An toàn và tuân thủ

- Quán tự chịu trách nhiệm dùng tài khoản của mình; màn Cấu hình hiện cảnh báo trước khi bật: "Kết nối không chính thức, hãng có thể chặn hoặc khóa tài khoản. Luôn có cách nhập tay."
- Giới hạn tần suất; không chạy song song nhiều phiên; mỗi quán một phiên.
- Khi hãng trả mã chặn (quá tần suất, nghi bot): ngừng quét 15 phút, tăng giãn cách, cảnh báo.
- Cờ tắt khẩn: tắt "Tự động" ở Cấu hình hoặc `ThoiGianQuet = 0` về nhập tay ngay, không mất đơn đã lưu.
- Không vượt CAPTCHA, không giả thiết bị, không đọc dữ liệu ngoài đơn của chính quán.

## 6. Giai đoạn thực hiện

1. **Quan sát (chưa code kết nối):** cần một người có tài khoản ShopeeFood mở xem. Việc đầu tiên: **có trang web cho quán nhận đơn không** (nếu không, bỏ hướng nhúng). Rồi Chiến/Claude ghi lại các lệnh gọi đơn hàng (địa chỉ, cách xác thực, dạng trả về, mã lỗi) vào `docs/reference/shopeefood-quan-sat.md` (đã bỏ token, tên khách, số điện thoại). Spec này **cập nhật** sau bước đó.
2. Viết bộ chuyển đổi chạy trên **tệp mẫu đã ghi** (kiểm bằng bộ kiểm tạm, không cần mạng).
3. Nối `ShopeeFoodProvider` với cửa sổ đăng nhập và quét thật; thử với một tài khoản (tài khoản của quán thật hoặc tài khoản thử).

## 7. Nghiệm thu

- [ ] S1. Không lưu mật khẩu ở bất kỳ nơi nào (file, nhật ký, CSDL); phiên được mã hóa DPAPI.
- [ ] S2. Đơn mới trên hãng xuất hiện ở màn AppFood trong tối đa 2 chu kỳ quét; chống trùng đúng (quét lại không nhân đôi).
- [ ] S3. Chuyển đổi đúng số tiền hãng trả (tiền hàng, ship, giảm, hoa hồng, thu hộ) trên tệp mẫu, không làm tròn.
- [ ] S4. Định dạng lạ: không lưu đơn, có cảnh báo và nhật ký, quét tiếp các đơn sau.
- [ ] S5. Phiên hết hạn: ngừng quét, cảnh báo đỏ, không tự đăng nhập, không văng lỗi.
- [ ] S6. Bị chặn: giãn cách tăng, không quét dồn dập.
- [ ] S7. Tắt tự động thì dừng ngay; nhập tay vẫn dùng bình thường.
- [ ] S8. `DATA.FDB` không đổi số bản ghi; không bill, kho, thu chi, công nợ.
- [ ] S9. Build x86 đạt; mỗi file `.cs` mới tối đa 500 dòng.
- [ ] S10. Ô nhúng mở được trang Shopee, đăng nhập được, nút nhận đơn của Shopee bấm được; phần mềm không gửi thao tác bấm nào thay người.
- [ ] S11. Ngắt kết nối xóa dữ liệu duyệt web; ô nhúng lỗi (thiếu thành phần trình duyệt) thì báo rõ và các tab khác của AppFood vẫn dùng bình thường.

## 8. Rủi ro / câu hỏi mở

- Điều khoản ShopeeFood có thể cấm cách này; hãng đổi trang là phần nối hỏng. **Chấp nhận khi Chiến/sếp duyệt.**
- **Chưa có tài khoản để quan sát**: cần quán đồng ý cho xem trang quản lý của họ (hoặc xin tài khoản thử). Đây là điều kiện để bắt đầu §6 bước 1.
- Trang quản lý có thể bắt xác thực thêm theo từng lần (OTP/thiết bị): khi đó phiên ngắn, phải đăng nhập lại thường xuyên.
- Trình duyệt nhúng (đề xuất WebView2 Runtime) cần có trên máy quán; chưa chọn chính thức, kiểm máy quán và cách cài khi implement. Nếu thiếu thì ô nhúng báo rõ, các tab khác vẫn chạy (S11).
- Màn nhỏ: ô nhúng chia với danh sách đơn có thể chật ở 1366x768; cần cho chuyển nhanh giữa ô nhúng và danh sách.
- Q3 (đơn Hoàn tất có tạo bill không) vẫn mở, độc lập spec này.
