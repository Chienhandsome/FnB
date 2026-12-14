# Tách bill trên KZPOS — khám phá 14/12/2026 (tham chiếu thiết kế FnB)

Khám phá trực tiếp trên tenant demo kzpos.com (chi nhánh "Cơ sở chính"),
09:25–09:40 ngày 14/12/2026. Tenant trống nên đã tạo dữ liệu thử rõ tên:
"Khu thử tách bill", "Bàn thử 1"/"Bàn thử 2", 4 món thử A/B/C/D giá
10.000/25.000/40.000/65.000đ. Hóa đơn thử: A×1, B×3, C×1, D×1 = 190.000đ.
Không hoàn tất thanh toán, không sửa cấu hình hệ thống. Trạng thái cuối:
Bàn thử 2 giữ hóa đơn DH000004 tổng 183.600đ (TẠM TÍNH), Bàn thử 1 trống.

Bối cảnh FnB: app gốc POS TAP nút "Tách bàn" là stub rỗng; tách bill qua
"Ngắt giờ" spec Sử dụng dịch vụ ghi không làm ở v1. Tài liệu này là tham
chiếu để thiết kế mới, không phải spec đã duyệt.

## 1. Đã nhìn thấy / thử trực tiếp

### Điểm vào
- Màn hình POS của một bàn: panel hóa đơn bên phải có nút **"Tách/Gộp"**
  (vàng) → hộp thoại "Tách / Gộp" gồm 2 nút lớn **"Tách món"** và
  **"Gộp bàn"** + "Đóng".
- Màn hình "Danh sách bàn": thẻ bàn hiện trạng thái TRỐNG / CÓ KHÁCH /
  TẠM TÍNH + số tiền. Chuột phải/nhấn giữ/nhấp đúp không mở menu nhanh —
  mọi thao tác mở thẳng POS của bàn.
- "Thông báo" (tab Tất cả / ORDER QR / Đang phục vụ / Đã thanh toán):
  bấm hóa đơn mở thẳng POS của bàn đó; nhật ký ghi thao tác tách/gộp
  kèm tên người làm, ví dụ "Tách món — … tách món từ Bàn thử 1 sang
  Bàn thử 2: Món thử B x1, Món thử D x1".
- Màn hình "Thanh toán": **không có** nút tách/chia đều/chia tiền.
- Cấu hình: "Cài đặt quy trình bán hàng" không có công tắc tách bill.
  Quyền riêng trong vai trò: nhóm "Bán hàng" có **"Tách đơn"** và
  **"Gộp đơn"** (vai trò "nhân viên" đang tắt cả hai).
- Nút "Chuyển bàn" chỉ thấy ở hai lần mở bàn đầu tiên, các lần sau panel
  đổi bộ nút và không còn thấy — điều kiện hiển thị chưa rõ.

### Chế độ tách (chỉ ghi những gì nhìn thấy)
Chỉ có **"Tách món"** và **"Gộp bàn"**. Không thấy: chia đều theo số
người, tách theo số tiền, tạo bill mới không gắn bàn, tách tại màn hình
thanh toán. Bill tách **luôn gắn một bàn đích** chọn trong danh sách bàn
hiện có (bàn trống, CÓ KHÁCH hay TẠM TÍNH đều chọn được).

### Thao tác "Tách món"
"Tách/Gộp" → "Tách món" → lưới thẻ bàn theo khu vực (bàn nguồn viền đỏ)
→ chọn bàn đích → hộp thoại liệt kê từng dòng món với nút −/+ dạng
"số lượng tách / tổng của dòng" (vd "0 / 3"), nút Hủy/Xác nhận. Hộp
thoại **không hiển thị tiền từng bill, không hiển thị giảm giá/VAT**.
- Tách theo số lượng: có. B×3 tách 1 → gốc còn 2, đích nhận 1
  (thử B×1 + D×1: gốc 100.000đ, đích 90.000đ).
- Tách sang bàn đang có khách: món cộng vào hóa đơn hiện có của bàn
  đích (giữ mã #DH000003), bàn đích từ TẠM TÍNH về CÓ KHÁCH.
- Tách toàn bộ món: bill gốc trống 0đ, bàn gốc về TRỐNG, bill đích
  nhận mã mới (DH000004).
- Hóa đơn trống: nút Tách/Gộp vẫn mở hộp thoại nhưng "Tách món"
  không chuyển màn hình.

### Tiền từng bill sau tách
Bill tách là hóa đơn độc lập trên bàn đích (tách sang bàn trống sinh
mã mới, vd DH000003), có Thanh toán / In tạm tính / Tách/Gộp riêng.
Thẻ bàn và panel POS mỗi bàn hiện tổng riêng.

### Giảm giá / VAT / phí / cọc (số liệu đã thử)
- **VAT:** bill tách thừa hưởng % VAT của bill gốc và tính lại trên
  tiền hàng của mình (gốc 5.280đ + tách 8.400đ = 13.680đ, khớp VAT
  gốc 8%). VAT tính trên số tiền sau giảm hóa đơn.
- **Giảm hóa đơn:** nhập "Giảm % 10" (−19.000đ); sau Lưu bàn và mở
  lại, hiển thị thành "Giảm tiền 19.000" (giảm % đóng băng thành tiền).
  Tách một phần: **toàn bộ 19.000đ ở lại bill gốc**, bill tách giảm 0.
  Tách toàn bộ: **giảm hóa đơn biến mất**, không đi theo bill đích
  (đích 170.000đ + VAT 13.600đ = 183.600đ, không có giảm hóa đơn).
- **Giảm món — lỗi nhân đôi:** dòng B×2 giảm 20% = 10.000đ; tách 1/2
  số lượng → **cả hai bill đều hiển thị "Giảm món −10.000"**, tổng
  giảm thành 20.000đ; gộp lại vẫn −20.000đ. Số trên thẻ bàn ngay sau
  tách từng lệch (135.000đ/38.880đ), lưu và mở lại ổn định ở
  129.600đ/33.480đ.
- **Phí dịch vụ:** không thấy trường phí dịch vụ trong panel hóa đơn
  (chỉ Tiền hàng / Giảm món / Giảm hóa đơn / VAT / Tổng cộng).
- **Cọc:** không thấy trường cọc trong POS, Thanh toán hay chọn khách
  hàng. Nhập "Khách trả" nhỏ hơn tổng → "Còn thiếu … · Chưa bật Cho
  phép bán nợ" (không trả một phần khi bán nợ tắt).

### Thanh toán, gộp lại, in
- Mỗi bàn có nút "Thanh toán <tổng>đ" riêng; phương thức: Tiền mặt,
  VietQR Chuyển khoản, Quẹt thẻ, Ví điện tử. Không bấm hoàn tất.
- **Gộp bàn** là cách hoàn tác duy nhất (không có nút hủy tách riêng):
  hộp thoại mặc định chọn toàn bộ số lượng từng dòng, chỉnh được;
  món gộp về tạo **dòng mới riêng**, không cộng dồn vào dòng cũ cùng
  món. Đã gộp toàn bộ thành công 2 lần.
- Mỗi bill có "In tạm tính" riêng → "PHIẾU TẠM TÍNH" (tên quán, bàn,
  số DH, thu ngân, giờ ra, bảng món, Tiền hàng, VAT, Tổng, Bằng chữ)
  + nút Chia sẻ / In hoá đơn / ✓ Hoàn thành. In tạm tính xong bàn
  chuyển TẠM TÍNH.

## 2. Suy luận (ghi rõ là suy luận)

- Mô hình tách của KZPOS là **chuyển dòng món giữa các hóa đơn gắn
  bàn**, không phải chia tiền; tách toàn bộ món tương đương chuyển bàn.
- Giảm món nhân đôi khi tách một phần số lượng nhiều khả năng là lỗi:
  giảm món gắn theo dòng, không chia theo số lượng tách.
- Giảm hóa đơn tiền cố định ở lại bill gốc vì gắn với hóa đơn gốc và
  không phân bổ; VAT theo % nên tự tính lại đúng ở cả hai bill.
- Nút "Chuyển bàn" có thể chỉ hiện ở trạng thái hóa đơn mới/chưa gửi
  bếp — chưa tái hiện được, chưa khẳng định.

## 3. Chưa xác minh được

- Hộp thoại "Chuyển bàn" và điều kiện hiển thị nút.
- Hoàn tất thanh toán từng bill, in hóa đơn chính thức, nút
  "✓ Hoàn thành" (nhiệm vụ dừng trước thanh toán cuối).
- Tách khi hóa đơn đã trả một phần/bán nợ ("Cho phép bán nợ" đang tắt).
- Tách trên hóa đơn ORDER QR / AppFood / mang đi (demo không có dữ liệu).
- Hành vi khi vai trò tắt quyền Tách đơn/Gộp đơn (nút ẩn hay báo lỗi).
- Phí dịch vụ/cọc ở cấu hình khác ngoài các màn đã mở.

## 4. Gợi ý áp vào FnB — quyết định cần chốt trước spec

FnB chưa có tách bill (v1 không làm qua "Ngắt giờ"; "Tách bàn" app gốc
là stub). Nếu làm, các điểm KZPOS phơi ra cần Chiến chốt:

1. **Mô hình:** chuyển dòng món sang bill gắn bàn đích (như KZPOS) hay
   tách thành bill độc lập không cần bàn? FnB có bán lẻ tự phục vụ
   không bàn — bill tách ở quầy cần đích là gì?
2. **Giảm hóa đơn:** ở lại bill gốc (KZPOS, và mất khi tách toàn bộ)
   hay phân bổ theo tỉ lệ tiền hàng? Phân bổ tỉ lệ công bằng hơn
   nhưng phải chốt luật làm tròn (LamTron 1.000).
3. **Giảm món:** phải chia theo số lượng tách — tránh lỗi nhân đôi
   của KZPOS; đây là vùng tiền, cần test-first.
4. **VAT:** thừa hưởng % và tính lại từng bill (KZPOS làm đúng) —
   giữ nguyên tắc này.
5. **Cọc:** FnB có cọc đơn đặt hàng nhóm (phiếu thu gắn TDATHANGID);
   tách bill có cọc thì cọc đi theo bill nào — KZPOS không có cọc
   nên không tham chiếu được, phải tự chốt.
6. **Quyền:** KZPOS tách quyền "Tách đơn"/"Gộp đơn" riêng; FnB chốt
   vai trò nào được tách (Quản lý/Kế toán/Thu ngân?) trước khi code.
7. **Hoàn tác:** gộp bàn là đường hoàn tác duy nhất ở KZPOS và món
   gộp tạo dòng mới không cộng dồn — FnB chốt có cộng dồn dòng cùng
   món khi gộp không.
8. **Nhật ký:** KZPOS ghi nhật ký tách/gộp kèm tên người làm và chi
   tiết món — FnB nên có tương đương để đối chiếu công nợ/kho.
