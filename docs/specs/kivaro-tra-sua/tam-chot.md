# Quyết định TẠM (Claude tự chốt đêm 25/12, chờ Chiến xem lại)

Chiến giao "chỗ nào vướng thì tự quyết định". Mỗi dòng dưới đây là **TẠM**: Chiến đổi thì sửa ở đây và sửa code.

## Tách vỏ
- **TẠM 1.** Chọn bản lúc build bằng `DefineConstants=TRACE;TRASUA` và thư mục đầu ra riêng `bin\ReleaseTraSua\`. F5 trong Visual Studio vẫn ra bản FnB.

## Ly và tiền
- **TẠM 2.** Trả món gom theo cả bộ topping: hai ly cùng size khác topping là hai dòng trả riêng.
- **TẠM 3.** Sửa ly đã gửi bếp, hoặc sửa làm giảm tiền, đòi quyền như xóa món.
- **TẠM 4.** Đổi bàn sang khu vực có mức giá khác thì giá topping cũng tính lại theo khu vực đó.
- **TẠM 5.** Sửa ly có size hoặc topping nay đã hết hàng: giữ nguyên lựa chọn cũ, báo rõ và chặn Lưu cho tới khi đổi; không tự đổi hộ.
- **TẠM 6.** Chưa có ảnh riêng cho món gốc; ô món dùng ảnh của mặt hàng size. Chép khai báo từ món khác không chép size.

## Bếp và tem
- **TẠM 7.** Mỗi trạm chọn một trong ba: ra phiếu, ra tem, cả hai. Món không phải ly ở trạm "ra tem" vẫn ra phiếu.
- **TẠM 8.** Trạm "cả hai" in tem trước. Tem lỗi thì không in phiếu và không ghi là đã gửi.
- **TẠM 9.** Trạm "cả hai" mà tem ra rồi phiếu mới lỗi: chưa ghi là đã gửi, lần gửi lại in lại cả tem. Có thể dư tem, không mất phiếu.
- **TẠM 10.** Trạm "ra tem" mà phiếu của món thường lỗi: chỉ ghi đã gửi các ly đã ra tem.
- **TẠM 11.** Cài đặt tem lưu ở tệp `_TRASUA`, không ở tệp trạm của bản FnB. Chọn ra tem mà chưa chọn máy in tem thì không cho lưu.

## Bán tại quầy
- **TẠM 12.** In bếp hoặc in tem lỗi trước khi thanh toán: hỏi "Chưa in được cho bếp. Vẫn thanh toán?", mặc định Không.
- **TẠM 13.** Đơn quầy chuyển sang bàn thường thì thành đơn bàn thường. Trên màn cảm ứng mở từ quầy, thanh toán xong vẫn về "Đơn mới".
- **14 (Chiến chốt 25/12).** Số ly ở "Đơn đang chờ" chỉ đếm ly: món khai báo làm size (kể cả ly nằm trong combo) và món có kèm topping. Bánh, món thường, topping không tính.
- **TẠM 15.** Báo cáo "Topping đã bán" dùng quyền xem của báo cáo mặt hàng bán, không có cột tiền.

## Gộp với phần máy chủ, máy con
- **TẠM 16.** Cổng ghép máy con của bản trà sữa là 3066 (FnB 3065) để hai bản không ghép nhầm nhau. Dải cổng dữ liệu 3055–3064 dùng chung, máy chủ tự chọn cổng trống.
- **TẠM 17.** Không mẫu hóa đơn nào in cột ghi chú, nên lựa chọn của ly in xuống dòng dưới tên ly, không in topping thành dòng con. Ghi chú của món thường cũng in như vậy. Mẫu cộng gộp tách dòng khi ghi chú khác nhau.
- **TẠM 18.** Tạo dữ liệu mới thì khai sẵn 3 món mẫu với size M, L và 4 topping.
- **TẠM 19.** Mục "Bán tại quầy" ở menu chỉ hiện với người có quyền "Sử dụng dịch vụ".

## Giới hạn đã biết
- Báo cáo Xuất nhập tồn lấy giá vốn theo dòng bán mới nhất của mặt hàng. Size khai là **hàng hóa** (loại 0) mà bán kèm topping thì vốn hiện cao hơn thật. Khai size là **món pha chế** (loại 1) thì không bị.
