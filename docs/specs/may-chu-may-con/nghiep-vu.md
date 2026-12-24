# Nhiều máy cùng ghi

Công thức tiền, giá, tồn, công nợ **giữ nguyên**. Phần này chỉ thêm khóa để hai máy không chen nhau.

## 1. Luật chung
- Mọi lệnh ghi và đọc chuyển sang kiểu không chờ dòng đang ghi dở. Lệnh ghi chờ khóa tối đa **10 giây**, quá thì báo "Dữ liệu đang được máy khác sửa. Hãy chờ vài giây rồi thử lại."
- Sửa ở một chỗ: `DbHelper`, `KazukoConnection`. Áp cho cả quán 1 máy, vì order điện thoại cũng ghi song song với quầy.
- Khóa theo một thứ tự cố định để không kẹt nhau: **bàn** (nhiều bàn thì theo thứ tự ID) → **khóa chứng từ**.
- **Khóa chứng từ**: khóa một dòng có sẵn trong `SCONFIG` tới khi ghi xong. Mọi việc cấp số, trừ kho, thanh toán đi qua khóa này nên lần lượt từng việc. Khóa xong mới đọc tồn, số phiếu, số dư.
- Không giữ khóa khi đang hỏi người dùng, đang in hoặc gọi internet.
- Bị từ chối do tranh khóa thì app tự thử lại tối đa 2 lần, vì chắc chắn chưa ghi gì. Lỗi do đứt mạng thì không tự thử lại.

## 2. Từng trường hợp

| Trường hợp | Cách xử lý | Người dùng thấy |
|---|---|---|
| Hai máy chọn cùng bàn có bill | Giữ bàn bằng **một** lệnh có điều kiện, ghi tên `tài khoản @ máy` | Máy sau: "Bàn 5 đang được thao tác bởi thungan (máy QUAY-2)" |
| Hai máy cùng mở một bàn trống | Khóa bàn, kiểm lại, rồi mới tạo bill | Máy sau: "Bàn này đang có khách" |
| Trùng số hóa đơn, số thứ tự trong ngày | Cấp số sau khóa chứng từ | Không thấy gì |
| Trùng số phiếu thu, chi, nhập, xuất, kiểm kê | Như trên. Số trên màn chỉ là dự kiến, số thật cấp lúc lưu | Số đổi thì báo "Phiếu đã lưu với số …" |
| Người dùng tự gõ số phiếu đã có | Kiểm sau khóa | Báo trùng như hiện nay |
| Hai máy thanh toán cùng bill hoặc cùng nhóm bàn | Khóa bàn, kiểm lại trạng thái bill | Máy sau: "Hóa đơn đã được thanh toán" |
| Hai bàn cùng bán món cuối ở kho chặn âm | Khóa chứng từ rồi mới xem tồn | Máy sau báo thiếu tồn, không ghi gì |
| Cùng một voucher, thẻ trả trước, điểm khách | Khóa chứng từ rồi mới xem số dư | Máy sau báo không đủ hoặc đã dùng |
| Một máy gọi món, một máy đang thanh toán | Máy không giữ bàn thì không ghi được | Báo bàn đang được thao tác |
| Chuyển, gộp, tách bàn | Khóa cả hai bàn | Báo bàn nào đang bận |
| Hai máy sửa cùng một phiếu kho hoặc thu chi | So giờ sửa cuối trước khi lưu | "Phiếu vừa được máy khác sửa. Mời mở lại." |
| Hai máy sửa cùng một danh mục | Như hiện nay: người lưu sau thắng | Không báo |

Ví dụ bán món cuối: kho chặn âm còn 1 lon. Bàn 3 ở máy A và bàn 7 ở máy B cùng bấm thanh toán. Một bàn xong, tồn còn 0. Bàn kia báo "còn 0, cần 1" và vẫn mở. Không có chuyện tồn thành −1.

## 3. Giữ bàn
- Hạn giữ 120 giây, gia hạn mỗi 20 giây như hiện nay. Nhả khi đổi bàn, thanh toán, đóng app.
- **Mọi** lệnh ghi vào bill kiểm lại quyền giữ bàn trong cùng giao dịch, không chỉ lúc chọn bàn. Mất quyền giữ thì không ghi, nạp lại bill.
- Điện thoại order cũng là một "máy": quầy đang giữ bàn 5 thì điện thoại không sửa bàn 5, kể cả cùng tài khoản. Chỉ áp khi quán có máy con hoặc đã bật nhiều máy trạm.
- Quán 1 máy không bật nhiều máy trạm: không giữ bàn, như hiện nay.

## 4. In bếp
- Chỉ máy đang giữ bàn được gửi bếp, nên hai máy không cùng in một phần. Giữ bàn tới khi in và ghi nhận xong.
- Tự in sau khi gọi món chạy ở máy vừa gọi món. Đổi bàn hoặc đóng app thì in nốt rồi mới nhả bàn, như hiện nay.
- Máy tắt sau khi giấy ra mà chưa kịp ghi nhận thì lần sau có thể in lại. Chấp nhận: thà bếp thấy hai phiếu còn hơn mất món.
- Máy in bếp tìm theo tên trên từng PC, như luật trạm chế biến hiện có: mỗi máy con phải cài máy in bếp cùng tên. Màn ghép máy kiểm và báo máy in nào thiếu.

## 5. Quỹ và ca
- Quỹ tiền là một quỹ chung của cửa hàng theo [`quy-tien.md`](../quy-tien.md). Thu ở máy nào cũng vào quỹ đó.
- App chưa có mở ca, chốt ca theo quầy. Spec này không thêm (câu hỏi 4).

## 6. Làm tươi
- Sơ đồ bàn: 20 giây như cũ khi 1 máy, **5 giây** khi có máy con. Nạp ở luồng nền, không giật màn hình.
- Bill đang mở: nạp lại khi chọn bàn, sau khi lưu, sau khi nối lại.
- Cấu hình, trạm chế biến: máy đổi ghi số lần đổi vào `_MAYCON.FDB`; máy khác thấy khác thì đọc lại, chậm nhất 1 phút.
- Đọc cấu hình lỗi do mạng thì **giữ giá trị cũ**. Hiện nay lỗi đọc làm mọi ô thành "tắt" hoặc 0, có thể tính sai thuế và phí.

## 7. Việc chỉ máy chủ được làm
| Việc | Ở máy con |
|---|---|
| Sao lưu, sao lưu tự động, phục hồi | Khóa, ghi "Chỉ làm được ở máy chủ" |
| Tạo hoặc chọn tệp dữ liệu, nâng cấp cấu trúc, xóa dữ liệu | Như trên |
| Máy chủ web cho điện thoại, màn hình bếp, TV | Không chạy |
| Hỏi đơn AppFood, hóa đơn điện tử tự động | Không chạy. Vẫn xem và xử lý tay |
| Khai báo, dán key | Không hiện |
| Tính lại giá vốn, xuất lại định lượng | Khóa |

- Chặn ở lớp Services, không chỉ ẩn nút.
- Phục hồi, xóa dữ liệu, nâng cấp: máy chủ phải **ngắt hết máy con trước**, chờ máy đang ghi xong, làm xong mới cho nối lại.
- Sao lưu chạy được khi máy con đang bán. Dịch vụ ghi tệp vào thư mục dữ liệu trước, rồi app chép sang nơi người dùng chọn.
- App ở máy chủ đóng: máy con vẫn bán, nhưng điện thoại, màn hình bếp, AppFood và hóa đơn tự động dừng. Màn đóng app nhắc điều này.
