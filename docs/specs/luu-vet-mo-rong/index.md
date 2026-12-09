# Spec: Lưu vết hoạt động mở rộng (xem mọi thao tác, tô màu theo mức độ, ghi đủ)

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 09/12/2026, Q1–Q6 theo đề xuất; viết trên base `main` @ `129cd1b`).
- Spec gốc: [`../luu-vet-hoat-dong.md`](../luu-vet-hoat-dong.md) (đã làm). Spec này **chỉ ghi phần thêm/khác**. Chỗ không nói thì giữ như spec gốc.
- Không đổi cấu trúc CSDL. Bảng `TLUUVET` giữ nguyên cột và giữ nguyên số `PHANLOAI` của app gốc (0–16).

## Bối cảnh

Màn "Lưu vết hoạt động" hiện chỉ xem được theo **hóa đơn**: chọn một bill ở lưới trái thì lưới phải hiện thao tác của bill đó. Đọc code ngày 09/12 thấy ba vấn đề:

1. Khoảng 40 điểm ghi nằm ngoài bán hàng (danh mục nhà cung cấp, kho, nhân sự, lương, thẻ, voucher, khuyến mãi, cấu hình...). Các điểm này ghi `SODONHANG` = ID của bản ghi danh mục, không phải ID hóa đơn, nên **màn xem không bao giờ hiện**.
2. Các dòng đó đều ghi loại `Khac` (14). Thao tác "Xóa nhà cung cấp" vì vậy không có màu nào.
3. Nhiều thao tác **chưa ghi lưu vết**: danh mục mặt hàng, khách hàng, bàn/khu vực, tài khoản người dùng, phân quyền, đăng nhập, hóa đơn điện tử... (danh sách sơ bộ ở [nghiep-vu.md §4](nghiep-vu.md)).

## Mục tiêu

Chủ quán mở một màn là thấy **mọi thao tác** trong khoảng ngày. Dòng nguy hiểm có màu nổi bật, và có nút lọc nhanh "chỉ dòng cảnh báo" để soát cuối ngày.

## Phạm vi

**Làm:**
- Màn xem có thêm chế độ **"Tất cả thao tác"** bên cạnh chế độ **"Theo hóa đơn"** (chế độ cũ giữ nguyên).
- Phân **4 mức độ**: Nghiêm trọng, Cảnh báo, Lưu ý, Bình thường. Mức độ tính bằng quy tắc ở Services, không lưu vào DB. Tô màu theo token, có chú thích màu.
- Lọc theo tài khoản, chức năng, mức độ, ô gõ tìm; có nút "Chỉ dòng cảnh báo".
- Ghi lưu vết cho những thao tác còn thiếu (đợt 2).
- Xóa toàn bộ lưu vết thì ghi lại một dòng mức Nghiêm trọng.

**Không làm:**
- Không thêm cột, bảng hay chỉ mục vào DB. Không đổi số `PHANLOAI`.
- Không gửi cảnh báo ra ngoài (Zalo, email).
- Không ghi lưu vết cho thao tác chỉ đọc (xem báo cáo, xem danh mục).

## Chia đợt

| Đợt | Nội dung | Rủi ro |
|---|---|---|
| **1** | Chế độ "Tất cả thao tác", quy tắc mức độ, màu, bộ lọc, ghi dòng khi xóa toàn bộ lưu vết | Thấp: chỉ đọc, thêm một truy vấn |
| **2** | Bổ sung ghi lưu vết ở các điểm còn thiếu (nghiep-vu.md §4), theo thứ tự ưu tiên | Trung bình: chạm nhiều màn, mỗi chỗ phải ghi trong cùng transaction với thao tác |

## Các file

- [nghiep-vu.md](nghiep-vu.md): truy vấn chế độ "Tất cả", quy tắc mức độ, quy ước nội dung khi ghi, danh sách điểm còn thiếu.
- [giao-dien.md](giao-dien.md): bố cục màn sau khi thêm chế độ, màu, chú thích, bộ lọc.
- [nghiem-thu.md](nghiem-thu.md): tiêu chí nghiệm thu, kế hoạch implement, rủi ro và câu hỏi mở.
