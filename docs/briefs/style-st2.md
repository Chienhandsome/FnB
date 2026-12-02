# Brief: Style chung ST2 (ô chữ/số/chọn có viền theme, bỏ spinner, sửa bố cục Quản lý bán hàng)

- Spec: [`docs/specs/style-chung.md`](../specs/style-chung.md), đợt ST2.
- **Đã push `13c658f` lên main** (base 436f53e). Claude viết trực tiếp (agy hết hạn mức; Chiến cho phép), Chiến duyệt ảnh và cho push 02/12.
- Làm: ô chữ, ô số, ô chọn vẽ viền theo theme qua `ThemedBorder.AttachNonClient` (gắn trong `ThemeApplier`); `NumberBox` bỏ spinner (đặt field riêng `defaultButtonsWidth = 0` bằng reflection); `SalesManageView.Layout.cs` đo nhãn và ô ngày theo chữ nên không còn bị cắt.
- Kiểm: build 0 lỗi, 0 cảnh báo mới; selftest 1690/0 → 1693/0 (3 ca ST2, file `SelfTest.StyleSt2.cs`). Ảnh trước/sau Quản lý bán hàng và Phiếu xuất kho ở Cam Nắng và Xanh Biển (Chiến duyệt); chụp thêm bản sau khi gộp nút Ghi chú F2, bố cục ổn.
- Code ST2 viết trên base cb485cd; main tiến tới 436f53e (ghi chú dòng món) nên rebase tay, xung đột duy nhất ở `SelfTest.cs` (giữ cả `LineNoteTests` và `StyleSt2Tests`). Script Publish không tự xử lý rebase tay: phải ghi `_tmp\<chức năng>\head.txt` = commit mới trước khi Publish.
- Chưa kiểm: các màn khác ngoài hai màn chụp (áp style theo từng màn làm ở đợt sau); chưa bấm thử tay trên app thật.
- Còn: ST3 (MessageBox tự vẽ theo theme, selftest tự trả lời hộp thoại), ST4 (checkbox, radio, listbox, groupbox, TimeBox, TabControl thô, màu lịch), rồi áp từng màn.
