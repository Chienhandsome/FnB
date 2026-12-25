# Spec: Kivaro Trà Sữa

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 25/12/2026: "Duyệt theo đề xuất"). Loại **nặng** (tiền, kho, giá vốn).
- Base: `origin/main` @ `5026aa2`.

## Bối cảnh
Chiến muốn bán một bản riêng cho quán trà sữa. Phần lõi của Kivaro FnB (bán hàng, kho, định lượng, trạm chế biến, màn hình bếp, màn cảm ứng) dùng lại được, nhưng quán trà sữa cần thêm: chọn size, đường, đá, topping cho từng ly; tem dán ly; bán tại quầy không phải chọn bàn.

## Chiến đã chốt (25/12)
| # | Việc | Chốt |
|---|---|---|
| 1 | Cách tách | Bộ cài riêng, **chung mã nguồn** với Kivaro FnB. Không chép repo, không giữ nhánh riêng |
| 2 | Topping | Gộp vào giá ly, kho vẫn trừ topping |
| 3 | Size | Mỗi size là một mặt hàng có định lượng riêng; màn bán gom thành một ô |
| 4 | Tên, key | "Kivaro Trà Sữa", mã key riêng `KIVARO-TRASUA` |
| 5 | Màn bán | Desktop và cảm ứng làm cùng lúc |
| 6 | Ảnh nền đăng nhập | [`img/login-bg-tra-sua.png`](img/login-bg-tra-sua.png) (Chiến gửi) |

## Mục tiêu
1. Một lệnh build ra được bộ cài Kivaro Trà Sữa, cài chung máy với Kivaro FnB không đụng nhau.
2. Chọn xong một ly (size, đường, đá, topping) trên một hộp, tiền và kho đúng.
3. Mỗi ly ra một tem có đủ lựa chọn.
4. Bán tại quầy: mở app là chọn món được ngay.
5. Bản Kivaro FnB chạy y như trước.

## Phạm vi
Làm: 4 mục tiêu đầu ở trên, màn khai báo size và topping, báo cáo số lượng topping đã bán, sao lưu và phục hồi kèm dữ liệu mới.

KHÔNG làm:
- Đổi cấu trúc `DATA.FDB`. Dữ liệu mới nằm ở tệp phụ, như trạm chế biến và AppFood.
- Tự nối API app giao hàng. Gọi loa số thứ tự. Tích điểm kiểu mới.
- Chuyển dữ liệu từ Kivaro FnB sang bản trà sữa.
- Hộp chọn ly trên **điện thoại order** trong 4 đợt đầu: làm ở đợt 5, trước đó điện thoại chặn món có size.

## Các phần
- [tach-vo.md](tach-vo.md): một mã nguồn ra hai bản; tên, thư mục, cổng, key, bộ cài, dữ liệu mẫu.
- [nghiep-vu.md](nghiep-vu.md): size, topping, giá, kho, giá vốn, in bếp, tem, đơn tại quầy.
- [giao-dien.md](giao-dien.md): hộp chọn ly, màn bán, tem, màn khai báo.
- [nghiem-thu.md](nghiem-thu.md): tiêu chí, các đợt, rủi ro, câu hỏi mở.
- [tam-chot.md](tam-chot.md): các quyết định **TẠM** Claude tự chốt đêm 25/12, chờ Chiến xem lại.
