# Nghiệm thu, kế hoạch, rủi ro

Xem [index.md](index.md), [nghiep-vu.md](nghiep-vu.md), [giao-dien.md](giao-dien.md).

## 1. Tiêu chí nghiệm thu

### Đợt 1

- [ ] Mở màn thì vào sẵn chế độ "Tất cả thao tác", khoảng ngày hôm nay → hôm nay.
- [ ] Lưu vết danh mục (ví dụ thêm rồi xóa một nhà cung cấp) **hiện được** ở chế độ Tất cả. Dòng "Xóa nhà cung cấp: …" ở mức Nghiêm trọng, dòng "Thêm mới …" ở mức Bình thường.
- [ ] Hủy bill: Nghiêm trọng. Xóa món, giảm món, đổi giá, giảm giá mặt hàng: Cảnh báo. Chuyển bàn, gộp bàn, chuyển món, trả đồ: Lưu ý. Mở bàn, thêm món, in: Bình thường.
- [ ] Dòng có `PHANLOAI` ngoài 0–16 hoặc `NOTE` rỗng không làm lỗi, và hiện mức Bình thường.
- [ ] Lọc tài khoản, chức năng, mức độ, ô gõ và nút "Chỉ dòng cảnh báo" cộng dồn đúng. Số đếm ở chân màn khớp số dòng đang hiện.
- [ ] Sắp mới nhất lên trên. Có hơn 5.000 dòng thì chỉ hiện 5.000 dòng mới nhất, kèm câu báo.
- [ ] Nhấp đúp một dòng có hóa đơn thì chuyển sang chế độ Theo hóa đơn và chọn đúng bill đó, kể cả bill ngoài khoảng ngày.
- [ ] Chế độ Theo hóa đơn chạy y như trước: hai nhánh hóa đơn, màu trạng thái bill, Số HĐ, lọc. Riêng màu dòng chi tiết theo bảng mức độ mới.
- [ ] Xóa toàn bộ lưu vết xong thì còn đúng 1 dòng "Xóa toàn bộ lưu vết: n dòng", mức Nghiêm trọng, đúng tài khoản. Có dòng này kể cả khi cấu hình đang tắt lưu vết.
- [ ] Các câu ghi `Khac` hiện có đều mở đầu bằng động từ theo quy ước nghiep-vu.md §3. Có bảng kiểm trong brief.
- [ ] Đổi bảng màu khi đang mở màn thì màu dòng và chú thích đổi theo. Không cuộn dọc ở 1366×768, không vỡ ở 125% DPI.
- [ ] Không file `.cs` mới nào quá 500 dòng. Không SQL trong View. Test-Rules đạt. Build 0 lỗi, 0 cảnh báo mới.

### Đợt 2

- [ ] Mọi thao tác ở bảng nghiep-vu.md §4 (sau khi kiểm lại) đều ghi lưu vết, theo đúng quy ước §3. Mỗi thao tác có một dòng trong bảng kiểm của brief: thao tác, chức năng, câu mẫu, mức độ dự kiến.
- [ ] Thao tác lỗi hoặc bị hủy giữa chừng thì không sinh dòng lưu vết.
- [ ] Đăng nhập sai mật khẩu sinh một dòng mức Lưu ý, không chứa mật khẩu đã gõ.
- [ ] `NOTE` không chứa mật khẩu, mã bí mật hay số tài khoản ngân hàng đầy đủ.
- [ ] Không đổi bất kỳ luật nghiệp vụ nào. Chỉ thêm lời gọi ghi lưu vết.

## 2. Kế hoạch implement

**Đợt 1** (giao agy, một vòng):
1. Domain: enum `ActivityRiskLevel` (Normal, Notice, Warning, Critical) và thuộc tính `RiskLevel` trên `ActivityLogEntry`.
2. Services:
   - `ActivityRiskRules.Classify`, theo nghiep-vu.md §2.2;
   - bộ lọc theo mức;
   - `ActivityLogger.LoadAllLogs(from, to, account, function, limit)`;
   - `LoadFunctionNames(from, to)`;
   - `DeleteAll` ghi dòng §5;
   - `ActivityKindInfo.ToneOf` chuyển sang gọi quy tắc mới.
3. Data: `ActivityLogRepository.LoadAllLogs`, `LoadFunctionNames`. Sửa `DeleteAll` để có transaction và trả về số dòng.
4. UI:
   - tách `ActivityLogView` theo giao-dien.md §4;
   - thanh lọc chung, hai chế độ, cột Mức độ, màu, tooltip, nhấp đúp, chân màn.
5. Rà các câu `NOTE` loại `Khac` hiện có, sửa đầu câu cho đúng quy ước.

**Đợt 2** (giao agy, có thể chia 2a theo ưu tiên 1 và 2b theo ưu tiên 2–3):
- Kiểm lại danh sách §4.
- Thêm lời gọi ghi lưu vết trong cùng transaction.
- Ghi bảng kiểm vào brief.

Theo chỉ đạo của Chiến, không chạy selftest. Kiểm bằng build, Test-Rules và tự đọc diff.

## 3. Rủi ro

- **R1. Tải chậm khi `TLUUVET` lớn**, vì không được thêm chỉ mục theo `NGAY`. Giảm bằng giới hạn 5.000 dòng và khoảng ngày mặc định một ngày. Nếu vẫn chậm thì báo Chiến, không tự thêm chỉ mục.
- **R2. Xếp mức dựa vào đầu câu `NOTE`.** Câu ghi sai quy ước thì sai mức. Giảm bằng quy ước §3, việc rà ở đợt 1 và bảng kiểm ở đợt 2.
- **R3. Dữ liệu cũ do app gốc ghi** có thể không theo quy ước. Những dòng đó chỉ được xếp mức theo `PHANLOAI`, chấp nhận được.
- **R4. Đợt 2 chạm nhiều dialog** đang ghi DB thẳng. Phải giữ đúng transaction, không đổi luật. Rủi ro lỗi do sửa nhiều chỗ nên chia nhỏ theo ưu tiên.

## 4. Câu hỏi mở (có đề xuất)

| # | Câu hỏi | Đề xuất |
|---|---|---|
| Q1 | Chuyển bàn và gộp bàn đổi từ xanh dương / xanh lá (gốc) sang cam "Lưu ý"? | **Đổi sang cam**: một màu một nghĩa |
| Q2 | Ghi cả đăng nhập **thành công** hay chỉ ghi thất bại? | **Ghi cả hai.** Thành công ở mức Bình thường, thất bại ở mức Lưu ý |
| Q3 | Mặc định mở màn ở chế độ nào? | **Tất cả thao tác** |
| Q4 | Giới hạn mỗi lần tải | **5.000 dòng** |
| Q5 | Ghi dòng "Xóa toàn bộ lưu vết" kể cả khi lưu vết đang tắt? | **Có**, để không ai xóa dấu vết mà không để lại gì |
| Q6 | "Điều chỉnh hóa đơn" (sửa bill đã thanh toán) xếp Nghiêm trọng? | **Có**, vì đụng tiền đã chốt |
