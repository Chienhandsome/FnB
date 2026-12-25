# Hướng dẫn cài 1 máy chủ, nhiều máy con

Dành cho người đi cài. **Chưa dùng để bán:** còn phải thử trên các PC thật và thêm "Số máy con" vào key. Trong lúc đó mục này đang ẩn với khách, cách hiện ở cuối trang.

## 1. Chuẩn bị
- Chọn PC khỏe nhất làm **máy chủ**. Máy này vẫn bán hàng bình thường, và phải bật suốt giờ bán.
- Máy chủ: đặt Windows **không tự ngủ**, nên cắm dây mạng. Máy con dùng dây hoặc Wi-Fi, **cùng một mạng** với máy chủ (không dùng Wi-Fi khách).
- Cài **cùng một phiên bản** Kivaro FnB trên mọi máy.
- Key đăng ký **ở máy chủ**. Máy con không cần key. Dùng thử thì ghép được 2 máy con.

## 2. Bật máy chủ
1. Trên máy chủ, đăng nhập bằng tài khoản quản trị, vào **Quản trị ▸ Máy chủ và máy con**.
2. Bấm **Dùng máy này làm máy chủ**. Phần mềm sao lưu trước, rồi Windows hỏi quyền quản trị một lần: bấm **Có**.
3. Thấy dòng "Máy này đang là máy chủ" là xong. Dịch vụ tự chạy mỗi khi bật máy, không cần mở phần mềm.

## 3. Ghép từng máy con
1. Trên **máy chủ**: bấm **Thêm máy con**. Hộp hiện địa chỉ và mã 6 số, dùng được 10 phút, mỗi mã cho một máy. Giữ hộp này mở.
2. Trên **máy con**: ở màn đăng nhập, mở mục **Cơ sở dữ liệu**, chọn nối tới máy chủ, bấm **Ghép với máy chủ**. Máy đã hết dùng thử thì bấm **Nối tới máy chủ** ngay ở màn khóa.
3. Nhập địa chỉ và mã, bấm **Kiểm tra và ghép**. Bước nào hỏng thì màn hình ghi rõ bước đó.
4. Đăng nhập bằng tài khoản của quán như ở máy chủ.
5. Trên máy chủ, bấm **Đổi tên** để đặt tên dễ nhớ, ví dụ "Quầy 2".

**Máy in:** hóa đơn in ở máy in của từng máy. Máy con gửi bếp thì phải cài máy in bếp **đúng tên** như ở máy chủ; lúc ghép phần mềm báo máy in nào còn thiếu.

## 4. Dùng hằng ngày
- Bật máy chủ trước, rồi mở máy con.
- Máy con hiện **Mất kết nối**: kiểm tra dây mạng, Wi-Fi, máy chủ. Có mạng lại thì tự dùng tiếp, không phải đăng nhập lại.
- Mất mạng đúng lúc thanh toán: nối lại xong phần mềm báo hóa đơn **đã** hay **chưa** thanh toán. Làm theo câu báo, đừng thu tiền lại khi chưa đọc.
- Sao lưu, phục hồi, xóa dữ liệu, đăng ký key: chỉ làm ở máy chủ.

## 5. Cập nhật phiên bản
Sao lưu ở máy chủ → đóng phần mềm trên mọi máy → cài bản mới ở máy chủ và mở lên một lần → cài từng máy con. Máy con khác phiên bản thì chưa vào được, và màn hình ghi máy nào cần cập nhật.

## 6. Bỏ bớt máy, thôi làm máy chủ
- Gỡ một máy con: chọn máy trong danh sách, bấm **Gỡ máy con**. Máy đó bị ngắt trong 1 phút, và có lại một lượt để ghép máy khác.
- **Thôi làm máy chủ**: các máy con mất kết nối, dữ liệu còn nguyên. Gỡ phần mềm trên máy chủ cũng tự gỡ dịch vụ và luật tường lửa.

## 7. Câu báo thường gặp
| Câu báo | Cách xử lý |
|---|---|
| Không có máy nào ở địa chỉ này | Sai địa chỉ, hoặc hai máy khác mạng |
| Tường lửa chặn | Phần mềm diệt virus hoặc tường lửa khác trên máy chủ: cho phép Kivaro FnB, cổng 3055 và 3065 |
| Sai mã, mã hết hạn, mã không còn dùng được | Trên máy chủ bấm **Tạo mã mới** |
| Key đã hết số máy con | Gỡ bớt máy, hoặc mua thêm |
| Máy chủ chưa chuyển thông tin key | Mở phần mềm ở máy chủ và đăng nhập một lần |

## Hiện mục này để thử trong bản phát hành
Mở `Kazuko_FnB.exe.config` cạnh phần mềm, trong `<appSettings>` thêm `<add key="MayChuMayCon" value="1" />`, rồi mở lại. Làm trên **cả** máy chủ và máy con.
