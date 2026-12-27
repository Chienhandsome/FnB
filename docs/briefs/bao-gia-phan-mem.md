# Brief: Báo giá phần mềm Kivaro

Ngày 24/12/2026, base `c1a1408`. Khôi nhờ Chiến làm. Bản chính: `bao-gia/bao-gia-kivaro.html` (Chiến đổi từ Excel sang HTML). Bản Excel cũ: `bao-gia/Bao-gia-Kivaro-nhap.xlsx`.

## Đã làm
- Trang HTML một file, không cần mạng: bảng tổng 9 phần mềm, trang từng phần mềm, phiếu tạm tính, in một trang A4. Sửa giá ở khối `PHAN_MEM`.
- 3 gói, giá một năm: Cơ bản 2.000.000, Chuyên nghiệp 3.200.000, Cao cấp 4.500.000. Ngày 27/12 Chiến hạ thêm 10% mọi giá (gói, module, máy con) rồi chê số lẻ, Claude làm tròn; trước đó là 2.300.000 / 3.500.000 / 5.000.000, lấy thấp hơn các bên khoảng 15%. Trung bình giá mua 1 năm: gói thấp 2.904.000 (KiotViet, CukCuk, Sapo, iPOS), gói giữa 4.112.000 (KiotViet, CukCuk, Sapo), gói cao 5.934.000 (KiotViet, CukCuk). Không tính POS365 (đang mua 1 tặng 1) và DanTriSoft (mua một lần). Không tính tiền theo điện thoại. Vẫn mua lẻ được module.
- Trà Sữa: bán riêng (Chiến chốt 27/12), tách khỏi FnB. Gói, module và giá bằng FnB vì Khôi xếp hai bản chung một bảng gói. Không ghi gọi món bằng điện thoại: điện thoại chưa chọn được ly có size (đợt 5 của spec Trà Sữa). Máy chủ key còn phải thêm mã `KIVARO-TRASUA`.
- Trả theo tháng (Khôi muốn thêm 27/12, để khách khỏi ngại số tiền gói năm): giá tháng = giá năm chia 10 cho gói, module, máy con; trả năm lợi 2 tháng (Claude đề xuất, Chiến đồng ý 27/12). Sửa ở `CHIA_THANG`. Trang mở sẵn Theo tháng, chọn 1 đến 9 tháng, không đặt mức mua tối thiểu (Chiến chốt 27/12); PDF ra theo cách trả đang chọn.
- Bán hàng (Khôi gọi là Shop), Salon, Nail, Spa, Beauty: chức năng 3 gói theo danh sách Khôi đưa 25/12 (bảng `NAM_BAN`). Khôi để Chiến quyết giá, Chiến bảo Claude dựa vào FnB: Bán hàng, Spa, Beauty bằng FnB; Salon, Nail 1.800.000 / 2.900.000 / 4.100.000. Giá mua lẻ ở `MUA_LE`. Mọi phần mềm đều có máy con, cùng bậc giá. Karaoke, Bida chưa làm, ghi "Sắp có".
- Đối chiếu 25/12, giá mua 1 năm: KiotViet cùng một mức cho nhà hàng, bán lẻ, làm đẹp (3.240.000 / 3.960.000 / 5.880.000); MySpa 1.188.000 (chỉ tóc, nail) / 2.388.000 / 4.788.000; SalonHero từ 3.468.000.
- Bản Excel còn theo cách tính cũ (gói cơ bản + module + thiết bị), không cập nhật.
- Style: Chiến chọn mẫu Ảnh quán (24/12). Ba mẫu ban đầu ở `bao-gia/mau-bao-gia-A4.pdf`.
- Hai bản in, mỗi bản một trang A4 (Chiến chốt tách 24/12), dựng ở hàm `a4()`:
  - **Bảng giá chung:** đủ 3 gói, bảng so sánh, giá mua lẻ, giá 2 năm.
  - **Báo giá riêng:** chỉ gói đã chọn, chức năng được dùng, chi tiết giá. Đã bỏ tên quán, người báo giá, chỗ ký (Chiến chốt 27/12: chỉ để khách biết giá). Dòng gợi ý gói cao hơn tắt sẵn, có ô bật.
  - Mỗi bản có nút **Xuất PDF** (27/12) tải thẳng tệp PDF, không cần mạng: vẽ tờ A4 thành ảnh 300 điểm/inch, chữ trong tệp không bôi chọn được. Đã thử 12 tệp trên Edge, chưa thử trình duyệt khác.
- Chỉ một mô hình: 1 máy chủ và từ 0 đến nhiều máy con; đã bỏ mục Thêm PC dữ liệu riêng (Chiến chốt 24/12). Máy con (Khôi gợi ý): tính riêng, giá theo bậc mỗi năm: máy 1-2 450.000, máy 3-5 350.000, từ máy 6 250.000. Khối `mayCon`. Từ 25/12 để `banMayCon:true` (Chiến bảo cập nhật): cộng vào tổng. Muốn quay lại "Sắp có" thì đổi thành `false`.
- Liên hệ (Chiến bảo 27/12): link Messenger `m.me/kivarosoft`, giống nút chat trên kivarosoft.tech; bấm được trong PDF. Sửa ở `LIEN_HE`; tên, điện thoại, Zalo để trống thì không hiện. Phần mềm khác muốn ảnh và biểu tượng riêng thì phải thêm.

## Chưa chốt
- Mọi mức giá là số tạm; nhãn "Bản nháp, giá tạm" trên trang và PDF đã bỏ (Chiến bảo 27/12). Chân trang (Claude đề xuất, Chiến đồng ý 27/12): phần mềm không chịu thuế GTGT (Luật 48/2024/QH15, cần kế toán xác nhận), miễn phí cài đặt và hướng dẫn, tận nơi trong nội thành TP.HCM, nơi khác từ xa (theo lời hứa trên kivarosoft.tech). Module và bậc giá máy con chưa có giá bên khác để so, giữ số cũ. Giảm 10% khi mua từ 2 năm do Claude tự đặt.
- Khôi: đồng ý bỏ tiền theo điện thoại không, danh sách phần mềm và module, thông tin công ty.

## Lưu ý khi bán
- App chưa khóa được theo gói hay module: key hợp lệ là mở hết. Cần làm trước khi bán theo gói.
- Máy con: code đã lên `main` (`570eec9`) nhưng mới thử trên một PC. Chưa giao cho khách được tới khi thử trên PC thứ hai và trang cấp key có ô "Số máy con" (`docs/yeu-cau-trang-cap-key.md`, chưa gửi Khôi). Xem `docs/briefs/may-chu-may-con.md`.
- Hóa đơn điện tử chưa thử với máy chủ thật; màn hình bếp, màn hình phụ, TV còn phải thử trên thiết bị thật.

## Đã kiểm
- Cả hai cách trả tháng, năm. FnB và Trà Sữa: dò 192 cách chọn mỗi bản (3 gói × 64 tổ hợp module, 0-12 máy con, 1-4 năm), cả khi `banMayCon` tắt và bật: tiền đúng, còn ít nhất 7 mm trước chân trang.
- Xuất PDF bằng Edge 10 trường hợp mỗi bản FnB, Trà Sữa và 6 trường hợp của Bán hàng, Salon, Spa: đều 1 trang. 5 bản mới khớp từng ô với danh sách của Khôi; dò 75 cách chọn mỗi bản, tiền đúng.
- Chưa bấm tay hai nút in, chưa in ra giấy, chưa mở trên điện thoại thật.
