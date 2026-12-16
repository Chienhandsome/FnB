# Brief: ô Ảnh cho Tài khoản ngân hàng và Lý do thu chi

Yêu cầu trong chat 16/12 ("thêm set icon cho tk ngân hàng", rồi "cho lí do thu chi nữa").

## Đã làm (chưa commit, base `385a712`)
- Hộp Thêm/Sửa/Xem hai danh mục có ô Ảnh (`ImageCombo`, thư viện `SIMAGE`), giống hộp Đơn vị tính.
- `BankAccountRepository`, `CashReasonRepository`: ghi `SIMAGEID` khi CSDL có cột; không đổi cấu trúc.
- Lưới danh mục đã hiện ảnh từ trước, không sửa.
- Claude tự sửa trực tiếp, không giao agy, không viết spec (thay đổi nhỏ).

## Kiểm
- Build đạt (ra thư mục tạm vì app đang chạy); Test-Rules ĐẠT.

## Chưa kiểm
- Chưa mở app, chưa chụp hai hộp, chưa thử lưu ảnh vào CSDL, chưa xem 125% DPI.
- Không chạy selftest, không có ca mới.
- Chưa có bộ logo ngân hàng riêng: chọn từ thư viện ảnh sẵn có.
