# Cách làm

## 1. Dùng chung một kết nối đọc trong một lần mở hoặc chuyển tab

- C1. Thêm `ReadScope` ở tầng Data. Trong phạm vi đó, các lượt `DbHelper.Read` cùng CSDL, cùng luồng dùng chung một kết nối; ra khỏi phạm vi thì đóng ngay.
- C2. Chỉ bật ở hai nơi: `ScreenFactory.CreateView` và đoạn nạp lại trong `MainForm.ActivateView`. Chỗ khác chạy như cũ.
- C3. Chỉ áp cho đọc. `DbHelper.InTransaction` (ghi) vẫn mở kết nối riêng.
- C4. Đang đọc dở mà có lượt đọc lồng bên trong thì lượt lồng mở kết nối riêng như cũ.
- C5. Lượt đọc bị lỗi thì bỏ kết nối chung, lượt sau mở cái mới.
- C6. Tên bảng (`FormRepository.TableNameOf`) chỉ nhớ trong phạm vi một lần mở màn, không giữ lâu hơn.

## 2. Không dựng lại báo cáo khi không có gì đổi

- B1. Quay lại tab báo cáo vẫn đọc lại số liệu và mẫu từ CSDL.
- B2. So với lần dựng trước: toàn bộ bảng dữ liệu, tham số, nội dung mẫu, cấu hình ẩn hiện cột, logo và ngày hiện tại. Giống hết thì giữ trang đang xem; khác bất kỳ điểm nào thì dựng lại như hiện nay.
- B3. Bấm nút nạp, F5 hoặc Xem thì luôn dựng lại.
- B4. Dấu so (SHA-256 của mọi thứ ở B2) phải tính trước khi đưa dữ liệu cho FastReport, vì script của mẫu kết quả kinh doanh sửa thẳng vào bảng.
- B5. Áp cho ba nơi dùng `EmbeddedReportPreviewController`: Chi tiết hoạt động ngày, Tổng hợp kết quả kinh doanh, báo cáo SQL.

Người dùng thấy khác: trang và vị trí cuộn đang xem được giữ khi số liệu không đổi. Mẫu nào in giờ lập thì giờ đó là lần dựng gần nhất.

## 3. Menu chuột phải chỉ bố cục một lần

- M1. `ThemedContextMenu` hoãn bố cục trong lúc thêm mục, bố cục ngay đầu lúc hiện menu (`SetVisibleCore`). Hình dạng, thứ tự, phím tắt không đổi.
