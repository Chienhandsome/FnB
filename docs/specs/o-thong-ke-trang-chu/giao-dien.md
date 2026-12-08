# Giao diện: Ô thống kê màn Truy cập nhanh

Xem [nghiep-vu.md](nghiep-vu.md) cho cách tính số.

## Ô và định dạng

| Thứ tự | Tiêu đề | Icon (giữ như cũ) | Giá trị | Ví dụ |
|---|---|---|---|---|
| 1 | Doanh thu hôm nay | `bar_chart` | tiền có dấu chấm nghìn, không số lẻ, không chữ "đ" | `1.250.000` |
| 2 | Số đơn hôm nay | `todo_list` | số nguyên | `37` |
| 3 | Bàn đang phục vụ | `grid` | `a / b` | `7 / 20` |
| 4 | Tồn kho sắp hết | `package` | `n mặt hàng` | `2 mặt hàng` |
| 5 | Công nợ phải thu | `debt` | như ô 1 | `500.000` |

- Bỏ dòng "Món bán chạy" khỏi `StatDefs`.
- Định dạng tiền dùng hàm định dạng tiền chung đang có của dự án (không tự viết chuỗi định dạng mới trong View).
- Chưa tải xong lần đầu: "—" (như hiện nay). Tải lại định kỳ: giữ số cũ cho tới khi có số mới, không nháy về "—".
- Số quá dài so với ô (ví dụ doanh thu tỷ đồng ở màn hẹp): co chữ hoặc rút gọn theo cách `StatTile` đang vẽ; **không** cắt mất chữ số. Nếu `StatTile` chưa co chữ thì thêm co chữ trong `StatTile`, không đổi màu/cỡ cứng ở màn nghiệp vụ.

## Bố cục

- Hàng ô: màn rộng (đủ chỗ như ngưỡng 900 px × DPI hiện tại) **5 ô một hàng**; màn hẹp **3 ô hàng trên, 2 ô hàng dưới**, ô hàng dưới cùng độ rộng với ô hàng trên, căn trái.
- Giữ nguyên cơ chế nén để không cuộn dọc của `QuickAccessView.LayoutCards`.
- Màu theo theme như hiện tại (`ApplyTheme`), không hard-code màu mới.
