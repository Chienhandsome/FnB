# Brief: Bảng chọn giá khi thêm món (fb1412 G1)

Spec: [fb1412-giao-dien.md](../specs/fb1412-giao-dien.md) §G1 (Chiến duyệt 14/12). Base `67bec37`. Chưa commit.

## Đã làm
- Tạo nút chọn giá 2 dòng tự vẽ 3D [PriceChoiceButton.cs](../../Kazuko_FnB/Kazuko_FnB.UI/Controls/PriceChoiceButton.cs): dòng trên tên mức giá, dòng dưới số tiền `#.##0` chữ đậm lớn hơn, huy hiệu phím tắt `1..9`, không hard-code màu/font; mức giá mặc định (theo khu vực) dùng kiểu nút chính 3D nổi bật (viền đậm + đường nhấn), các mức khác kiểu nút phụ hài hòa mọi bảng màu.
- Tách và làm lại [ServicePriceChoiceDialog.cs](../../Kazuko_FnB/Kazuko_FnB.UI/Dialogs/ServicePriceChoiceDialog.cs) (gỡ bản cũ khỏi `ServiceOrderDialogs.cs`, đăng ký `preview.pricechoice` trong `ScreenFactory.EInvoice.cs`):
  - Xếp lưới 1–3 cột (`≤3`: 1 hàng; `4`: 2×2; `>4`: 3 cột), nút cùng cỡ (cao 68px ≥ 44px ở 96 DPI), căn giữa hộp hai chiều, hộp tự co vừa nội dung.
  - Tiêu đề kèm tên món, nút chân hộp đổi thành **"Đóng"** (kiểu neutral), phím `1..n` chọn nhanh, `Esc` đóng, tự focus mức giá mặc định khi mở.
  - [ServiceOrderView.Actions.cs](../../Kazuko_FnB/Kazuko_FnB.UI/ServiceOrderView.Actions.cs) truyền `plan.DefaultPrice`.
- Cập nhật bản cảm ứng [TouchPriceChoiceDialog.cs](../../Kazuko_FnB/Kazuko_FnB.UI/Touch/TouchPriceChoiceDialog.cs) (+ hỗ trợ `SubText`/`SubFont` trên [TouchButton.cs](../../Kazuko_FnB/Kazuko_FnB.UI/Touch/TouchButton.cs) và truyền `plan.DefaultPrice` ở `TouchOrderForm.Actions.cs`) dùng cùng quy tắc lưới, 2 dòng, nhấn mạnh giá mặc định, phím `1..n`/`Esc`, nút **"Đóng"**.

## Kiểm
- MSBuild (cấu hình mặc định, ra thư mục tạm): ĐẠT, 0 lỗi.
- `tools/check/Test-Rules.ps1`: ĐẠT (0 vi phạm).
- Đã chụp và xem ảnh 100% DPI (96 DPI) và 125% DPI (120 DPI) cho món 2, 3, 4, 5 giá ở 3 bảng màu (Cam Nắng, Xanh Biển, Matcha): nút căn giữa chính xác (lề trên/dưới, trái/phải đối xứng), đều cỡ, không cắt chữ; kiểm phím `D2` chọn đúng giá và `Esc` đóng hộp.

## Chưa kiểm / còn lại
- Chưa chạy selftest (theo quy định không tự chạy).
- Chưa bấm thử trực tiếp trên màn POS cảm ứng với món nhiều mức giá.
- Phần G2 (màn nhập kho đẹp hơn) của spec chưa làm (chờ dựng mẫu duyệt trước).
