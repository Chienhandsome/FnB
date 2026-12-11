# Chọn khách hàng và trừ tích lũy trên POS cảm ứng

- Trạng thái: **ĐÃ DUYỆT** (Chiến, 11/12/2026, theo ba đề xuất ở §8)
- Nguồn: bản chép app gốc chạy 11/12/2026 (`ApplicationTs.exe`, đã bật dùng điểm); `ts_code.cs` của
  `Hóa đơn nhà hàng`, `Xác nhận thanh toán`, `Trừ tích lũy`.
- Luật điểm và tiền: dùng nguyên của bản desktop ([su-dung-dich-vu.md](../su-dung-dich-vu.md) §3.7, Q18).
  Không viết lại phép tính.

## 1. Phạm vi
- Làm: chọn, bỏ chọn, thêm, sửa khách từ màn gọi món cảm ứng; ô "Trừ tích lũy" trong thanh toán cảm ứng.
- KHÔNG làm: chọn khách bằng thẻ từ (`CachChonKhachHang` khác 0), tặng/giảm điểm, đổi cấu trúc CSDL, đổi luật
  tích điểm và nâng nhóm.

## 2. Hộp chọn khách ("TÌM KIẾM")
- Mở bằng cách chạm ô **KHÁCH HÀNG** ở màn gọi món.
- Toàn màn hình: tiêu đề; lưới ô khách (trái: mã khách, phải: tên), mặc định 4 dòng × 4 cột, có bánh răng
  (khóa `touch.customers`, quy tắc như [banh-rang.md](banh-rang.md)); bàn phím chữ bên dưới.
- Gõ để lọc theo tên, mã hoặc điện thoại, không phân biệt dấu và hoa thường. Chỉ khách đang dùng.
- Chạm một ô: gắn khách vào hóa đơn rồi đóng hộp.
- **Xóa trống:** bỏ khách khỏi hóa đơn rồi đóng.
- **Thoát:** không đổi gì.
- **Thêm mới**, **Chỉnh sửa:** mở form §3. Chỉnh sửa áp cho khách đang gắn với hóa đơn; chưa có khách thì mờ.
- Gắn và bỏ khách đi qua cùng hàm với bản desktop (`TableService.UpdateBillMeta`). Hóa đơn đã thanh toán thì chặn
  với thông báo sẵn có.

## 3. Form khách hàng cảm ứng
- Ô nhập, ô bắt buộc, mã tự sinh, kiểm trùng, ẩn/hiện theo cấu hình: **giống hộp Khách hàng của bản desktop**,
  lưu qua cùng một hàm. Không chép luật.
- Bố cục cảm ứng: mỗi ô có nút mở bàn phím chữ hoặc số; nút **Lưu**, **Lưu & Thoát**, **Thoát**.
- Quyền: không có quyền Thêm thì nút Thêm mới mờ; không có quyền Sửa thì nút Chỉnh sửa mờ.
- Lưu khách mới xong thì gắn luôn khách đó vào hóa đơn.

## 4. Trừ tích lũy
- Ô **TRỪ TÍCH LŨY** trong "Xác nhận thanh toán" chỉ hiện khi `SuDungDiemTichLuyDeThanhToan = 30`.
- Chạm khi hóa đơn chưa có khách: báo "Vui lòng chọn khách hàng trước".
- Chạm khi có khách: mở hộp "TRỪ TÍCH LŨY" gồm tên khách, Điểm tích lũy, Quy đổi giá trị, Điểm sử dụng, Giá trị
  sử dụng, nút **Sử dụng hết**, **Chấp nhận**, **Hủy bỏ**.
- Nhập điểm thì giá trị tự tính và ngược lại, tối đa 2 số lẻ điểm.
- **Sử dụng hết:** dùng min(điểm đang có, số phải trả ÷ quy đổi) rồi đóng hộp.
- Chặn: điểm sử dụng ≤ 0 hoặc lớn hơn điểm đang có; chưa cấu hình quy đổi (≤ 0).
- Sau khi chấp nhận: ô Trừ tích lũy hiện số tiền; Khách đưa và Trả lại tính lại như các hình thức khác đang có.
- Đóng bill ghi `TRUTICHLUY`, `DIEMGIAM` như bản desktop. Thanh toán gộp nhóm: lấp từ bill đầu (Q18).

## 5. Chỗ cố ý khác bản gốc
- Hộp trừ điểm của gốc hiện thêm một tên người còn sót từ lúc thiết kế trước tên khách: bỏ.
- Form khách của gốc có thêm **Trước, Sau, Tạo mới, Sao chép, Xóa**, **Lưu & Mới**: chưa làm (câu hỏi 3).

## 6. Nghiệm thu
- [ ] Chạm ô Khách hàng mở hộp tìm; gõ không dấu ra đúng khách; chạm ô thì tên khách hiện trên hóa đơn.
- [ ] Xóa trống bỏ khách; Thoát không đổi gì; mở lại bàn vẫn giữ khách đã chọn.
- [ ] Thêm mới lưu được và gắn vào hóa đơn; Chỉnh sửa đổi được; thiếu quyền thì nút mờ.
- [ ] Ô Trừ tích lũy ẩn khi tắt cấu hình.
- [ ] Chưa chọn khách: báo đúng câu, không mở hộp.
- [ ] Khách 50 điểm, bill 20.000, quy đổi 1.000: Sử dụng hết trừ 20.000 (20 điểm), Khách đưa 0, Trả lại 0.
- [ ] Nhập quá điểm đang có bị chặn; Hủy bỏ không đổi gì.
- [ ] Đóng bill: `TRUTICHLUY`, `DIEMGIAM`, quỹ giống hệt khi làm cùng ca đó ở bản desktop.
- [ ] Build 0 lỗi, không cảnh báo mới; `Test-Rules.ps1` đạt; file mới không quá 500 dòng. Selftest chỉ chạy khi
  Chiến đồng ý.

## 7. Kế hoạch
1. Hộp chọn khách và gắn vào hóa đơn.
2. Form khách cảm ứng.
3. Ô và hộp trừ tích lũy, nối vào `PointsMoney` của yêu cầu thanh toán (đang ghi cứng 0).

## 8. Đã chốt (Chiến duyệt các đề xuất, 11/12/2026)
1. **(Tiền)** Bản gốc đổi khách thì đặt lại giảm giá từng dòng theo **nhóm khách** (bỏ khách thì về 0%, mất cả giảm
   giá đã chỉnh tay). Màn bán hàng của bản mới hiện không làm việc này, cả desktop lẫn cảm ứng. Đề xuất: giữ như
   bản mới ở đợt này, làm giảm giá theo nhóm thành việc riêng cho cả hai màn. Đã làm:
   [giam-gia-nhom-khach.md](giam-gia-nhom-khach.md) (thay quyết định này).
2. Chỉnh sửa ở bản gốc sửa khách nào khi hóa đơn chưa có khách: chưa kiểm. Đề xuất như §2.
3. Có cần các nút Trước, Sau, Tạo mới, Sao chép, Xóa, Lưu & Mới trên form khách không? Đề xuất: không.
