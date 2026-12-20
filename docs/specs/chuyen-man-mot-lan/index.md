# Spec: Chuyển màn hiện đủ một lần

- Trạng thái: **ĐÃ DUYỆT** (Chiến 20/12/2026; Q1: bản cảm ứng và tab con để ngoài đợt này)
- Ngày: 2026-12-20. Base: `origin/main` @ `5bbefab`
- Loại: chỉ hiển thị; không đổi nghiệp vụ, SQL, CSDL

## Bối cảnh

Khi chuyển tab ở khung chính, người dùng thấy màn mới hiện dần từng phần, kèm mảng trắng và phần còn sót của màn cũ (ảnh Chiến gửi 20/12, màn AppFood). Máy Chiến khoảng 0,5 giây, máy yếu có thể hơn 1 giây.

Nguyên nhân: `MainForm.ShowSelectedView` và `ActivateView` làm mọi việc ngay trên cửa sổ đang hiện:

1. Ẩn màn cũ, hiện màn mới. Lần đầu phải tạo cửa sổ con và bố cục.
2. Quay lại tab thì nạp lại CSDL trên luồng giao diện ([`tu-nap-lai-tab.md`](../tu-nap-lai-tab.md)), lúc màn mới đã hiện.
3. Từng control tự xóa nền rồi tự vẽ. `DoubleBuffered` chỉ gộp trong một control.
4. `FieldLabels.BoldWhenShown` tô đậm nhãn sau khi màn đã hiện.

## Số đo trước khi sửa

Máy Chiến, 1920×1080, 96 DPI, bản chép CSDL dev, bản Debug, lượt chạy thứ hai. Đơn vị ms. Đo bằng exe riêng mô phỏng chuỗi của `MainForm`, chưa gồm bước tô đậm nhãn.

| Màn | Tạo màn (màn cũ còn nguyên) | Mở lần đầu: thấy vẽ dở | Quay lại tab: thấy vẽ dở |
|---|---|---|---|
| Sử dụng dịch vụ | 251 | 419 | 279 |
| Quản lý bán hàng | 111 | 291 | 162 |
| Chi tiết hoạt động ngày | 565 | 214 | 401 |
| Tổng hợp kết quả kinh doanh | 418 | 74 | 469 |
| Tồn kho | 107 | 130 | 97 |
| AppFood | 166 | 227 | 57 |

## Mục tiêu

- Màn cũ đứng yên nguyên vẹn, rồi màn mới hiện đầy đủ trong một lần.
- Thời gian chuyển màn gần như không tăng.

## Phạm vi

**Làm:** mọi lần đổi màn trong vùng nội dung của `MainForm`: mở tab, chuyển tab, đóng tab đang xem, đóng tất cả, mở báo cáo có tham số từ tab Báo cáo, mở tab Sửa mẫu.

**Không làm:**
- Rút ngắn thời gian nạp dữ liệu hoặc đổi luật nạp lại khi quay lại tab (bước 2, Chiến chốt riêng).
- Bản cảm ứng, hộp thoại, tab con bên trong một màn, đổi theme.
- Nạp dữ liệu ở luồng nền.

## Các phần

- [`giao-dien.md`](giao-dien.md): người dùng thấy gì, luật của lớp phủ.
- [`nghiem-thu.md`](nghiem-thu.md): tiêu chí, kế hoạch, rủi ro, câu hỏi.
