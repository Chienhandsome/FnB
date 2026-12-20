# Phần bổ sung: tab Quản lý bán hàng

- Trạng thái: Chiến yêu cầu làm tiếp 20/12/2026, đã code. Base: `origin/main` @ `67dd526`
- Cùng màn với Điều chỉnh hóa đơn, nên màn đó cũng được hưởng.

## Phần thừa đo được (đang mở một hóa đơn)

| Phần | 22 hóa đơn | 308 hóa đơn |
|---|---|---|
| Đổ lại ô khách hàng | 22 ms | 17 ms |
| Vẽ danh sách, lưới bố cục lại sau mỗi dòng | 12 ms | 41 ms |
| Đọc và vẽ hóa đơn đang mở, làm hai lần | 8 ms | 8 ms |

## Quy tắc

- **E1. Ô khách hàng.** Như D3 ở [`su-dung-dich-vu.md`](su-dung-dich-vu.md): danh sách giống hệt thì không đổ lại.
- **E2. Danh sách hóa đơn.** Dựng đủ các dòng rồi thêm vào lưới một lượt. Áp cho cả lúc lọc và đổi ngày.
- **E3. Hóa đơn đang mở.** Có trong danh sách thì chỉ đọc và vẽ một lần. Bị lọc khỏi danh sách thì vẫn mở lại như cũ.

Không đổi câu SQL.
