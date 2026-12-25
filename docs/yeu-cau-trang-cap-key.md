# Yêu cầu cho trang cấp key: số máy con và hai mã phần mới

Gửi: Khôi (trang quản lý và máy chủ `admin.kivarosoft.tech`). Từ: đội Kivaro FnB, 25/12/2026.
Bổ sung cho mục 4 của `DONG_BO_KIVARO.md` và mục A3 của `GOI_VA_NGHIEP_VU_NGANH.md`.

## 1. Thêm ô "Số máy con"
Kivaro FnB sắp chạy được 1 máy chủ và nhiều máy con chung dữ liệu. Chỉ **máy chủ** có key; key ghi số máy con được ghép.

| Việc | Yêu cầu |
|---|---|
| Ô nhập | "Số máy con", số nguyên từ 0, mặc định **0**. Đã thử tới 10 máy; nhập trên 10 thì nhắc, không cấm |
| Chỗ hiện | Lúc Kích hoạt, lúc sửa hoặc gia hạn key, lúc tạo key dán tay. Danh sách khách có cột số máy con |
| Phần mềm | Trước mắt chỉ `KIVARO-FNB` |
| Lưu | Theo từng máy (key), như gói đang làm. Gia hạn, đổi gói thì giữ nguyên số này |
| Key cũ | Coi là 0, không phải cấp lại |

## 2. Ghi vào key
Thêm một dòng vào nội dung key, **trước khi ký**:

```
clients=3
```

- Chỉ chữ số 0–9. Không dấu cộng, trừ, chấm, phẩy, không chữ. Viết sai thì phần mềm coi là 0.
- Không có dòng này, hoặc để trống, là 0: khách vẫn bán trên máy chủ, chỉ không ghép được máy con.
- Có ở cả key `ONLINE` và `MANUAL`. Lệnh `/api/v1/register`, `/api/v1/check` giữ nguyên, chỉ nội dung `license` thêm dòng này.
- Đổi số trên trang thì lần hỏi kế tiếp của máy khách phải nhận key có số mới.
- Bản Kivaro FnB đang bán bỏ qua dòng lạ nên không bị ảnh hưởng.

## 3. Phần mềm hiểu số này thế nào
- Đếm theo máy **đã ghép**, không đếm máy đang mở. Điện thoại, màn hình bếp, TV không tính.
- Giảm số: máy ghép trước được giữ, máy ghép sau cùng bị chặn. Máy chủ vẫn bán.
- Khóa key hoặc hết hạn: máy con khóa theo máy chủ.
- Dùng thử 7 ngày được 2 máy con. Kích hoạt mà quên điền thì về 0 và các máy con đang dùng bị chặn, nên trang cần **nhắc khi kích hoạt với số 0**.

## 4. Khai thêm hai mã phần (dòng `features`)
Chiến chốt 24/12, cho `KIVARO-FNB`:

| Mã | Phần | Gói |
|---|---|---|
| `TICHDIEM` | Tích điểm, khách thân thiết | Cao cấp |
| `APPFOOD` | Nhận đơn từ ứng dụng giao đồ ăn | Cao cấp, bán lẻ được |

## 5. Key mẫu để đối chiếu
Khóa thử, không mở phần mềm thật. Mã máy `KVR-EF50-BGX4-TR82-5FWC`, gói Chuyên nghiệp, `clients=3`, hạn 25/12/2027.

Khóa công khai để thử:

```
<RSAKeyValue><Modulus>uRU0ymTYXWK0sMTULQ9wVHe7Ib0IU38KVmfm8dxbJ3/P9UYtvHNZTUBp9LJ4/p3xMYWT0dPk6LL5FtQ7H3LKyL+mkH5IbYhqZx81EHd96SExbB2yPWxAsXqkJsU+IKob0rGHxpBrAUPna6aWAKqroWCJMrQySTOv4NOMKa4K8uJM+/v4xVMmskfNDU97BIyYupGYhfEKf2YAgkaAJs08WIIil5Zo9ZEMeofBfm9xlsP3t1y4BQcYvVJcYUrTQCWptpQi4h2uRGzUbDRcfHZKIFiJvKBvYrYCU8i15OazZpUWVv6m7HJB+CqhF3v4wbX4QZDunxPBfWeGXIlY5bftoQ==</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>
```

Key:

```
KIVARO-LICENSE-1
cHJvZHVjdD1LSVZBUk8tRk5CCmlkPUtWUi1UMwpjdXN0b21lcj1RdWFuIFRodQplZGl0aW9uPVBSTwppc3N1ZWQ9MjAyNi0xMi0yNVQwMDowMDowMFoKZXhwaXJlcz0yMDI3LTEyLTI1VDE2OjU5OjU5WgptYWNoaW5lPUtWUi1FRjUwLUJHWDQtVFI4Mi01RldDCm1vZGU9T05MSU5FCm9mZmxpbmU9MzAKZmVhdHVyZXM9R09JLEtITyxDT05HTk8sTkhBTlNVLEhERFQsQkVQCmNsaWVudHM9Mw==
tJ8mfEq2Tn5EOPPS7nuMAzNQPnxM72bQeUH1NRgXupG+l9mcQhMdwYCs4aq8z7qEWeNLU04pA6DWZ4M1cBDsEm5gDSn3VO9ARqGWGSXIp4eytcvCTowUmPOLdiU3vX19Jaq2GmdCyZBXgfKzB5pKXZclFP89FP3z7nxLM0kXlNohFae5hbKnlaCDUrl+33Ym6qI4EvTYyStyv6U5Lkhwm1RE8uyWJx44pH17Gfg/OZQbgPOyN1UA8uBHtunRvNhG6RCy3HGPsqs5kWJxG1oDHuX1EQFEmTj0m5oTCrmTuw/s0WbQXy5dcAizdOpJb0dST/SFyMwrCsf8PnovOgHVKQ==
```

## 6. Nghiệm thu
| # | Thử | Phải ra |
|---|---|---|
| 1 | Kích hoạt, để trống ô | Key có `clients=0` hoặc không có dòng |
| 2 | Điền 3, máy khách hỏi lại | Key mới có `clients=3`, chữ ký đúng |
| 3 | Đổi 3 thành 5, rồi gia hạn | Vẫn là 5 |
| 4 | Tạo key dán tay với số 2 | Có `clients=2` |
| 5 | Nhập -1, 2.5, chữ | Trang không nhận |

Xong thì nhắn đội FnB thử với **một máy thật đã khai báo**. Không cần gửi khóa bí mật.
