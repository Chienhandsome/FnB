# Giao diện: màn Lưu vết hoạt động sau khi mở rộng

Xem [index.md](index.md). Quy tắc mức độ ở [nghiep-vu.md §2](nghiep-vu.md). Màu và cỡ chữ lấy từ `ThemeManager`/token, không hard-code. Không cuộn dọc ở 1366×768. Hỗ trợ 125% DPI.

## 1. Bố cục

```
┌ Thanh lọc chung (2 hàng) ─────────────────────────────────────────────────────┐
│ [Tất cả thao tác | Theo hóa đơn]   Từ [..] Đến [..]   Tài khoản [..]  [Tải dữ liệu] │
│ Chức năng [..]  Mức độ [..]  Lọc dữ liệu [.............]  [■ Chỉ dòng cảnh báo]  │
├───────────────────────────────────────────────────────────────────────────────┤
│ (chế độ Theo hóa đơn) │  CHI TIẾT THAO TÁC                                      │
│  HÓA ĐƠN              │  Mức độ | Ngày | Giờ | Số đơn hàng | Nội dung | ...      │
│  Số HĐ [....]         │                                                         │
│  lưới hóa đơn         │                                                         │
├───────────────────────────────────────────────────────────────────────────────┤
│ Chú thích: ● Nghiêm trọng  ● Cảnh báo  ● Lưu ý   ·   Đang hiện 312 dòng (12 cảnh báo) │
└───────────────────────────────────────────────────────────────────────────────┘
```

- **Chọn chế độ** bằng hai nút liền nhau (kiểu nút chọn một), nằm đầu thanh lọc. Mở màn thì chọn sẵn **"Tất cả thao tác"**.
- **Từ / Đến / Tài khoản / Tải dữ liệu** chuyển từ hai khung cũ lên **thanh lọc chung**, dùng cho cả hai chế độ. Đổi ngày hoặc tài khoản thì tải lại ngay, như gốc.
- **Chế độ Tất cả thao tác:** ẩn khung "HÓA ĐƠN" bên trái, lưới chi tiết chiếm hết chiều ngang.
- **Chế độ Theo hóa đơn:** hiện khung "HÓA ĐƠN" bên trái như cũ (ô Số HĐ và lưới hóa đơn). Mọi luật của chế độ này giữ như spec gốc.
- Ô **Chức năng** có mục đầu "(Tất cả)", sau đó là các giá trị lấy từ DB ([nghiep-vu.md §1.1](nghiep-vu.md)).
- Ô **Mức độ** có các mục: "(Tất cả)", "Nghiêm trọng", "Cảnh báo trở lên", "Lưu ý trở lên".
- Nút gạt **"Chỉ dòng cảnh báo"** tương đương chọn "Lưu ý trở lên", làm tắt cho người dùng cảm ứng. Bật nút này thì ô Mức độ tự chuyển theo.
- Nút **Xóa lưu vết** (ẩn, Ctrl+Shift) giữ nguyên như gốc.

## 2. Lưới chi tiết

- Thêm cột đầu **"Mức độ"**, rộng vừa chữ "Nghiêm trọng" cộng chấm màu. Dòng Bình thường để trống cột này.
- Các cột còn lại giữ thứ tự của spec gốc. Ở chế độ Tất cả, cột "Bàn" đổi tiêu đề thành **"Bàn / đối tượng"**.
- **Màu từng dòng:**
  - **Nghiêm trọng:** nền `Danger` pha 12% với nền lưới, chữ `Danger` đậm.
  - **Cảnh báo:** chữ `Danger`, nền thường.
  - **Lưu ý:** chữ `Accent`, nền thường.
  - **Bình thường:** mặc định.
  - Dòng đang chọn vẫn dùng màu chọn của theme, nhưng giữ chữ đậm cho dòng Nghiêm trọng.
- Rê chuột lên ô **Nội dung** thì hiện đủ câu (tooltip), vì câu dài bị cắt.
- **Nhấp đúp** dòng có số đơn hàng thì mở chế độ Theo hóa đơn tại bill đó ([nghiep-vu.md §1.3](nghiep-vu.md)).

## 3. Chân màn

- Bên trái: **chú thích màu**, gồm ba chấm và ba tên mức.
- Bên phải:
  - **Số dòng:** "Đang hiện N dòng (M cảnh báo)", trong đó M là số dòng từ mức Lưu ý trở lên.
  - **Báo chạm giới hạn 5.000 dòng** khi chạm ([nghiep-vu.md §1.1](nghiep-vu.md)).
  - **Chữ hướng dẫn khi trống**, tùy chế độ:
    - Tất cả thao tác: "Không có thao tác nào trong khoảng đã chọn".
    - Theo hóa đơn: giữ câu cũ.
- Cảnh báo "Chức năng lưu vết hoạt động hiện không được kích hoạt" (spec gốc §2.4) vẫn hiện ở đầu màn khi cấu hình tắt.

## 4. Ghi chú kỹ thuật cho UI

`ActivityLogView.cs` đang có 890 dòng. Đợt 1 có chạm vào file này, nên phải tách theo luật dự án: mỗi file mới không quá 500 dòng. Cách tách đề xuất: `ActivityLogView.cs` (khung, thanh lọc), `ActivityLogView.BillMode.cs` (lưới hóa đơn), `ActivityLogView.LogGrid.cs` (lưới chi tiết, màu, tooltip), `ActivityLogView.Footer.cs` (chú thích, đếm). Không đưa SQL vào View.
