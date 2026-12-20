# Phần bổ sung: tab Sử dụng dịch vụ

- Trạng thái: Chiến yêu cầu làm tiếp 20/12/2026, đã code. Base: `origin/main` @ `c007af4`
- Lý do: A1 đòi giảm 30% khi quay lại tab, ba cách đầu mới giảm 25%.

## Đo phần còn lại (118 ms một lần nạp lại, có lấy mẫu)

| Phần | ms |
|---|---|
| Dựng lại 32 ô bàn và các tab | 39 |
| Đọc danh sách bàn | 34 |
| Đổ lại ô khách hàng (chỉ 3 mục) | 24 |
| Còn lại: khu vực, mặt hàng, khách, mở kết nối | khoảng 20 |

## Quy tắc

- **D1. Đọc bàn.** Câu SQL cũ đếm phiếu sửa chữa và tìm phiếu đặt bàn bằng 5 câu con, chạy lại cho từng bàn. Nay mỗi loại đọc một lần cho mọi bàn rồi ghép theo `DBANID`. Điều kiện giữ nguyên: phiếu sửa chữa chưa xong; phiếu đặt `STATUS` = 30, trong ±30 phút, chưa mở thành hóa đơn, lấy phiếu có giờ sớm nhất. Đây là chỗ duy nhất đổi câu SQL so với phạm vi ở [`index.md`](index.md). `LoadTables` dùng chung nên bản cảm ứng và đặt món từ xa cũng đọc theo cách này.
- **D2. Ô bàn.** Vẫn đọc lại CSDL mỗi lần. Khu vực (thứ tự, tên, vị trí, có biểu tượng hay không), danh sách và thứ tự bàn, cỡ ô, cờ hiện ghi chú, bảng màu đều như lần trước thì đổ số liệu mới vào ô đang có; khác một thứ thì dựng lại toàn bộ như cũ.
- **D3. Ô khách hàng.** Danh sách đọc về giống hệt thì không đổ lại, chỉ chọn lại khách của hóa đơn. Chữ đang gõ dở vẫn bị bỏ như cũ. Chỉ áp cho màn này, các màn khác vẫn dùng `SetItems`.
