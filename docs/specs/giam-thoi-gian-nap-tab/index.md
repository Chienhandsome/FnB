# Spec: Giảm thời gian nạp khi mở và chuyển tab (bước 2)

- Trạng thái: **ĐÃ DUYỆT** (Chiến 20/12/2026), đã code, kết quả ở [brief](../../briefs/giam-thoi-gian-nap-tab.md)
- Ngày: 2026-12-20. Base: `origin/main` @ `a31f3cf`
- Loại: chỉ tốc độ; không đổi nghiệp vụ, câu SQL, CSDL
- Nối tiếp [`chuyen-man-mot-lan`](../chuyen-man-mot-lan/index.md) (bước 1: màn hiện đủ một lần)

## Bối cảnh

Đo từng bước nạp (lấy mẫu ngăn xếp, bản Debug, bản chép CSDL dev) thấy ba phần thừa:

1. **Mỗi lượt đọc mở một kết nối Firebird riêng**, khoảng 7 ms. Một lần nạp tab có 3 đến 10 lượt đọc. Mở màn danh mục còn hỏi cùng một tên bảng khoảng 10 lần để chọn màn.
2. **Báo cáo FastReport biên dịch lại script mỗi lần nạp**, kể cả khi số liệu không đổi: Chi tiết hoạt động ngày 115/239 ms, Tổng hợp kết quả kinh doanh 256/379 ms (biên dịch hai lần).
3. **Menu chuột phải bố cục lại sau mỗi mục được thêm**: khoảng 110/387 ms khi mở Danh mục mặt hàng.

## Mục tiêu

Chuyển tab và mở tab nhanh hơn, dữ liệu hiện ra giống hệt. Giữ luật R1 của [`tu-nap-lai-tab.md`](../tu-nap-lai-tab.md): quay lại tab vẫn đọc lại CSDL.

## Số đo bản thử

Cách 1 và 3 đã làm thử trên bản chép mã ngoài repo. Đơn vị ms, hai lượt chạy, chưa gồm thời gian vẽ và lớp phủ.

| Màn | Quay lại tab: trước | sau | Mở mới: trước | sau |
|---|---|---|---|---|
| Sử dụng dịch vụ | 178 / 181 | 98 / 93 | 225 / 139 | 85 / 83 |
| Quản lý bán hàng | 112 / 73 | 50 / 37 | 168 / 107 | 42 / 52 |
| Thống kê mặt hàng bán | 90 / 60 | 25 / 20 | 112 / 86 | 30 / 37 |
| Tồn kho | 56 / 53 | 32 / 27 | 79 / 75 | 31 / 39 |
| Nhập hàng vào kho | 107 / 81 | 62 / 61 | 157 / 113 | 62 / 75 |
| Danh mục mặt hàng | 135 / 75 | 46 / 55 | 444 / 323 | 99 / 116 |
| Danh mục khách hàng | 80 / 72 | 43 / 48 | 410 / 357 | 112 / 116 |
| Chi tiết hoạt động ngày | 243 / 232 | 217 / 212 | 265 / 262 | 216 / 208 |
| Tổng hợp kết quả kinh doanh | 408 / 421 | 377 / 380 | 417 / 394 | 402 / 401 |

Hai báo cáo cuối cần cách 2, **chưa làm thử**. Ước tính từ số đo: quay lại tab mà số liệu không đổi còn khoảng 60 ms.

## Phạm vi

Làm: ba cách trong [`cach-lam.md`](cach-lam.md), cho khung chính. Phần mở màn nằm trong `ScreenFactory.CreateView` nên bản cảm ứng cũng được hưởng.

Không làm:
- Không nhớ đệm dữ liệu nghiệp vụ, không bỏ việc đọc lại CSDL.
- Không chuyển việc nạp sang luồng nền (màn sẽ hiện trống rồi mới có số, trái bước 1).
- Không sửa FastReport. Mở báo cáo lần đầu, hoặc số liệu đã đổi, vẫn tốn thời gian biên dịch như hiện nay.

## Các file

- [`cach-lam.md`](cach-lam.md): quy tắc của từng cách
- [`nghiem-thu.md`](nghiem-thu.md): tiêu chí nghiệm thu, kế hoạch, rủi ro
- [`su-dung-dich-vu.md`](su-dung-dich-vu.md): phần làm tiếp cho tab Sử dụng dịch vụ (D1 đến D3)
- [`quan-ly-ban-hang.md`](quan-ly-ban-hang.md): phần làm tiếp cho tab Quản lý bán hàng (E1 đến E3)
