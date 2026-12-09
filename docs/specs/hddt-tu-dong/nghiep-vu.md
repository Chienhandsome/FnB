# Nghiệp vụ — HĐĐT tự động

Quay lại [`index.md`](index.md). Ký hiệu `HĐĐT §n` = [`../hoa-don-dien-tu/nghiep-vu.md`](../hoa-don-dien-tu/nghiep-vu.md) §n.
Mục ghi **[mặc định Claude]** là Claude tự chọn, Chiến xem lại khi duyệt.

## 1. Chế độ phát hành

- Thêm vào `HDDT_KETNOI` (mỗi cửa hàng một dòng): `CHEDO` (0 = Thủ công, 1 = Tự động), `MOCTUDONG` (giờ bật Tự động gần nhất).
- Mặc định Thủ công; dòng cũ đọc ra Thủ công. Nâng phiên bản schema file HĐĐT, thêm cột bằng `ALTER TABLE` khi mở file.
- Chỉ chọn được Tự động khi kết nối đang ở trạng thái **Đang dùng** và nhà cung cấp có lớp kết nối thật (hoặc Giả lập khi chạy `--hddt-gia-lap`). Bỏ Đang dùng thì chế độ tự về Thủ công.
- Chuyển Thủ công → Tự động: hỏi xác nhận (giao-dien §1), ghi `MOCTUDONG = giờ hiện tại`. Chuyển ngược lại: ghi chế độ, giữ `MOCTUDONG`; hàng đợi của cửa hàng đó dừng ngay (dòng đang Chờ ở lại, không xử lý).
- Chỉ admin đổi chế độ (như Cấu hình kết nối, HĐĐT §7). Mỗi lần đổi ghi `HDDT_NHATKY` (thao tác "Đổi chế độ").

## 2. Bill nào được tự xuất

Bill vào hàng đợi khi **đủ cả**:
1. Thỏa điều kiện xuất của HĐĐT §4.1 (`LOAI = 0`, `DATHANHTOAN = 30`, `STATUS = 30`, `TONGCONG > 0`, chưa có dòng giữ bill).
2. Cửa hàng của bill đang ở chế độ Tự động.
3. `TDONHANG.GIOTHANHTOAN >= MOCTUDONG` của cửa hàng đó (không xuất ngược bill cũ).
4. Chưa có dòng `HDDT_TUDONG` của bill ở trạng thái Xong hoặc Cần xuất tay.

Bill thanh toán ở máy quầy (`PaymentDialog`) hay từ điện thoại (Order từ xa) đều như nhau: hàng đợi tự **dò** bill theo điều kiện trên, không cần móc vào luồng thanh toán. Thanh toán xong chỉ **đánh thức** hàng đợi để xuất ngay (§4).

## 3. Người mua

- Dùng người mua mặc định của bill, như hộp Xuất điền sẵn (`EInvoiceBuyerRules.DefaultFor`): bill có khách thì lấy tên, MST, địa chỉ, email, điện thoại từ `DKHACHHANG`; không có khách thì **Khách lẻ**.
- Kiểm như HĐĐT §4.2. Không đạt (ví dụ khách có MST nhưng thiếu địa chỉ): **không gửi**, chuyển thẳng Cần xuất tay với lý do "Thông tin người mua chưa đủ: …". Thu ngân xuất tay và sửa người mua trong hộp Xuất.

## 4. Luồng nền

- Một luồng nền trong app, chạy khi đã đăng nhập và có ít nhất một cửa hàng ở chế độ Tự động; dừng khi đăng xuất/tắt app.
- Chu kỳ: **60 giây** một vòng; thanh toán xong một bill thì đánh thức vòng ngay **[mặc định Claude]**.
- Mỗi vòng: dò bill mới theo §2 thêm vào `HDDT_TUDONG` trạng thái Chờ; rồi xử lý **lần lượt từng bill** (không gửi song song) các dòng Chờ có `LANTHUKE <= bây giờ`, cũ trước. Tối đa 20 bill mỗi vòng để không giữ kết nối lâu.
- Gọi đúng các hàm đang có của `EInvoiceService`: `Issue` (người mua §3), `SendPending`, `CheckAgain`. Không viết đường gửi thứ hai. Người thực hiện ghi trong nhật ký: tài khoản đang đăng nhập + "(tự động)".
- Không chạm luồng UI: kết quả báo về bằng sự kiện để cập nhật số đếm trên menu và lưới nếu đang mở.
- Thu ngân bấm Xuất tay đúng bill đang trong hàng đợi: luật giữ bill (HĐĐT §3.6) chặn bên đến sau; hàng đợi thấy bill đã có dòng giữ bill thì đánh dấu Xong, không gửi.

## 5. Bảng `HDDT_TUDONG` (file HĐĐT)

Một dòng mỗi bill: `TDONHANGID` (khóa), `DCUAHANGID`, `TRANGTHAI` (Chờ / Xong / Cần xuất tay), `SOLANTHU`, `LANTHUKE` (giờ được thử tiếp), `HDDT_HOADONID` (dòng HĐĐT mới nhất do hàng đợi tạo), `LYDO` (lý do Cần xuất tay hoặc lỗi gần nhất), giờ tạo/sửa. Chỉ ghi file HĐĐT, không ghi `DATA.FDB`.

## 6. Xử lý theo kết quả

Sau mỗi lần gọi, đọc trạng thái dòng `HDDT_HOADON` (HĐĐT §2):

| Kết quả | Hàng đợi làm gì |
|---|---|
| Thành công | Xong |
| Đã tạo (chưa ký/gửi) | Gọi `SendPending` ngay trong lượt; vẫn Đã tạo thì thử lại theo lịch dưới |
| Chưa rõ (hết giờ, mất mạng) | **Không gửi lại.** Hẹn `CheckAgain` theo lịch dưới |
| Kiểm tra lại → có hóa đơn | Cập nhật theo kết quả rồi xử lý tiếp theo bảng này |
| Kiểm tra lại → nhà cung cấp trả "không có" (dòng thành Lỗi) | Chắc chắn chưa tạo: được **xuất lại** (số lần + 1, khóa mới) ở lượt kế |
| Lỗi do nhà cung cấp trả lỗi nghiệp vụ (sai dữ liệu, sai tài khoản, hết hạn mức) | **Không thử lại**. Cần xuất tay, lý do = lỗi của nhà cung cấp |
| Bị từ chối (cơ quan thuế) | Cần xuất tay |
| Bill hết đủ điều kiện (bị hủy, sửa về 0) trước khi gửi | Xong, ghi lý do "Bill không còn đủ điều kiện" |

- Lịch thử lại (Đã tạo, Chưa rõ, xuất lại sau "không có"): sau **2, 5, 15, 30, 60 phút**, rồi mỗi 60 phút; tối đa **8 lần** cho một bill. Quá số lần: Cần xuất tay, lý do = lỗi gần nhất **[mặc định Claude]**.
- Phân biệt hai loại Lỗi ở trên bằng việc hàng đợi biết lượt vừa rồi là `CheckAgain` hay `Issue`; không thêm cột vào `HDDT_HOADON`.
- Một lượt gặp lỗi mạng (Chưa rõ) thì bỏ qua các bill còn lại của **cùng cửa hàng** trong vòng đó, chờ vòng sau, để mất mạng không đẩy hàng loạt bill sang Chưa rõ.

## 7. Cần xuất tay

- Là trạng thái của **hàng đợi**, không phải trạng thái HĐĐT. Bill vẫn hiện ở Danh sách HĐĐT với trạng thái HĐĐT thật (Chưa xuất, Lỗi, Chưa rõ, Bị từ chối…) kèm nhãn "Cần xuất tay" và lý do.
- Thu ngân xử lý bằng các nút sẵn có (Xuất, Kiểm tra lại, Gửi tiếp, Đánh dấu bỏ). Xử lý tay thành công thì dòng hàng đợi tự thành Xong ở vòng sau.
- Nút **Thử tự động lại** (giao-dien §2): đưa dòng về Chờ, đặt lại số lần thử = 0. Không được dùng cho dòng HĐĐT đang `Chưa rõ` mà chưa Kiểm tra lại (luật cũ vẫn giữ).

## 8. Mở app, đổi máy, nhiều cửa hàng

- Mở app: dòng HĐĐT `Đang gửi` sót lại đã thành `Chưa rõ` (HĐĐT §2); hàng đợi coi như kết quả Chưa rõ và hẹn Kiểm tra lại.
- Tắt app vài giờ: lúc mở lại, vòng đầu dò mọi bill đã thanh toán từ `MOCTUDONG` mà chưa có dòng, xuất bù lần lượt.
- Mỗi cửa hàng một chế độ, một mốc; hàng đợi chạy chung một luồng.
