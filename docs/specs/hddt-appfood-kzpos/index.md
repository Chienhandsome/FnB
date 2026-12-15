# Spec: HĐĐT và AppFood học theo flow KZPOS (12 điểm)

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 15/12/2026; Q1–Q5 chốt theo đề xuất, xem §4). Giao agy theo §6.
- Base: `main` @ `67bec37`.
- Loại: **nặng** (phát hành hóa đơn thật; các điểm 10, 11 chạm tiền/kho nên tách câu hỏi ở §4; điểm 7 đã có sẵn, chỉ hỏi công tắc hiển thị, chưa có luật thì không làm).
- Nguồn: `temp/lien-ket-hddt-appfood-kzpos-14-12.md` §4 (khám phá KZPOS 14/12). Chiến chốt 14/12 (`docs/work/yeu-cau-14-12-toi.md` #10): phủ **cả 12 điểm**; điểm 8 (webhook AppFood) thay bằng đường offline đã có (polling, [`../appfood-polling/`](../appfood-polling/index.md)).
- Là **sửa đổi 5** của [`../hoa-don-dien-tu/`](../hoa-don-dien-tu/index.md) và **P3** của AppFood ([`../appfood/`](../appfood/index.md), [`../appfood-polling/`](../appfood-polling/index.md)). Luật tiền, thuế, chống trùng, trạng thái HĐĐT, 7 trạng thái đơn AppFood **giữ nguyên**; file này chỉ thêm/đổi phần ghi dưới đây.

## 1. Hiện trạng FnB và việc cần làm theo từng điểm

Cột "Có rồi" kiểm trên `67bec37` (code + brief). "Việc" là phần thiếu, chi tiết ở §2 (HĐĐT) và §3 (AppFood).

| # | Điểm KZPOS | Có rồi trong FnB | Việc |
|---|---|---|---|
| 1 | 3 lớp an toàn: Lưu → Kiểm tra kết nối (không phát hành) → Bật phát hành riêng; trạng thái trên thẻ | Lưu khi "Đang dùng" bắt buộc đã kiểm tra kết nối; Kiểm tra kết nối chỉ xác thực | §2.1: tách **Lưu thông tin** (không cần kiểm) khỏi **Bật phát hành**; trạng thái 4 mức hiện ở danh sách cửa hàng |
| 2 | Tự đọc Mẫu số/Ký hiệu sau kết nối; Bkav khóa "Bkav tự cấp" | Nút "Lấy danh sách" + nhập tay (sửa đổi 3) | §2.2: Kiểm tra kết nối thành công thì **tự** lấy danh sách và chọn sẵn khi chỉ có 1 dải; Bkav hiện ô chỉ đọc |
| 3 | 2 chế độ phát hành tường minh; MobiFone Serial + Loại hóa đơn; Bkav Tạo / Tạo & ký HSM | Thủ công / Tự động (sửa đổi 4); MobiFone có "Serial chứng thư"; Bkav có ô chữ "Bkav tự ký" (có/không) | §2.3: Bkav đổi ô chữ thành 2 nút chọn; MobiFone thêm "Loại hóa đơn" (§4 Q5) |
| 4 | Cổng chờ sẵn cho nhà chưa có adapter | MISA, FPT "(chưa hỗ trợ)" trong hộp chọn | §2.4: hiện như mục riêng có câu báo minh bạch, không có ô nhập |
| 5 | Nút "Xuất HĐĐT — chỉ chọn khi khách cần lấy" ở màn Thanh toán; người mua từ hồ sơ khách | Xuất tay ở Danh sách HĐĐT / Quản lý bán hàng; Tự động dùng người mua mặc định; hộp Thanh toán không đổi | §2.5: ô chọn trong hộp Thanh toán → bill vào hàng đợi với người mua của khách gắn bill. §4 Q1 |
| 6 | Báo cáo HĐĐT: 4 ô tổng + bảng có Nhà cung cấp/Trạng thái, lọc kỳ + chi nhánh | Danh sách HĐĐT có lọc kỳ/cửa hàng/trạng thái, dòng tổng | §2.6: thêm dải 4 ô tổng trên lưới; xuất Excel |
| 7 | VAT 2 tầng: % theo bill + VAT theo nhóm món | **Có cả hai:** % theo bill (`TILETHUE`, nút VAT); thuế suất riêng theo nhóm ở hộp nhóm mặt hàng, kế thừa nhóm cha, lưu file phụ (Trạm chế biến [`nghiep-vu.md` §5](../tram-che-bien/nghiep-vu.md)); bill tính theo nhóm (`GroupTaxRateResolver`, `OrderCalculator`); HĐĐT nhiều thuế suất ([`hddt-nhieu-thue-suat.md`](../tram-che-bien/hddt-nhieu-thue-suat.md), `EInvoiceCalculator.MultiRate`) | Chỉ thiếu công tắc "Hiển thị VAT theo nhóm" của KZPOS → hỏi §4 Q2 |
| 8 | Webhook AppFood theo tenant + key | Polling (P2, đã code, giả lập); Secret DPAPI, để trống = giữ cũ | §3.1: chỉ đổi chữ gợi ý ô bí mật thành "Đã lưu — để trống nếu không đổi" (cả HĐĐT). Không làm webhook |
| 9 | Mapping món / combo / NVL trong hộp nền tảng | Tab Ánh xạ món (món hãng ↔ mặt hàng POS) | §3.2: thêm loại Combo (đích = mặt hàng combo). NVL **không làm** (§4 Q3) |
| 10 | Tự nhận → trừ kho → in bếp; nhắc đơn mới theo chu kỳ, âm KDS | Tự nhận + in chế biến (P2); chuông + âm báo một lần (13/12) | §3.3: nhắc lặp theo chu kỳ khi còn đơn Mới. Trừ kho chờ §4 Q4 |
| 11 | Đơn AppFood về Bán nhanh, mỗi đơn một bill; 4 tab; báo cáo so sánh app + hủy | Không tạo bill (P1 Q3 chưa chốt); lọc trạng thái | §3.4: 4 tab nhanh trên màn đơn; báo cáo AppFood. Tạo bill chờ §4 Q4 |
| 12 | Trạng thái kết nối luôn thấy trên thẻ; chi nhánh nhận đơn theo nền tảng | Cột Kết nối, chip trên tab Đơn hàng, chấm đỏ chuông | §3.5: thẻ nền tảng ghi "Đã bật · <tên tài khoản>" / OFF; ô Cửa hàng nhận đơn |

Điểm KZPOS yếu, FnB **không** học (tài liệu nguồn §4 cuối): kiểm tra kết nối sai không báo; chọn Xuất HĐĐT khi phát hành tắt thì im lặng; xóa mapping không bền; không hoa hồng/thu hộ.

## 2. Hóa đơn điện tử

### 2.1. Ba lớp an toàn (điểm 1)
- Ô "Đang dùng" đổi tên **"Bật phát hành"**. Thứ tự: **Lưu thông tin** (lưu được khi chưa kiểm, chỉ cần đủ ô bắt buộc) → **Kiểm tra kết nối (không phát hành)** → **Bật phát hành** (chỉ bấm được khi lần Kiểm tra kết nối gần nhất của đúng thông tin đang lưu thành công và đã chọn dải ký hiệu).
- Sửa ô tài khoản/mật khẩu/MST sau khi đã bật: lưu xong tự **tắt phát hành**, phải kiểm lại (ghi nhật ký "Tắt do đổi thông tin").
- Trạng thái mỗi cửa hàng (cột cạnh tên ở danh sách bên trái, chấm màu theo token): **Chờ cấu hình** (xám) / **Đã lưu, chưa kiểm** (vàng) / **Kết nối được, chưa bật phát hành** (xanh dương) / **Đang phát hành · Thủ công|Tự động** (xanh lá) / **Lỗi kết nối** (đỏ, rê chuột xem lỗi).
- Kiểm tra kết nối **luôn** hiện kết quả bền dưới nút (thành công: tên đơn vị/MST nhà cung cấp trả; lỗi: câu lỗi đã phân loại theo `nha-cung-cap.md` §5), không dùng toast.
- Không đổi dữ liệu: dùng cột `HDDT_KETNOI` có sẵn (`DANGDUNG` = Bật phát hành); thêm cột giờ/kết quả kiểm gần nhất và băm thông tin đã kiểm (nâng schema file HĐĐT lên 4, `ALTER TABLE` khi mở như sửa đổi 4).

### 2.2. Tự đọc mẫu số/ký hiệu (điểm 2)
- Kiểm tra kết nối thành công → tự gọi lấy dải ký hiệu (nhà có API); 1 dải thì chọn sẵn, nhiều dải thì mở danh sách chọn; không có API (EasyInvoice) giữ nhập tay.
- Ô Mẫu số/Ký hiệu khi chưa kết nối ghi gợi ý "Tự đọc sau khi kiểm tra kết nối", vẫn nhập tay được.
- Bkav: thay 2 ô bằng dòng chỉ đọc "Mẫu số, ký hiệu: Bkav tự cấp".

### 2.3. Chế độ phát hành theo nhà (điểm 3)
- Chung: giữ Thủ công / Tự động sau thanh toán (sửa đổi 4), thêm một dòng giải thích dưới mỗi lựa chọn như KZPOS.
- Bkav: ô chữ "Bkav tự ký" đổi thành 2 nút chọn **Tạo hóa đơn** (đẩy sang Bkav ký) / **Tạo & ký HSM** (chỉ khi tài khoản Bkav đã có HSM). Giá trị lưu giữ nguyên khóa cũ (`có`/`không`).
- MobiFone: giữ Serial chứng thư; thêm **Loại hóa đơn** nếu Chiến chọn ở §4 Q5. Tự động với MobiFone vẫn chặn (sửa đổi 4 Q2).

### 2.4. Cổng chờ sẵn (điểm 4)
- MISA, FPT (và nhà thêm sau) hiện trong hộp chọn với nhãn "Cổng chờ sẵn"; chọn thì phần bên phải chỉ có câu: "Đã dành chỗ cho <nhà>, chưa có kết nối phát hành. Không ảnh hưởng các nhà khác." và không có ô, không có nút Lưu.

### 2.5. Xuất HĐĐT từ hộp Thanh toán (điểm 5)
- Hộp Thanh toán (desktop và cảm ứng) thêm nút bật/tắt **"Xuất HĐĐT"** với chú thích "Chỉ chọn khi khách cần lấy hóa đơn". Chỉ hiện khi cửa hàng của bill đang phát hành (§2.1). Không đổi tiền, không đổi luồng ghi bill.
- Bật + bấm Thanh toán: sau khi bill ghi xong, bill vào hàng đợi của sửa đổi 4 (dùng lại `HDDT_TUDONG`, luật thử lại, Cần xuất tay), **cả khi cửa hàng đang ở chế độ Thủ công**. Người mua: theo §4 Q1.
- Bill có khách gắn mà khách thiếu thông tin bắt buộc (§4.2 phần chung: có MST mà thiếu tên đơn vị/địa chỉ): **trước** khi ghi bill mở hộp người mua **điền sẵn từ khách** (Tên đơn vị = tên khách, MST, Địa chỉ, Email), 3 nút: "Đồng ý" (thanh toán, xuất với thông tin vừa nhập; chỉ lưu vào file HĐĐT, không ghi ngược `DKHACHHANG`), "Thanh toán, xuất HĐĐT sau" (bill vào Cần xuất tay), "Quay lại". Không bỏ qua lặng lẽ. (Chiến chốt 15/12/2026, thay cho hộp cảnh báo 2 nút.)
- Cửa hàng ở chế độ Tự động: nút này ẩn (mọi bill đã tự xuất).

### 2.6. Báo cáo trong Danh sách HĐĐT (điểm 6)
- Trên lưới thêm dải 4 ô tổng theo bộ lọc đang chọn, chỉ tính dòng **Thành công** (không tính Đã bị thay thế): **Số bill có HĐĐT**, **Tiền hàng trước thuế**, **Tổng tiền có thuế**, **Tổng thuế**. Số lấy từ `HDDT_HOADON` (tổng trước thuế, tiền thuế, tổng thanh toán đã lưu), không tính lại.
- Nút **Xuất Excel** lưới đang lọc (dùng `in-xuat-excel` sẵn có).
- Không tách menu Báo cáo riêng (tránh trùng); thẻ báo cáo trên trang chủ không đổi.

## 3. AppFood

### 3.1. Ô bí mật (điểm 8)
- Ô bí mật đã lưu (Client Secret AppFood, mật khẩu/token HĐĐT) để trống, chữ gợi ý **"Đã lưu — để trống nếu không đổi"**; chưa lưu thì "Nhập khi đối tác cấp". Hành vi giữ nguyên (trống = giữ cũ).
- Webhook: không làm. Đường nhận đơn vẫn là polling (P2); relay đám mây và P2a theo spec riêng.

### 3.2. Ánh xạ combo (điểm 9)
- Tab Ánh xạ món thêm cột **Loại**: Món / Combo. Combo: món hãng ↔ một mặt hàng POS là combo (`DMATHANG` có dòng con combo). In chế biến tách dòng con như bán tại quầy.
- Nút **Thêm tay** (admin, đã có) cho phép tạo ánh xạ trước khi có đơn, nhập mã món hãng + chọn mặt hàng, như KZPOS.
- Xóa ánh xạ: hỏi xác nhận, ghi xuống file ngay (khác KZPOS).
- NVL: không làm (§4 Q3).

### 3.3. Nhắc đơn mới (điểm 10)
- Tab Cấu hình thêm **"Nhắc lại đơn Mới sau (giây)"**: 0 = chỉ báo một lần (như hiện nay), mặc định 0. >0: còn đơn Mới chưa xử lý thì phát lại âm báo theo chu kỳ, lưu theo máy.
- Chuỗi tự nhận giữ như P2 (Xác nhận → in chế biến). "Trừ kho" chỉ thêm khi Chiến chốt §4 Q4.

### 3.4. Màn đơn và báo cáo (điểm 11)
- Tab Đơn hàng thêm 4 nút lọc nhanh trên lưới: **Tất cả**, **Chờ nhận** (Mới), **Đã nhận** (Đã nhận → Hoàn tất), **Đã hủy** (Từ chối + Đã hủy). Bộ lọc trạng thái chi tiết giữ.
- Tab mới **Báo cáo** (ai xem được tab Đơn hàng thì xem được): lọc kỳ + cửa hàng; ô Tổng đơn, Tổng tiền hãng thu, Tổng món, Đơn hủy/món hủy; bảng theo nền tảng (số đơn, tiền, % hủy); xuất Excel. Nguồn: `_APPFOOD.FDB`, không đọc `TDONHANG`.
  - Định nghĩa (Chiến chốt 15/12/2026): **Tiền hãng thu** = tổng `AF_DONHANG.TONGTHU` của đơn không hủy (không cộng đơn Từ chối/Hủy). **Đơn hủy** = đơn trạng thái Từ chối hoặc Hủy. **Món hủy** = tổng `AF_DONCHITIET.SOLUONG` của các đơn hủy (chưa có cột hủy từng món). **% hủy** = đơn hủy / tổng đơn.
- Tạo bill Bán nhanh cho mỗi đơn: chờ §4 Q4.

### 3.5. Thẻ nền tảng và cửa hàng nhận đơn (điểm 12)
- Bảng 4 nền tảng ở tab Cấu hình hiện như thẻ: tên + chấm màu + **"Đã bật · <tên tài khoản>"** / **"Chưa bật"** + ON/OFF; chip trên tab Đơn hàng giữ như P2.
- Ô **Cửa hàng nhận đơn** cho mỗi nền tảng (chỉ hiện khi chia cửa hàng; P1 Q6). Đơn hãng ghi cửa hàng theo ô này.

## 4. Câu hỏi cho Chiến (chạm tiền/thuế/kho, hỏi lần lượt)

**Chiến chốt 15/12/2026:** cả 5 câu theo đề xuất — Q1 lấy người mua từ khách gắn bill, không gắn khách thì mở hộp người mua nhỏ trước khi ghi bill; Q2 không làm công tắc; Q3 bỏ ánh xạ NVL; Q4 giữ như cũ (không tạo bill, không trừ kho); Q5 MobiFone dòng chỉ đọc "Hóa đơn có mã khởi tạo từ máy tính tiền".

- **Q1 (điểm 5) Người mua khi bật Xuất HĐĐT ở hộp Thanh toán.** Ví dụ: bàn 5 gắn khách "Cty ABC", MST 0101234567, địa chỉ có sẵn. Đề xuất: lấy thẳng từ khách gắn bill; bill không gắn khách thì mở hộp người mua nhỏ (Tên đơn vị, MST, Địa chỉ, Email) **trước** khi ghi bill, chỉ lưu vào file HĐĐT. Không thêm cột "Tên công ty" vào `DKHACHHANG` (giữ schema).
- **Q2 (điểm 7) Công tắc "Hiển thị VAT theo nhóm".** Thuế theo nhóm **đã có** (bản nháp trước ghi nhầm là chưa có, đã sửa): nhóm đặt thuế suất riêng thì bill và HĐĐT tính theo nhóm, nhóm không đặt thì theo % của bill. Ví dụ bill Cà phê 50.000 (nhóm 8%) + Bia 100.000 (nhóm 10%), giá đã gồm thuế, không giảm giá: thuế theo nhóm 3.704 + 9.091 = 12.795; cả bill 8% là 11.111. KZPOS có thêm công tắc "Hiển thị VAT theo nhóm" trong Cài đặt quy trình bán hàng; chưa rõ nó chỉ ẩn/hiện ô thuế ở hộp nhóm hay bật/tắt cả cách tính. Đề xuất: **không làm** đợt này (đặt thuế suất ở nhóm đã là công tắc thật); nếu cần thì chỉ ẩn/hiện ô "Thuế suất riêng" ở hộp nhóm, không đổi cách tính.
- **Q3 (điểm 9) Ánh xạ NVL.** AppFood hiện không trừ kho nên ánh xạ NVL chưa có tác dụng. Đề xuất: bỏ.
- **Q4 (điểm 10, 11) Đơn AppFood thành bill Bán nhanh + trừ kho.** Ví dụ đơn GrabFood 2 trà sữa × 45.000, hãng thu hộ 90.000, hoa hồng 25%. Bill ghi doanh thu 90.000 hay 67.500? Ghi thu chi khoản hãng còn nợ? Đây là P1 Q3 chưa chốt. Đề xuất: giữ như hiện nay (không tạo bill, không trừ kho) tới khi có câu trả lời riêng.
- **Q5 (điểm 3) MobiFone "Loại hóa đơn"** (Có mã CQT / Không mã / Có mã từ MTT). FnB đang cố định "khởi tạo từ máy tính tiền" (Có mã từ MTT). Đề xuất: không thêm ô, ghi rõ dòng chỉ đọc "Hóa đơn có mã khởi tạo từ máy tính tiền".

## 5. Nghiệm thu (rút gọn)

- AC1: Lưu thông tin giả không cần kiểm; trạng thái "Đã lưu, chưa kiểm"; ô Bật phát hành mờ.
- AC2: Kiểm tra kết nối sai → câu lỗi hiện bền dưới nút; đúng (giả lập) → tự lấy dải, 1 dải chọn sẵn; Bật phát hành bấm được.
- AC3: Đổi mật khẩu sau khi bật → tự tắt phát hành, nhật ký ghi lý do.
- AC4: MISA chọn → chỉ câu cổng chờ, không có nút Lưu.
- AC5: Hộp Thanh toán: cửa hàng chưa phát hành → không thấy nút; Thủ công + bật nút → bill vào hàng đợi, xuất thành công (giả lập); khách thiếu địa chỉ → báo trước khi ghi bill.
- AC6: 4 ô tổng khớp tổng cột của dòng Thành công; Đã bị thay thế không cộng.
- AC7: Ánh xạ Combo in chế biến tách dòng con; xóa ánh xạ đóng/mở lại vẫn mất.
- AC8: Nhắc lại 15 giây phát âm báo lặp khi còn đơn Mới, dừng khi hết.
- AC9: 4 nút lọc nhanh và tab Báo cáo khớp số đơn theo trạng thái; Excel mở được.
- AC10: Thẻ nền tảng ghi đúng tên tài khoản; Cửa hàng nhận đơn ghi vào đơn mới.
- Chung: 1366×768, 125% DPI không cuộn dọc; 5 bảng màu; build + Test-Rules đạt.

## 6. Kế hoạch (sau khi duyệt)

Chia 4 phiếu agy (mỗi phiếu một patch): (a) HĐĐT §2.1–2.4 + §3.1; (b) HĐĐT §2.5 hộp Thanh toán; (c) HĐĐT §2.6; (d) AppFood §3.2–3.5. Điểm 7 (chỉ công tắc hiển thị) và phần chờ Q4 không vào phiếu nào tới khi Chiến chốt.
