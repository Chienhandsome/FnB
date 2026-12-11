# POS cảm ứng: hộp ghi chú giống gốc

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 11/12/2026)
- Nguồn: bản chép app gốc (11/12), `SFORM/Đặt ghi chú` (`ts_layout.xml`, `ts_code.cs`), `No1Lib.Sys.Ts.TreeTableMgTs`.

## Bối cảnh
Đối chiếu 11/12: hộp ghi chú bản mới gộp ô nhập, lưới mẫu và bàn phím vào một hộp, thiếu "Danh mục ghi chú" và
bánh răng. Kèm hai chỗ lệch câu chữ.

## 1. Hộp "CHỌN GHI CHÚ PHA CHẾ"
Thay `TouchLineNoteDialog`, dùng ở cả hai chỗ đang gọi (hộp "Khác" → Sửa ghi chú; ô ghi chú khi nhập số lượng).
- Toàn màn hình, tiêu đề đỏ sẫm "CHỌN GHI CHÚ PHA CHẾ".
- Giữa: lưới ghi chú mẫu, mọi ghi chú đang dùng trong `DGHICHUPHACHE` (cả ghi chú con, danh sách phẳng), thứ tự
  `SORTORDER, NAME` như bản mới đang đọc. **Chạm một ô là nhận ngay** tên đó (thay ghi chú cũ) và đóng hộp.
  Nhiều hơn một trang thì có nút chuyển trang.
- Góc phải lưới: bánh răng theo [banh-rang.md](banh-rang.md), lưới mới "Ghi chú" (khóa `touch.lineNote`), một cột
  "Tên ghi chú", mặc định 4 cột × 5 dòng (bản gốc chưa đo được: bản chép không có ghi chú mẫu).
- Đáy, từ trái: "GHI CHÚ KHÁC", "Danh mục ghi chú" (chỉ hiện với tài khoản quản trị); bên phải "Hủy bỏ".
- Hủy bỏ / Esc: giữ nguyên ghi chú cũ.

## 2. "GHI CHÚ KHÁC"
- Màn bàn phím "NHẬP GHI CHÚ", ô nhập **để trống** (như gốc), tối đa 255 ký tự.
- Đồng ý: nhận chữ vừa nhập, để trống tức là xóa ghi chú. Hủy bỏ: quay lại màn chọn.

## 3. "Danh mục ghi chú"
- Toàn màn hình, tiêu đề "DANH MỤC GHI CHÚ", cây ghi chú (cha, con), đáy có "THÊM" (ghi chú gốc) và "THOÁT".
- Mỗi dòng có nút mở/thu (nếu có con), thêm con, sửa tên, xóa. Nút đủ lớn để chạm.
- Thêm, sửa, xóa đi qua `LineNoteService` sẵn có (quyền, lưu vết, xóa cả nhánh) như hộp desktop. Xóa hỏi lại,
  có con thì nêu số ghi chú con. Nhập tên bằng hộp có bàn phím chữ sẵn có.
- THOÁT: quay lại màn chọn và nạp lại lưới.

## 4. Câu chữ
- Hộp đổi giá: tiêu đề "THAY ĐỔI ĐƠN GIÁ - <TÊN MÓN>". Vẫn điền sẵn giá cũ như hiện nay.
- Chặn hủy hóa đơn quá giờ: "Không được phép hủy hóa đơn có thời gian lớn hơn N phút" (gốc dùng câu này cho cả
  desktop, nên sửa hằng dùng chung `CancelBlockedExpired`). Luật chặn không đổi.

## Phạm vi KHÔNG làm
- Giữ ô "Tiền giảm" ở hộp giảm giá dòng (Chiến đồng ý 11/12), dù gốc chỉ nhập %.
- Không đổi cấu trúc CSDL, không đổi hộp ghi chú desktop, không đổi cách lưu ghi chú vào dòng hóa đơn.
- Không ghép dấu tiếng Việt cho bàn phím (bản gốc không thấy có).

## Nghiệm thu
- [ ] Sửa ghi chú mở màn chọn toàn màn hình; chạm ô mẫu thì dòng nhận đúng tên và hộp đóng.
- [ ] Hủy bỏ giữ ghi chú cũ; "GHI CHÚ KHÁC" nhận chữ nhập, để trống thì xóa ghi chú.
- [ ] Ghi chú khi nhập số lượng dùng cùng màn này.
- [ ] Tài khoản thường không thấy "Danh mục ghi chú"; quản trị thêm, thêm con, sửa, xóa được và lưới cập nhật.
- [ ] Bánh răng đổi số cột/dòng của lưới ghi chú, mở lại vẫn còn.
- [ ] Hai câu chữ ở mục 4 đúng.
- [ ] Build 0 lỗi, không cảnh báo mới; `Test-Rules` đạt. Selftest cũ đụng hộp ghi chú được viết lại theo màn mới,
      không bỏ hay nới ca kiểm; không chạy selftest nếu chưa được Chiến đồng ý.

## Kế hoạch
1. `TouchLineNoteDialog` (màn chọn), màn nhập (dùng lại hộp bàn phím), `TouchLineNoteCatalogForm` mới;
   mỗi file tối đa 500 dòng.
2. `TouchGridDefaults` thêm `touch.lineNote`.
3. Tiêu đề đổi giá (`TouchOrderForm.LineActions.cs`), hằng chặn hủy (`ServiceTransferModels.cs`).
4. Cập nhật selftest cảm ứng và ảnh xem trước `cam-ung-ghi-chu`.
