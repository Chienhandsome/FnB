# Spec: Giao diện theo feedback sếp 14/12/2026

- Trạng thái: **CHỜ CHIẾN DUYỆT**. Base `b227e5a`. Loại: nhẹ (chỉ giao diện).
- **Không thuộc spec này:** trang chủ và ảnh login (Chiến tự làm).
- Theo `docs/specs/style-chung.md`, `style-v8`, `style-v8-2`: nút cam 3D, Xóa đỏ chữ đậm, MessageBox theo theme, nút đóng hộp ghi "Đóng". Không hard-code màu.

## G1. Bảng chọn giá khi thêm món (màn Sử dụng dịch vụ)
- Lớp: `ServicePriceChoiceDialog` trong `Kazuko_FnB.UI/Dialogs/ServiceOrderDialogs.cs` (dòng ~278), dựng từ `ServiceOrderItemRules.BuildPriceChoices(item)`. Bản cảm ứng tương tự nếu có (`Touch/TouchOrderForm*`).
- Lỗi sếp nêu: **các nút bị lệch sang trái**, **màu nút xấu**.
- Làm:
  - Các nút giá **căn giữa** hộp theo cả hai chiều; xếp lưới 1–3 cột tùy số giá (≤3: một hàng; 4: 2×2; >4: 3 cột), cùng cỡ, khoảng cách đều (token spacing).
  - Mỗi nút: dòng trên tên giá ("Giá 1", nhãn `DienGiaiGia*`), dòng dưới số tiền `#.##0` chữ đậm lớn hơn.
  - Màu: kiểu nút chính cam 3D của `style-chung`; giá đang áp mặc định (giá theo khu vực) nổi bật hơn (viền/nhấn), các giá khác kiểu nút phụ. Đủ cho mọi bảng màu.
  - Tiêu đề hộp có tên món. Phím 1..n chọn nhanh, Esc đóng. Nút tối thiểu 44px cao (cảm ứng).
  - Ô hộp tự co theo số nút, không thừa khoảng trắng bên phải.
- AC: món 2, 3, 4, 5 giá: nút luôn giữa hộp, đều nhau; ảnh chụp 100% và 125% DPI ở 3 bảng màu.

## G2. Màn nhập kho đẹp hơn
- Màn phiếu nhập kho (`docs/specs/phieu-nhap-kho.md`, brief `phieu-nhap-kho.md`). Sếp chỉ nói "đẹp hơn", chưa có chi tiết.
- Làm theo style v8 như các màn đã làm lại: phần đầu phiếu (NCC, kho, ngày, số phiếu) gọn thành 2 cột canh thẳng nhãn; lưới chi tiết dùng ô nhập rõ (`fb1412-sua-nho.md` S7); khối tổng tiền bên phải dưới, số lớn đậm; nút theo style chung. Không đổi nghiệp vụ, không đổi thứ tự Tab trừ khi để Enter đi hợp lý (S2).
- **Trước khi code**: chụp màn hiện tại + phương án mới (ảnh dựng `--render-screen` hoặc ảnh HTML) gửi Chiến duyệt. Hình thức thanh toán ở phiếu: **gác**, không đụng.

## Kiểm
- Build, `Test-Rules.ps1` ĐẠT, ảnh trước/sau trong brief.
