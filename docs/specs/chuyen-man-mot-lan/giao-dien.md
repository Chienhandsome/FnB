# Giao diện: lớp phủ khi chuyển màn

## Người dùng thấy gì

1. Bấm tab hoặc mục menu: con trỏ chuyển sang đồng hồ chờ, màn cũ đứng yên.
2. Khi chuyển tới tab đã mở, dải tab tô sáng tab mới ngay, trước khi nạp dữ liệu. Mở tab mới thì tab hiện sau khi tạo xong màn, như hiện nay.
3. Màn mới hiện đủ trong một lần: khung, nút, lưới, dữ liệu, nhãn đậm.

Không thêm hiệu ứng mờ dần, vòng quay hay chữ "Đang tải".

## Trình tự

| Bước | Việc |
|---|---|
| 1 | Tạo màn mới nếu chưa có (như hiện nay, màn cũ vẫn hiện) |
| 2 | Chụp vùng nội dung, hiện lớp phủ mang ảnh đó đúng vị trí, chờ lớp phủ thật sự lên màn hình |
| 3 | Vẽ lại dải tab |
| 4 | Dưới lớp phủ: đổi màn, bố cục, nạp lại dữ liệu nếu tới lượt, khôi phục dòng chọn và vị trí cuộn, tô đậm nhãn (lần hiện đầu tiên) |
| 5 | Ép vẽ xong toàn bộ vùng nội dung, kể cả control con, rồi chờ Windows ghép khung hình |
| 6 | Bỏ lớp phủ |

Báo cáo mở từ tab Báo cáo với tham số mới: bước gán tham số và tải cũng nằm trong bước 4.

## Luật của lớp phủ

- **L1. Phạm vi:** chỉ che vùng nội dung dưới dải tab. Thanh tiêu đề, menu, thanh nút, dải tab, thanh trạng thái không bị che.
- **L2. Cửa sổ:** là cửa sổ không viền thuộc `MainForm`, không lấy focus, không hiện ở thanh tác vụ và Alt+Tab, không nằm trên ứng dụng khác.
- **L3. Ảnh chụp:** chỉ chứa nội dung của `MainForm`, không dính menu đang đóng, tooltip hay cửa sổ khác đè lên.
- **L4. Bấm chuột trong lúc chờ:** cú bấm vào vùng bị che bị bỏ, không rơi xuống màn mới.
- **L5. Có hộp thoại thì bỏ lớp phủ trước:** mọi hộp thoại mở ra lúc đang chuyển màn (báo lỗi nạp dữ liệu, cảnh báo) phải hiện trên màn thật. Nhiều màn tự gọi `Msg.Error` trong hàm nạp, nên xử lý ở một chỗ chung, không sửa từng màn.
- **L6. Luôn được gỡ:** có lỗi ở bất kỳ bước nào thì lớp phủ vẫn được gỡ và lỗi đi tiếp như hiện nay.
- **L7. Lồng nhau:** chuyển màn gọi lồng nhau chỉ dùng một lớp phủ, gỡ ở lần ngoài cùng.
- **L8. Không dùng lớp phủ khi:** cửa sổ chính chưa hiện, đang thu nhỏ hoặc nằm ở khay; vùng nội dung rộng hoặc cao bằng 0; bấm lại tab đang xem; đóng tab không phải tab đang xem.
- **L9. Không tạo được lớp phủ** (lỗi chụp, hệ thống không hỗ trợ): chuyển màn như hiện nay, không báo lỗi.

## Giữ nguyên

- Luật nạp lại của [`tu-nap-lai-tab.md`](../tu-nap-lai-tab.md), gồm giữ bộ lọc, dòng chọn, sắp xếp.
- Hỏi lưu khi đóng tab; in chế biến tự động khi rời màn Sử dụng dịch vụ.
- Ô số liệu ở Truy cập nhanh tải ở luồng nền, nên số có thể hiện sau khi màn đã hiện.
