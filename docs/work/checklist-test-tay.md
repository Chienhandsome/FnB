# Checklist test tay (bản nháp 07/12/2026, base `58d9b49`)

Nguồn: `docs/specs/QUEUE.md` (mục "Chờ Chiến bấm thử"), `su-dung-dich-vu.md` §3.6–§3.8 và §7, `cong-no.md` §2 và §6, các brief. Số liệu ví dụ lấy nguyên từ spec; chỗ nào spec không ghi số thì cột "Kết quả đúng" trỏ về spec, không đoán.

## 0. Chuẩn bị (làm một lần)
- [ ] Chạy trên **bản copy** `DATA.FDB` (ghi rõ đường dẫn), không dùng DB thật. Sao lưu bản copy trước khi test để quay lại.
- [ ] Đóng hẳn app đang chạy trước khi build/F5 (tránh khóa DLL).
- [ ] Dữ liệu thử cần có: ≥ 2 khu vực, vài bàn, vài mặt hàng (có 1 mặt hàng 2 đơn vị tính, 1 combo, 1 mặt hàng tạm khóa), 1 kho, 2 khách có hồ sơ (A, B) + dùng khách vãng lai, 1 nhà cung cấp, 1 tài khoản ngân hàng, 1 voucher, 1 thẻ trả trước.
- [ ] Tài khoản thử: admin, và một tài khoản thường (kiểm quyền).
- [ ] Cấu hình `SCONFIG` hiện hành (spec §3.10): ghi lại giá trị `ChoPhepKhachNo`, `CoThanhToanChuyenKhoan`, `CoThanhToanVoucher`, `SuDungTheTraTruoc`, `SuDungDiemTichLuyDeThanhToan`, `ThoiGianChoPhepHuyBill` trước khi test. Ca nào cần bật/tắt cờ thì ghi cờ vào cột Ghi chú.
- [ ] Mỗi ca ghi: đạt/lỗi, ảnh chụp nếu lỗi, số liệu thực tế.
- **Đã nạp 07/12 qua giao diện (bản copy DB):** nhóm hàng "Tra sua"; 4 mặt hàng (Tra dao 30.000/12.000, Tra sua tran chau 35.000/15.000, Ca phe sua 25.000/9.000, Banh flan 12.500/5.000; ĐVT cái, loại kiểm kho); phiếu nhập `PN26/00001` 20 cái mỗi loại, không NCC, tổng 820.000 (khớp tay, ca 6.1 đạt phần tổng); nhóm khách "Khach quen" + Khach A (`KH00001`), Khach B (`KH00002`). Chưa có: NCC, mặt hàng 2 ĐVT, combo, bàn thứ hai, voucher, thẻ trả trước, tài khoản ngân hàng.
- **Lỗi nghi ngờ 07/12 (chưa kết luận, cần Chiến bấm bằng chuột thật để xác nhận):** ở màn Sử dụng dịch vụ, bấm chuột (do công cụ điều khiển giả lập) vào "<< Thêm", "+", nhấp đôi món, "Thanh toán", "Hủy bill" không có phản hồi (không thêm dòng, không hộp thoại, không thông báo). Phím tắt F11 (Thanh toán) và F9 (Đóng bill không in) chạy bình thường; ô Tìm + Enter thêm món được; "Bắt đầu" bấm chuột được. Đã loại trừ: bill tạo lúc DB trống (bill 122600001 bị xóa khỏi bản copy DB bằng SQL, bill mới 122600002 vẫn lỗi y vậy), khóa bàn do bản app trùng (đã khởi động lại). Có thể do cách giả lập chuột, chưa chắc là lỗi của app.
- **Cần Chiến quyết (công nợ, 07/12):** (1) Hộp Thu nợ theo đơn chỉ liệt kê bill có còn nợ dương, bỏ qua bill âm (thu kèm nợ cũ, CONGNO −40.000) nên "Tổng nợ hiện tại 0" mà vẫn cho thu 40.000 → khách thành dư −40.000 (Công nợ Khach A hiện −40.000). (2) Số tiền thu lớn hơn tổng phân bổ thì lưu im lặng theo tổng phân bổ. Spec `cong-no.md` §6.5 chưa nói hai chỗ này.
- **Thao tác test chuyển/gộp bàn 07/12:** bản copy DB chỉ có Bàn 1 nên đã thêm Ban 2, Ban 3 (Tầng 1) bằng SQL. Nút Chuyển bàn/Gộp bàn không nhận chuột giả: bấm 1 lần để lấy focus rồi nhấn Space mới mở; chọn bàn trong hộp phải double-click; nút Có/Không bấm chuột được. Chưa thử 3.5–3.12.
- **Ghi chú thao tác 07/12:** ở màn Sử dụng dịch vụ, ô Khách (F12) chọn bằng bàn phím được (F12, Down, Tab); bấm chuột chọn trong danh sách không chọn được. Hộp thanh toán: ô Khách hàng cũng vậy.
- **Ghi nhận khác 07/12:** Chi tiết hoạt động ngày hiện phiếu nhập `PN26/00001` không NCC là "Còn nợ 820.000" và "NỢ NHÀ CUNG CẤP 820.000". Cần đối chiếu với app gốc xem phiếu không NCC có tính vào nợ NCC không.
- **Phát hiện 07/12:** `Kazuko_FnB/Database/DATA.fdb` (bản dev, đã sao lưu thành `DATA.backup-truoc-test-0712.fdb` cùng thư mục) gần như trống: 1 khu vực "Tầng 1", 1 bàn, Danh mục mặt hàng 0 dòng. Chưa test được gọi món/thanh toán/kho/công nợ cho tới khi có dữ liệu thử (xem mục "Dữ liệu thử cần có").

Cách kiểm chéo sau mỗi ca có tiền: mở **Tồn quỹ**, **Tồn kho**, **Công nợ khách** và xem số đổi đúng như dự kiến.

---

## 1. Sử dụng dịch vụ: bàn và gọi món (#34)

| # | Thao tác | Kết quả đúng | Đạt |
|---|---|---|---|
| 1.1 | Mở màn, đếm tab khu vực và bàn | Đúng số khu vực/bàn đang bật; bàn sắp theo tên | [ ] |
| 1.2 | Mở bàn trống | Có bill mới; mở lần hai cùng bàn báo "Bàn này đang có khách" | [~] 07/12: mở được bill `122600001`, Giờ vào/Ngày đúng. Bấm Bắt đầu lần hai thì nút bị mờ, không hiện thông báo (khác spec? cần hỏi Chiến). Bill này còn nằm trên Bàn 1 trong bản copy DB |
| 1.3 | Gọi món A rồi gọi lại A | Gộp dòng theo luật spec §3.4 | [x] 07/12: thêm "Tra dao" hai lần → 1 dòng SL 2 = 60.000. **Chỉ thêm được qua ô Tìm (F3) + Enter**; chọn dòng trong danh sách rồi bấm "<< Thêm", "+", hoặc nhấp đôi đều không thêm món (xem mục Lỗi nghi ngờ) |
| 1.4 | Gọi mặt hàng tạm khóa | Bị chặn | [ ] |
| 1.5 | Gọi combo; đổi SL cha | Sinh dòng con đơn giá 0; đổi SL cha thì con đổi theo | [ ] |
| 1.6 | Giảm / xóa / đặt SL dòng (kể cả dòng đã in bếp) | Đủ thông báo theo spec §3.5; không giảm dưới SL đã in khi cờ bật | [ ] |
| 1.7 | Giảm giá theo % và theo tiền ở dòng và ở bill | Tổng = công thức §3.6; làm tròn 1.000, biên 500 → 1.000 | [~] 07/12: bill 85.000, giảm 10% → tiền giảm 9.000 (8.500 làm tròn lên), tổng 76.000 đúng. Tổng chỉ cập nhật sau khi rời ô "Tiền". Chưa thử giảm theo tiền, giảm dòng, phí, thuế |
| 1.8 | Thêm phí dịch vụ (theo tiền, theo %) và thuế | `TONGCONG = LamTron(sau giảm + phí + thuế)` | [ ] |
| 1.9 | Gọi vượt tồn kho (âm kho mặc định chặn) | Bị chặn | [ ] |
| 1.10 | Mở cùng một bàn từ hai máy/hai phiên | Phiên hai bị chặn "ĐANG ĐƯỢC THAO TÁC BỞI" | [ ] |
| 1.11 | Tài khoản thường, quyền chưa cấu hình | Không làm được; nếu bật `NhapMatKhauGiamDo` phải nhập đúng mật khẩu mới giảm | [ ] |

Tính tay ít nhất 5 bill đa dạng (có giảm %, giảm tiền, phí, thuế, mặt hàng lẻ để lệch làm tròn) rồi so với số trên màn.

## 2. Sử dụng dịch vụ: thanh toán (#35)

Ví dụ lấy từ spec §3.7.1 và §3.7.2. Với mỗi ca ghi lại: Tiền mặt, Chuyển khoản, Thẻ, Trả lại, Còn nợ, và số trên Tồn quỹ.

| # | Thao tác | Kết quả đúng | Đạt |
|---|---|---|---|
| 2.1 | Bill 480.000, tiền mặt đủ | Đóng bill; bàn về trống, bill mới trắng; `SOTT` tăng 1 trong ngày | [ ] |
| 2.2 | Bill 480.000, khách đưa 500.000 tiền mặt | Trả lại 20.000; quỹ Tiền mặt +480.000 | [x] 07/12 (số khác): bill 76.000, khách đưa 100.000 → trả lại 24.000; đóng bằng F9; Tồn quỹ Thu 76.000 tiền mặt, loại "Bán hàng", phiếu 122600002 |
| 2.3 | Bill 480.000, chuyển khoản 500.000 | `CHUYENKHOAN = 500.000`, `TIENMAT = −20.000`, `TRALAI = 20.000`; Tài khoản +500.000, Tiền mặt −20.000 | [ ] |
| 2.4 | Bill 480.000, chuyển khoản 300.000 + thẻ 200.000 | **Bị chặn** (thẻ tối đa 180.000) | [ ] |
| 2.5 | Chỉ quẹt thẻ, `CoThanhToanChuyenKhoan = 0` | Ô tài khoản vẫn hiện và bắt chọn ("Mời bạn chọn tài khoản") | [ ] |
| 2.6 | Voucher lớn hơn bill | Không sinh tiền trả lại | [ ] |
| 2.7 | Thẻ trả trước vượt số dư | Bị chặn | [ ] |
| 2.8 | Trừ điểm tích lũy | Điểm trừ đúng; phần dư bỏ, không trả tiền mặt | [ ] |
| 2.9 | Trả thiếu, khách có hồ sơ, `ChoPhepKhachNo = 30` | Hỏi "…cho nợ số tiền…"; `CONGNO = TONGCONG − TIENTHANHTOAN`; "Còn nợ" khách tăng đúng số | [x] 07/12: bill 70.000, Khach A đưa 30.000 → hỏi "…nợ số tiền '40.000'"; DB: TIENTHANHTOAN 30.000, CONGNO 40.000; Công nợ Khach A 40.000. Bill 105.000 + nợ cũ 120.000, đưa 0 → hỏi nợ 225.000 (gồm nợ cũ), DB CONGNO của bill = 105.000 |
| 2.10 | Trả thiếu, `ChoPhepKhachNo ≠ 30` | Bị chặn bằng thông báo "chưa được kích hoạt" | [ ] chưa test: cờ đang BẬT sẵn trong bản copy DB (không hiện thông báo chặn). Cần tắt cờ ở Quản trị → Cấu hình toàn hệ thống rồi thử |
| 2.11 | Trả thiếu với khách vãng lai | Không cho ghi nợ ("Bạn chưa chọn khách hàng…") | [x] 07/12: không chọn khách, đưa 30.000 → báo "Bạn chưa chọn khách hàng, mời bạn chọn khách hàng trước!", không đóng bill |
| 2.12 | Khách đang nợ cũ, thu kèm khi thanh toán | `CONGNO` âm; Nợ cũ của khách giảm đúng | [x] 07/12: Khach A nợ 40.000, bill mới 50.000 → Nợ cũ 40.000, phải thanh toán 90.000; đưa 90.000 → DB: TIENTHANHTOAN 90.000, CONGNO −40.000, NOCU 40.000, TIENMAT 90.000; Công nợ Khach A về 0 |
| 2.13 | Khách có phiếu đặt trước/cọc, thanh toán | Đặt trước trừ vào số phải trả; quỹ không cộng lại cọc | [ ] |
| 2.14 | Cọc dư: bill 300.000, cọc 400.000 | `TIENTHANHTOAN = 300.000`, `CONGNO = 0`; mở phiếu chi trả lại 100.000; lưu thì quỹ trừ **một lần**; đóng không lưu → cảnh báo hỏi xác nhận | [ ] |
| 2.15 | **Thanh toán chung** ≥ 2 bàn | Các bill chung `NHOMGUID`; mỗi bill đủ cột tiền; kho xuất cho mọi bill; đóng hộp không trả → gỡ nhóm, bàn như cũ | [ ] |
| 2.16 | Nhóm có cọc dư: bill1 300.000 (cọc 400.000), bill2 200.000 | Chỉ thu thêm 100.000, không phiếu chi; quỹ +100.000 | [ ] |
| 2.17 | Nhóm trả thiếu | `ChoPhepKhachNo ≠ 30` thì chặn; bật thì phải chọn khách đứng tên nợ, mọi bill mang nợ gắn khách đó | [ ] |
| 2.18 | Sau thanh toán, mở **Tồn kho** | Trừ kho theo định lượng/mặt hàng đã bán | [x] 07/12: Tra dao 20→18, Ca phe sua 20→19, hai món kia 20; giá trị vốn 787.000 = 820.000 − 9.000 − 24.000 (khớp tay) |
| 2.19 | Mở bàn ngày D, trả ngày D+1 (thử `CachChonNgayGiaoDich` = 0 và 1) | `NGAY` lần lượt là D và D+1; chế độ 1 có cảnh báo chuyển ngày | [ ] |
| 2.20 | Bill lệch dòng 10đ / 11đ; tổng lệch 1.000đ / 1.001đ | 10đ và 1.000đ qua; 11đ và 1.001đ chặn (spec §6.5) | [ ] |

## 3. Chuyển bàn, gộp bàn, hủy bill (#36)

| # | Thao tác | Kết quả đúng | Đạt |
|---|---|---|---|
| 3.1 | Chuyển bàn sang bàn trống | Hỏi xác nhận; bill sang bàn đích | [x] 07/12: Bàn 1 (bill 122600007, 73.000) → Bàn 3. Hỏi "Bạn có muốn chuyển hóa đơn từ bàn 'Bàn 1' sang bàn 'Bàn 3' không?"; Bàn 1 về Trống, Bàn 3 giữ nguyên 2 dòng, 73.000 |
| 3.2 | Chuyển sang bàn đang có khách | Báo "Bàn này đang sử dụng, mời bạn chọn bàn khác(bàn trống)…" | [x] 07/12: báo đúng nguyên văn, hộp chọn bàn vẫn mở |
| 3.3 | Gộp bàn: đích có bill | Dòng sang bill đích; bill nguồn bị xóa, ghi `TDONHANGHUY` | [x] 07/12: Bàn 3 (73.000) gộp vào Bàn 2 (25.000). Hỏi đúng câu "Bạn có chắc chắn muốn gộp bàn…". Bàn 2 còn 1 bill 122600008, 3 dòng, TONGCONG 98.000 (tổng dòng 97.500 làm tròn 1000); bill 122600007 mất khỏi TDONHANG, có 1 dòng `TDONHANGHUY` (BAN='Ban 3', TIENHANG 73.000, lý do "Gộp vào hóa đơn 122600008"); Bàn 1, 3 trống, DBAN.TDONHANGID đúng |
| 3.4 | Gộp vào bàn trống | Báo "Bàn này không sử dụng…" | [x] 07/12: báo "Bàn này không sử dụng, mời bạn chọn bàn khác (bàn đang có khách) để gộp!" |
| 3.5 | Gộp khi bill nguồn từ đặt hàng, hoặc tỉ lệ giảm giá hai bill khác nhau | Bị từ chối | [ ] |
| 3.6 | Gộp khi bàn nguồn có tạm ứng | Bị từ chối, không bill nào đổi; xóa mềm phiếu tạm ứng thì gộp được | [ ] |
| 3.7 | Chuyển mặt hàng sang bàn khác | Đúng SL, tiền cả hai bill | [ ] |
| 3.8 | Bàn đã in tạm tính, `ChoPhepThayDoiHoaDonSauKhiInTamTinh = 0` | "Bàn này đã in tạm tính, không thể thay đổi" | [ ] |
| 3.9 | Hủy bill chưa thanh toán trong thời hạn | Nhập lý do; bàn trống; xuất hiện ở Danh mục hóa đơn hủy với đúng số phiếu, lý do, tên bàn | [x] 07/12: bill 122600009 (Bàn 1, 35.000) → hộp "Lý do hủy hóa đơn" → Bàn 1 Trống. DB: `TDONHANGHUY` đúng số phiếu, bàn, lý do "Khach doi y", TIENHANG 35.000; bill và dòng chi tiết đã xóa. Chưa mở màn Danh mục hóa đơn hủy để xem trên giao diện |
| 3.10 | Hủy quá `ThoiGianChoPhepHuyBill` | Bị chặn | [x] 07/12: lùi BATDAU bill 122600008 còn 150 phút (giới hạn 50) → bị chặn, bill còn nguyên 98.000. Lưu ý: app hỏi nhập lý do trước rồi mới báo quá hạn (chữ báo hiện mờ vài giây, đọc không trọn; đã nhận ra ý "đã mở quá thời gian cho phép hủy") |
| 3.11 | Hủy bill thuộc nhóm gộp | Bị chặn | [ ] |
| 3.12 | Hủy bill có cọc/tạm ứng | Bị chặn; xóa mềm phiếu rồi hủy được | [x] 07/12: không có chỗ tạo phiếu tạm ứng gắn bill trên giao diện, nên chèn bằng SQL 1 phiếu thu 20.000 (`TTHUCHI.TDONHANGID` = bill 122600008). Hủy → báo "Hóa đơn trên bàn 'Ban 2' đã có tiền tạm ứng, không thể hủy. Mời bạn lập phiếu chi trả lại tạm ứng trước." (khớp spec §3.8), bill còn nguyên. Đặt phiếu `STATUS = -30` rồi hủy lại → hủy được, Bàn 2 Trống. Chưa kiểm DB dòng `TDONHANGHUY` của lần hủy này; phiếu test `PT-TEST-TAMUNG` còn trong bản copy |
| 3.13 | Tài khoản thường thiếu quyền `ChuyenBan`, `GopBan`, `HuyHoaDon` | Không làm được | [ ] |

## 4. Quản lý bán hàng và Điều chỉnh hóa đơn (#38)

Kiểm trước/sau bằng Tồn quỹ, Tồn kho, Công nợ khách, điểm khách.

| # | Thao tác | Kết quả đúng | Đạt |
|---|---|---|---|
| 4.1 | Sửa dòng/giảm giá/phí/thuế của bill đã thanh toán, bấm Cập nhật | Một transaction; tổng mới đúng công thức; quỹ, kho, công nợ đổi tương ứng | [~] 12/12: bill `122600002` (giảm 10%) thêm Bánh flan 12.500 → tiền hàng 97.500 làm tròn 98.000, giảm 9.800 → 10.000, tổng 88.000 (đúng §3.6); DB TONGCONG/TIENMAT 88.000. Xóa dòng + trả SL → về 76.000, DB khớp. Kho: đổi SL mặt hàng có tồn chỉ kiểm qua 4.2/4.3. Chưa thử phí, thuế (ô khóa vì cờ tắt) |
| 4.2 | Sửa bill làm tồn kho âm | Bị chặn (âm kho mặc định chặn) | [x] 12/12: Tra dao SL 2→20 → "Mặt hàng 'Tra dao' không đủ tồn kho (tồn hiện có: 10, cần xuất: 20)"; 10 = tồn KHO BÁN HÀNG không tính bill này (20−4−4−2), không ghi DB. Bánh flan (mặt hàng mở, `COTONKHO = 0`) không bị chặn: đúng loại |
| 4.3 | Trả đồ | Ghi dòng SL âm; kho cộng lại; quỹ/công nợ điều chỉnh đúng | [x] 12/12: bill mới `122600026` Tra dao ×2 = 60.000; Điều chỉnh hóa đơn → Trả đồ 1 (SL sử dụng tự còn 1) → dòng −1, −30.000, ghi chú "Trả đồ"; DB SLXUAT −1, TONGCONG/TIENMAT 30.000; tồn Tra dao KHO BÁN HÀNG 6→7 |
| 4.4 | Đổi khách, áp giảm giá nhóm khách | Giảm đúng nhóm mới; công nợ chuyển đúng khách | [x] 12/12: tạm đặt nhóm "Khach quen" giảm 10% (đã trả về 0). Bill `122600026` vãng lai → KH X: tự giảm 10% 3.000, tổng 27.000. Khách đưa 20.000 → hỏi "…nợ số tiền '7.000'"; DB CONGNO 7.000, KH X; Nợ cũ 0 đúng (bill 265.000 − phiếu thu công nợ 225.000 + 40.000). Ô Khách gõ tên + Tab chọn được |
| 4.5 | Hủy phiếu (chỉ ở Quản lý bán hàng) | Ghi `TDONHANGHUY`; phiếu thu chi liên quan **giữ nguyên** và có cảnh báo | [~] 12/12: hủy `122600026` → hỏi lý do, xóa cứng bill + dòng; 1 `TDONHANGHUY` (TIENGIAMGIA 3.000 là tiền) + 2 chi tiết; tồn Tra dao trả lại 8; nợ 7.000 KH X mất theo bill. **Chưa thử** phiếu thu/chi liên quan: DB không có bill nào có phiếu gắn `TDONHANGID`/cọc, cần dựng đặt bàn có cọc (chung với 4.6) |
| 4.6 | Bill có cọc dư đã chi trả lại, rồi sửa | Có cảnh báo (spec §6.4) | [ ] 12/12 chưa thử: chưa có bill có cọc (`DATTRUOC = 0` mọi bill) |
| 4.7 | Bill thanh toán chung | Bị chặn tuyệt đối | [x] 12/12: Thanh toán chung Ban 2 + Ban 3 (13.000 mỗi bill, hỏi chuyển bill ngày cũ sang 13/12 → Có) → 2 bill chung NHOMGUID. Ở cả Quản lý và Điều chỉnh: dải đỏ "Hóa đơn thuộc nhóm thanh toán chung: chỉ xem và in lại…", nút sửa/Trả đồ/Hủy phiếu mờ, F11 không làm gì; In lại bill vẫn bật |
| 4.8 | Đóng tab khi đang sửa dở | Cảnh báo mất thay đổi | [x] 12/12: bấm "+" rồi X tab → "Bạn có thay đổi chưa cập nhật, bỏ qua?"; Không → giữ tab và phần sửa; chọn bill khác cũng hỏi, Có → bỏ, DB không đổi |

## 5. Khuyến mại, voucher, thẻ trả trước, khách thân thiết (#51–#54, #66)

| # | Thao tác | Kết quả đúng | Đạt |
|---|---|---|---|
| 5.1 | Khuyến mại từng loại giảm khi bán | Giảm đúng; giữ giảm tay nếu lớn hơn | [ ] |
| 5.2 | Mua x tặng y; tặng theo trị giá | Có dòng tặng; in hóa đơn có dòng tặng | [ ] |
| 5.3 | Bill đã thanh toán, đổi đợt khuyến mại | Bill cũ không đổi | [ ] |
| 5.4 | Đợt trùng | Bị chặn khi tạo | [ ] |
| 5.5 | Voucher: chưa tới ngày phát hành / quá hạn / bill hủy / đã dùng | Cả 4 ca bị chặn; ca hợp lệ ghi "đã dùng" | [ ] |
| 5.6 | Thẻ trả trước: nạp, thanh toán, chi trả | Tổng nạp, Sử dụng, Còn lại khớp nhau; chặn số dư âm | [ ] |
| 5.7 | Khách thân thiết: tặng/giảm điểm | Chặn giảm vượt số điểm; tự nâng nhóm khi đủ hạn mức | [ ] |
| 5.8 | Điểm sau khi sửa/hủy bill | Điểm điều chỉnh đúng | [ ] |

## 6. Kho (#43–#45, #48, #49, #55, #57)

Công thức tồn/giá vốn: `docs/reference/cong-thuc-kho-gia-von.md`. Mỗi ca ghi tồn trước/sau.

| # | Thao tác | Kết quả đúng | Đạt |
|---|---|---|---|
| 6.1 | Nhập hàng (phiếu nhập) | Tổng theo công thức spec; tồn cộng đúng, kể cả đơn vị tính chẵn | [~] 07/12: `PN26/00002` Tra dao 20 × 12.000 + Banh flan 6 × 5.000 = 270.000, giảm 10% = 27.000, thuế 8% = 19.440, phí 10.000 → tổng 272.440 (đúng công thức §phieu-nhap-kho: `100 × Round(TIENHANG × TL / 10000)`), NCC A, thanh toán 100.000. Tồn cộng đúng (khớp tổng phiếu trong DB). Chưa thử đơn vị tính chẵn; chưa kiểm DB `TIENTHANHTOAN`/nợ NCC của phiếu này |
| 6.2 | Sửa/xóa phiếu nhập làm tồn âm | Bị chặn | [x] 07/12 có điều kiện: kho `KHO BAN HANG` trong bản copy đang `CHOPHEPAMKHO = 30` (cho âm) nên xóa `PN26/00001` (820.000) **không bị chặn**, tồn thành −3 / −5 (đúng spec: kho cho âm thì cho). Đã mất phiếu này (nợ NCC A thành −127.560 sau khi trừ phiếu chi 300.000). Đặt `CHOPHEPAMKHO = 0` rồi xóa `PN26/00003` → bị chặn: "Không thể thực hiện vì mặt hàng "Ca phe sua" sẽ bị âm kho (tồn hiện có: 7, tồn sau khi sửa: -3)." Chưa thử sửa (đổi số lượng) |
| 6.3 | Xuất khác vượt tồn | Bị chặn | [x] 07/12 (kho cho âm = 0): xuất Banh flan 10 khi tồn 6 → "Mặt hàng "Banh flan" không đủ tồn kho để xuất (tồn hiện có: 6, số lượng xuất: 10)."; xuất 2 → lưu `PX26/00001` 10.000, tồn còn 4 |
| 6.4 | Chuyển kho | Hai dòng đối ứng; tồn kho nguồn giảm, kho đích tăng | [x] 07/12: bản copy chỉ có 1 kho nên thêm `KHO PHU` bằng SQL. Chuyển Tra sua tran chau 8 khi tồn 5 → chặn "Mặt hàng "Tra sua tran chau" không đủ tồn kho để xuất (tồn hiện có: 5, số lượng xuất: 8)."; sửa còn 3 + Tra dao 4 → lưu `PCK26/00001` (93.000). DB: mỗi mặt hàng 2 dòng đối ứng (kho nguồn SLXUAT, kho đích SLNHAP), tồn nguồn Tra dao 14→10, Tra sua 5→2, kho phụ 4 và 3. Dòng chuyển kho có `GIAVON = 0` (chưa so với app gốc) |
| 6.5 | Chuyển/xuất hàng 2 ĐVT | Đổi đơn vị chẵn đúng | [x] 13/12: tạm cho Tra sua tran chau ĐVT chẵn "hộp", quy đổi 10 (SQL, đã trả lại). Nhập 2 hộp: `SLNHAP` 20, `SLNHAPCHUAQUYDOI` 2, tồn KHO BÁN HÀNG 2 → 22. Chuyển 3 hộp bị chặn "tồn hiện có: 22, số lượng xuất: 30"; chuyển 1 hộp: hai dòng đối ứng 10/10, KHO BÁN HÀNG 12, KHO PHU 13. Xuất khác 1 hộp từ KHO PHU: `SLXUAT` 10, còn 3. Xóa ngược ba phiếu, tồn về như cũ. Hỏi Chiến: đơn giá dòng ĐVT chẵn mặc định vẫn là giá 1 cái (15.000/hộp), spec chỉ ghi "mặc định `GIANHAP`" |
| 6.6 | Tồn kho: lọc, tô màu, ẩn giá, xuất Excel | Số tồn khớp với tổng các phiếu | [~] 07/12: số tồn khớp tổng nhập − xuất trong DB cho cả 4 mặt hàng (4/7/14/5); dòng tồn âm tô đỏ, có tổng giá trị vốn. 13/12: tìm "TRÀ" ra 2 mặt hàng Tra…; "Ẩn hàng tồn 0" và "Chỉ hiện hàng dưới mức tồn tối thiểu" lọc đúng; Xuất excel ra `TonKho.xls` đủ cột, hỏi mở file. Số KHO BÁN HÀNG 2/8/2 (144.000), KHO PHU 0/4/3 (93.000) khớp DB. Chưa thử ẩn giá (cần tài khoản không có quyền xem giá nhập, cùng 6.14) |
| 6.7 | Tồn kho ban đầu | Một phiếu mỗi kho; chặn âm; tự tính giá vốn | [~] 13/12: ngày mặc định 31/12/2025. Ca phe sua 5 × 8.000: một phiếu `LOAI 97` `TONDAU` 40.000, lưu 2 lần vẫn một phiếu, tồn 2 → 7. Tồn đầu −3 bị chặn "Tồn đầu của mặt hàng "Tra dao" không được âm.". Đưa về 0 rồi lưu: "Đã xóa phiếu tồn kho ban đầu do không còn mặt hàng nào có tồn đầu.", không còn dòng mồ côi. Chưa thử: giảm tồn đầu gây âm, tự tính giá vốn |
| 6.8 | Kiểm kê: nhập số thực | Hiện chênh lệch; tồn khớp sau kiểm kê (cả 2 ĐVT) | [~] 07/12: kho bán hàng, Banh flan hệ thống 4 → thực tế 5 (+1), Tra dao 10 → 8 (−2): lưới hiện chênh lệch đúng, dòng âm tô đỏ. Lưu `PKK26/00001` (LOAI 4): Banh flan SLNHAP 1, Tra dao SLXUAT 2, SLHETHONG/SLTHUCTE đúng; tồn sau kiểm kê Banh flan 5, Tra dao 8, mặt hàng không kiểm giữ nguyên. Chưa thử 2 ĐVT |
| 6.9 | Kiểm kê khi tồn đổi giữa chừng | Chênh lệch tính đúng thời điểm | [x] 13/12: phiếu mới, Tra dao hệ thống 8, thực tế 7. Tăng tồn lên 9 bằng SQL trước khi lưu → "Tồn hệ thống đã thay đổi, hãy xem lại.", lưới tự cập nhật 9/−2, chưa ghi phiếu. Lưu lại: `SLHETHONG` 9, `SLTHUCTE` 7, `SLXUAT` 2. Đã trả SQL và xóa phiếu kiểm kê (tồn về 8) |
| 6.10 | Sửa/xóa phiếu gây âm kho sau kiểm kê | Bị chặn | [x] 13/12 (sau kiểm kê, Tra dao tồn 6): xóa `PN26/00002` bị chặn "tồn hiện có: 6, tồn sau khi sửa: -14"; sửa Tra dao 20 → 10 bị chặn "-4". DB không đổi (2 dòng, 272.440) |
| 6.11 | Tính lại giá vốn, chạy 2 lần liền | Kết quả y hệt nhau; so với app gốc cùng dữ liệu (C3) | [~] 07/12: Kho hàng → Tính lại giá vốn (phương pháp "Bình quân cuối kỳ theo tháng"), Thực hiện 2 lần, mỗi lần báo "Chương trình đã thực hiện tính toán xong". Chụp `GIAVON` mọi dòng phiếu kho (nhập/xuất/chuyển/kiểm kê) sau lần 1 và lần 2 từ DB: giống hệt. Giá = bình quân theo `THANHTIEN` dòng nhập (Tra dao 12.000, Tra sua 15.000, Ca phe sua 9.000, Banh flan 5.000; giảm giá/thuế/phí của phiếu không vào giá vốn, khớp `cong-thuc-kho-gia-von.md` §4); dòng bán 122600002–006 và `DMATHANG.GIAVON` cùng giá. Chưa so với app gốc (C3), chưa thử dữ liệu nhiều tháng / nhiều giá nhập |
| 6.12 | Xuất lại định lượng | Bắt buộc chọn ngày; Xem trước; gõ XACNHAN mới chạy; báo tồn âm; giá vốn tính lại | [~] 13/12, theo spec mới `don-gian-gia-von-dinh-luong.md` (bỏ Xem trước/XACNHAN, thêm Mật khẩu): mật khẩu sai → "Mật khẩu không đúng, mời bạn nhập lại", ô được xóa; Từ sau Đến → "Từ ngày không được sau Đến ngày."; mật khẩu đúng → hộp Có/Không nêu khoảng ngày, mặc định Không (đọc code), bấm Không. Chưa chạy thật (báo tồn âm, giá vốn) |
| 6.13 | Tồn nhiều kho (#64) | "Tất cả các kho", chi tiết theo kho; Tồn kho thường không đổi | [x] 13/12: mặc định "Tất cả các kho": Ca phe sua 2, Tra dao 12, Tra sua 5, giá vốn 237.000 = 144.000 + 93.000; bảng chi tiết Tra dao: KHO BÁN HÀNG 8 (96.000), KHO PHU 4 (48.000). Tồn kho thường vẫn chọn từng kho |
| 6.14 | Thủ kho: quyền Danh mục kho, NCC | Đúng quyền | [ ] |

## 7. Công nợ và Quỹ (#39, #46, #56, #68)

Ví dụ lấy từ `cong-no.md` §6.

| # | Thao tác | Kết quả đúng | Đạt |
|---|---|---|---|
| 7.1 | Khách: bill 300.000 trả 100.000 | Còn nợ 200.000; thêm phiếu thu 50.000 gắn khách → còn 150.000 | [~] 07/12 (số khác): bill 70.000 trả 30.000 → còn nợ 40.000 đúng; chưa thử phiếu thu thường gắn khách từ Quỹ |
| 7.2 | Phiếu có `TDATHANGID` hoặc tích "không thay đổi công nợ" | Không tính vào nợ | [ ] |
| 7.3 | Khách vãng lai | Không xuất hiện ở Công nợ | [x] 07/12: danh sách chỉ có khách có hồ sơ; "chỉ hiện khách còn nợ" ẩn Khach B (nợ 0) |
| 7.4 | "Còn nợ" khách = "Nợ cũ" ở Sử dụng dịch vụ | Khớp cùng khách | [x] 07/12: Công nợ 40.000 = Nợ cũ 40.000; Công nợ 120.000 = Nợ cũ 120.000 |
| 7.5 | Thu nợ theo đơn: nợ 2 bill 200.000 và 150.000, thu 250.000 | Bill cũ hết nợ, bill sau còn 100.000; 1 phiếu thu 250.000; tổng nợ giảm 250.000; `TIENTHANHTOAN` bill không đổi | [x] 07/12 (số khác): nợ 40.000 + 120.000 + 105.000 = 265.000 (bill −40.000 không tính), thu 225.000 phân bổ cũ nhất 40.000 / 120.000 / 65.000 → bill 006 còn 40.000; DB: 1 phiếu thu `PTCN26/00001` THU 225.000 `LAPHIEUTHUCONGNO` 30, 3 dòng `TCHITIETTHANHTOAN`, `TIENTHANHTOAN` của bill không đổi (cột "Đã thanh toán" trên màn hình có cộng phần thu, chỉ là hiển thị) |
| 7.6 | Thu quá nợ một đơn | Bị chặn | [ ] **chưa kết luận**: nhập đè ô "Lần này" không được nhận (vẫn lưu theo phân bổ mặc định). Số tiền thu 100.000 nhưng đơn chỉ nợ 40.000 → lưu không báo gì, phiếu thu chỉ 40.000 (chênh 60.000 bị bỏ im lặng) |
| 7.7 | NCC: nhập 10 triệu chưa trả; chi 4 triệu gắn NCC | Nợ 6 triệu; xuất trả 1 triệu → nợ 5 triệu | [~] 07/12 (số khác): gắn phiếu nhập `PN26/00001` 820.000 (TIENTHANHTOAN 0) cho "NCC A" bằng SQL (bản copy chưa có NCC nào) → Công nợ NCC hiện 820.000, 1 dòng phiếu nhập "Còn nợ 820.000". Chi 300.000 → còn 520.000. Sau đó xóa nhầm `PN26/00001` (xem 6.2), thêm `PN26/00002` 272.440 thanh toán 100.000: nợ NCC = 172.440 − 300.000 = −127.560 (màn hình khớp). Xuất trả Ca phe sua 2 × 9.000 = 18.000 gắn NCC A (`PX26/00002`, Xuất khác chọn NCC) → dòng "Xuất trả" −18.000, nợ thành −145.560, đúng dấu −. Bộ lọc "chỉ hiện NCC còn nợ" ẩn NCC khi nợ âm |
| 7.8 | Chi trả nợ NCC | Ghi phiếu chi thật; tải lại thấy nợ giảm; chi tiền mặt vượt quỹ bị chặn | [x] 07/12: nút Chi trả nợ mở hộp Phiếu chi đặt sẵn NCC A, số tiền 820.000. Chi 820.000 tiền mặt → bị chặn "Không thể chi tiền mặt 820.000 vì quỹ tiền mặt hiện có 461.000 (số dư sau chi sẽ âm)" (461.000 = phiếu thu 265.000 + tiền mặt bill 196.000, khớp). Sửa còn 300.000, Ctrl+L → lưu, màn tự tải lại nợ 520.000; tab Phiếu thu/chi có `PC26/00001` Chi 300.000. DB: 1 TTHUCHI CHI 300.000, LOAIDOITUONG 3, CHUYENKHOAN 0, STATUS 30, gắn đúng NCC. Chưa thử chi chuyển khoản |
| 7.9 | Lọc nhóm, tìm, "chỉ khách còn nợ", xuất Excel | Đúng cột, đúng số | [ ] |
| 7.10 | Nợ đầu kỳ khách/NCC | Hiện đúng ở Công nợ; thu nợ vào nợ đầu; chặn giảm dưới số đã thu | [ ] |
| 7.11 | Phiếu thu/chi: tạo, sửa, xóa | Quỹ đổi đúng; chi vượt quỹ bị chặn | [ ] |
| 7.12 | Danh mục lý do thu chi, tài khoản ngân hàng | Thêm/sửa/xóa, chặn xóa khi còn tham chiếu | [ ] |
| 7.13 | Đổi mẫu số phiếu từng chứng từ rồi tạo phiếu | Số phiếu đúng mẫu; phiếu ngày khác năm đúng | [ ] |

**Chờ Chiến trả lời trước khi chốt "đúng/sai":** các câu C1–C7 ở `docs/reference/doi-chieu-cong-thuc.md` (cờ `CONNO`, bill nhóm, tồn/công nợ lọc `STATUS`, làm tròn khi tính giá vốn, lãi gộp, dấu phiếu chi báo cáo NCC). Ca 6.11, 7.7 và báo cáo công nợ nên đối chiếu app gốc.

## 8. Báo cáo (đối chiếu số với app gốc)

Tạo cùng một bộ bill trên app gốc (`POS TAP`, chỉ xem) và bản mới, rồi so số.

| # | Màn | Kiểm | Đạt |
|---|---|---|---|
| 8.1 | Thống kê doanh thu | Khớp app gốc (spec §6.1); lọc; 4 mẫu in | [ ] |
| 8.2 | Thống kê mặt hàng bán | Đối chiếu số; chưa tự làm tươi khi dữ liệu đổi (đã biết) | [ ] |
| 8.3 | Chi tiết hoạt động ngày | Cuộn bằng chuột/chạm; chuyển tab quay lại; có phiếu nhập | [ ] |
| 8.4 | Tổng hợp KQKD | **Chưa đối chiếu app gốc**: so từng dòng | [ ] |
| 8.5 | Kiểm soát order | Đã dùng, viết sai, trùng, thiếu, tóm tắt, xuất Excel | [ ] |
| 8.6 | Báo cáo kho, công nợ, lãi gộp (nhóm `bao-cao`) | So số với app gốc | [ ] |

## 9. Nhân sự (#59–#62)

| # | Thao tác | Kết quả đúng | Đạt |
|---|---|---|---|
| 9.1 | Nhân viên, ca: cách tính lương, ẩn/hiện theo máy chấm công, trùng tên | Đúng; chặn xóa khi còn tham chiếu | [ ] |
| 9.2 | Chấm công (lưới ca × ngày, 3 cách tính) | Số công đúng; chế độ Chấm công không ghi tiền | [ ] |
| 9.3 | Tính lương, bảng lương | Khớp tính tay | [ ] |
| 9.4 | Thưởng phạt: số phiếu TP, giới hạn tháng | Đúng | [ ] |
| 9.5 | Tạm ứng lương | Phiếu chi `LATAMUNG`; quỹ giảm; chi vượt quỹ như phiếu chi | [ ] |
| 9.6 | Chi lương, chi từng phần | Lưới thực nhận/đã chi/còn lại đúng; sửa/xóa trả lại quỹ | [ ] |

## 10. In ấn và hệ thống (cần máy in thật)

| # | Thao tác | Kết quả đúng | Đạt |
|---|---|---|---|
| 10.1 | In hóa đơn, tạm tính, in lại, in bếp (A4, 80mm) | Xem trước đúng; in thật đúng; "đồng chẵn" không bị lặp hai lần | [ ] |
| 10.2 | Wifi xoay vòng trên hóa đơn; máy in theo khu vực | Đổi mật khẩu mỗi lần thanh toán; chọn máy in từng khu vực | [ ] |
| 10.3 | Xuất Excel/PDF các màn, mã vạch | Mở được bằng Excel/PDF; không có trang "Evaluation Warning" | [ ] |
| 10.4 | Menu Hệ thống: Tạo mới/Sao lưu/Phục hồi CSDL | Chỉ thử trên bản sao; đích mới và đích đã có; Đăng xuất Enter = Yes | [ ] |
| 10.5 | Đăng nhập, tài khoản thường | Chỉ thấy/làm đúng quyền | [ ] |

## 11. Kiểm giao diện (áp cho mọi màn)
- [ ] 125% DPI (queue ghi chưa kiểm ở hầu hết màn).
- [ ] Đổi bảng màu lúc chạy: không còn màu/cỡ chữ cứng.
- [ ] Cảm ứng: nút bán hàng đủ lớn (≥ 44 px).
- [ ] Nhập số bằng bàn phím thật: chấm hay phẩy đều là dấu thập phân; Ctrl+V; ô có số lớn.
- [ ] Nhập sai/để trống: thông báo rõ, không treo, không ghi dở dữ liệu.
- [ ] Lỗi giữa chừng (tắt app lúc lưu): không bill/phiếu nào ghi dở (transaction).

## Thứ tự đề nghị
1 → 2 → 3 (lõi bán hàng) → 7 (công nợ/quỹ) → 4 → 6 → 5 → 8 → 9 → 10 → 11. Gặp lỗi tiền/kho/công nợ thì dừng, ghi lại số thực tế, báo trước khi test tiếp.


## Đối chiếu app gốc (07/12)
- Hủy bill: gốc kiểm hạn/đã thanh toán/bill nhóm trước rồi mới hỏi lý do (`Khu vực control__f842ff6f/code.cs:418-470`); bản mới ngược thứ tự -> lệch.
- Thu nợ theo đơn: gốc số tiền phiếu = Σ LANNAY (`Phiếu thu công nợ__f34aa294/code.cs:42-48`); LANNAY/bộ lọc đơn không có trong mã, chưa kết luận bill âm.
- Test lại hủy bill sau sửa (bill 122600010, lùi BATDAU 3 giờ bằng SQL): báo quá hạn ngay, không hỏi lý do. Trả BATDAU, hủy trong hạn: hỏi lý do, hủy OK.
