# Nghiệm thu, kế hoạch, câu hỏi

## 1. Tiêu chí
Đánh dấu 25/12 là đạt khi **giả lập nhiều máy trên một PC** (E4 bằng key giả). D1, D2, D4 cũng đạt khi giả lập nhưng để trống tới khi thử rút dây, tắt máy thật.

Quán 1 máy
- [ ] A1. Cài mới và cài đè 1.1.2: không có dịch vụ mới, không hỏi quyền quản trị, bán hàng như cũ.
- [ ] A2. Mở tab, gọi món, thanh toán chậm hơn bản 1.1.2 không quá 10% (đo cùng máy, cùng dữ liệu).

Cài và ghép
- [ ] B1. Bật máy chủ trên PC sạch: một lần hỏi quyền, dưới 2 phút. Từ chối quyền thì app về nguyên trạng.
- [ ] B2. Máy đã có Firebird ở cổng 3050: vẫn bật được, Firebird kia không bị ảnh hưởng.
- [x] B3. Ghép máy con dưới 2 phút. Sai mã, mã hết hạn, sai địa chỉ, tường lửa chặn: mỗi lỗi một câu riêng.
- [x] B4. Mật khẩu Firebird không có trong tệp cấu hình, nhật ký, màn hình; bắt gói tin lúc ghép không thấy chữ thường.
- [ ] B5. Thôi làm máy chủ và gỡ app: hết dịch vụ, hết luật tường lửa, dữ liệu còn nguyên.

Nhiều máy cùng ghi (công cụ thử chạy 10 tiến trình cùng lúc, trên bản chép dữ liệu)
- [x] C1. 10 máy mở 500 bill, trong đó có ngày mới và tháng mới: 500 số khác nhau.
- [x] C2. 10 máy cùng mở **một** bàn trống, lặp 100 lần: mỗi lần đúng 1 bill.
- [x] C3. 10 máy cùng thanh toán **một** bill, lặp 100 lần: đúng 1 lần thành công, trừ kho 1 lần, tiền ghi 1 lần.
- [x] C4. Kho chặn âm còn 50, 10 máy bán 100 lon, mỗi bill 1 lon: đúng 50 bill xong, 50 bị chặn, tồn 0.
- [x] C5. Thẻ trả trước còn 100.000, 10 bill mỗi bill trừ 30.000: đúng 3 bill xong, còn 10.000. Voucher dùng một lần: đúng 1 bill. Điểm: không âm.
- [x] C6. 10 máy lập 200 phiếu thu, chi, nhập, xuất: không trùng số trong từng loại.
- [x] C7. Hai máy cùng tài khoản chọn một bàn: máy sau bị chặn và thấy tên máy trước.
- [x] C8. Hai máy bấm gửi bếp cùng bàn: mỗi món in đúng số lượng một lần.
- [x] C9. Bán hỗn hợp 10 máy trong 30 phút: không máy nào đứng quá 10 giây, 95% thao tác dưới 1 giây. Cuối buổi tổng tiền, tồn, công nợ trên báo cáo khớp số công cụ tự cộng.

Đứt mạng
- [ ] D1. Rút dây máy con lúc đang xem: báo trong 15 giây; cắm lại thì dùng tiếp trong 15 giây, không phải đăng nhập lại.
- [ ] D2. Cắt mạng 50 lần ở thời điểm ngẫu nhiên khi thanh toán: không bill nào ghi nửa chừng, app báo đúng đã hay chưa thanh toán.
- [ ] D3. Tắt nguồn máy con lúc đang ghi: máy khác ghi được tiếp trong 60 giây.
- [ ] D4. Tắt nguồn rồi bật lại máy chủ: dịch vụ tự chạy, máy con tự nối lại, dữ liệu mở được.

Quyền, phiên bản, key
- [x] E1. Mọi việc ở `nghiep-vu.md` §7 bị chặn trên máy con, kể cả gọi thẳng lớp Services.
- [x] E2. Phục hồi khi 2 máy con đang mở: hai máy bị ngắt, xong thì vào lại được, thấy dữ liệu đã phục hồi.
- [x] E3. Lệch phiên bản: máy con bị chặn, câu báo có hai số phiên bản.
- [x] E4. Key N = 2: ghép máy thứ 3 bị chặn; gỡ 1 máy thì ghép được. Key không có `clients`: không ghép được máy nào, máy chủ vẫn bán.
- [x] E5. Đổi thuế suất ở máy chủ: máy con áp dụng trong 1 phút.

Máy thật
- [ ] F1. Hai PC thật trở lên, nối dây và Wi-Fi, bán đồng thời 1 giờ, in bếp và in hóa đơn thật.

## 2. Các đợt
| Đợt | Nội dung | Tiêu chí |
|---|---|---|
| 0 | Công cụ thử nhiều tiến trình. Chạy trên bản hiện tại để có số mốc, xác nhận các lỗi mới đọc từ mã | Có số mốc C1–C6, xem [`dot-0.md`](dot-0.md) |
| 1 | Kiểu giao dịch, khóa bàn, khóa chứng từ, phiếu sửa chồng. **Có lợi ngay** cho quán 1 máy dùng order điện thoại | A2, C1–C8 (dạng nhúng) |
| 2 | `DataLocation`, dịch vụ Firebird, bật và tắt máy chủ, sao lưu qua dịch vụ | A1, B1, B2, B5 |
| 3 | `_MAYCON`, ghép máy, danh sách máy, phiên bản, chặn việc riêng máy chủ | B3, B4, E1–E3, E5 |
| 4 | Đứt mạng và nối lại, chạy lại C1–C9 qua mạng | C1–C9, D1–D4 |
| 5 | Số máy con theo key, bộ cài, tài liệu cài, thử máy thật | E4, F1 |

Mỗi đợt lên `main` riêng. Lựa chọn "máy chủ" ẩn với khách tới hết đợt 5.

## 3. Rủi ro
- **R1. Tốc độ:** `DATA.FDB` chỉ có chỉ mục khóa chính trên các bảng bán hàng và kho, nên mỗi lần xem tồn phải quét cả bảng. Dữ liệu vài năm với 10 máy có thể chậm. Đợt 0 đo trên dữ liệu lớn. Nếu không đạt C9 thì phải xin Chiến thêm chỉ mục, tức là đổi cấu trúc.
- **R2.** Đứt mạng kiểu rút dây có thể làm thư viện Firebird cũ (2.5.2) đứng lâu. Thử ngay ở đợt 2, không để tới đợt 4.
- **R3.** Phần mềm diệt virus có thể chặn dịch vụ. Bộ cài chưa có chữ ký số nên dễ bị cảnh báo hơn.
- **R4.** PC máy chủ yếu, vừa bán vừa phục vụ 10 máy. Cấu hình tối thiểu chốt sau khi đo C9.

## 4. Cần Chiến cho phép khi làm
- Tải Firebird 2.5.9 bản 32-bit từ trang chính thức để đóng gói.
- Tạo dịch vụ thử và mở tường lửa trên máy Chiến. Máy đang có sẵn Firebird 2.5.9 ở cổng 3050; phần thử dùng cổng 3055, không đụng bản đó.
- Chạy công cụ thử nhiều tiến trình (không phải selftest, chỉ chạy trên bản chép dữ liệu).
- Mượn ít nhất 1 PC nữa cho F1.

## 5. Câu hỏi cho Chiến
Chiến chốt 24/12: câu 2–5 theo đề xuất. **Câu 1 còn mở**, cần trước đợt 5.

1. **Key:** ai sửa máy chủ cấp key và trang quản trị để thêm "Số máy con" (`clients=N` trong key)? Chưa có thì đợt 5 chỉ thử được bằng key giả.
2. **Dùng thử 7 ngày:** cho ghép mấy máy con? Đề xuất **2 máy**, để khách thử được mà không dùng chùa cả quán.
3. **Bán khi đứt mạng:** đề xuất **không cho**. Ví dụ kho còn 1 lon, hai máy cùng đứt mạng và cùng bán, lúc nối lại sẽ âm kho và trùng số hóa đơn.
4. **Ca và quỹ theo quầy:** hiện mọi máy chung một quỹ. Ví dụ quầy 1 thu 3 triệu, quầy 2 thu 2 triệu, quỹ báo 5 triệu, không tách theo quầy. Đề xuất giữ vậy, cần thì làm spec riêng.
5. **In bếp từ máy con:** đề xuất mỗi máy con tự in, phải cài máy in bếp cùng tên. Cách khác là gửi về máy chủ in, đỡ cài nhưng máy chủ phải luôn mở app.
