# Giao diện — HĐĐT tự động

Quay lại [`index.md`](index.md). Luật ở [`nghiep-vu.md`](nghiep-vu.md). Theo quy ước chung của [`../hoa-don-dien-tu/giao-dien.md`](../hoa-don-dien-tu/giao-dien.md) (token màu, `ThemedDialog`, 1366×768 / 125% DPI không cuộn dọc).

## 1. Tab "Cấu hình kết nối"

- Thêm nhóm **Chế độ phát hành** ngay dưới ô "Đang dùng": hai nút chọn **Thủ công** / **Tự động sau thanh toán**. Chú thích nhỏ dưới:
  - Thủ công: "Thu ngân bấm Xuất HĐĐT cho từng bill."
  - Tự động: "Bill thanh toán xong tự xuất hóa đơn với người mua mặc định của bill. Chỉ áp dụng cho bill thanh toán từ lúc bật."
- Tự động mờ khi chưa Đang dùng hoặc nhà cung cấp "(chưa hỗ trợ)"; rê chuột hiện lý do.
- Lưu với Tự động (lần đầu bật): hộp xác nhận "Từ bây giờ mọi bill thanh toán ở cửa hàng <tên> sẽ tự phát hành hóa đơn thật, gửi cơ quan thuế. Tiếp tục?" — **Bật tự động** (cam) / **Thôi**.
- Danh sách cửa hàng bên trái: cạnh tên nhà cung cấp thêm chữ "· Tự động" khi bật.

## 2. Tab "Danh sách hóa đơn điện tử"

- Thêm cột **Tự động**: trống (không qua hàng đợi), "Đang chờ (lần n)", "Xong", **"Cần xuất tay"** (chữ đỏ theo token). Rê chuột xem lý do (`LYDO`) và giờ thử tiếp.
- Bộ lọc Trạng thái thêm mục **"Cần xuất tay"**.
- Thêm nút **Thử tự động lại** (bật khi dòng chọn là Cần xuất tay, theo luật nghiệp vụ §7).
- Dòng tổng cuối lưới thêm: "Cần xuất tay: n".

## 3. Báo trên menu

- Nút menu **HĐĐT** và thẻ "Hóa đơn điện tử" ở Truy cập nhanh hiện số **Cần xuất tay** (huy hiệu đỏ, như số đơn Mới của AppFood); 0 thì ẩn. Bấm mở Danh sách HĐĐT đã lọc sẵn "Cần xuất tay".
- Có bill mới chuyển sang Cần xuất tay: hiện thông báo góc màn hình một lần ("Bill <SOHD> chưa xuất được HĐĐT: <lý do>"), không chặn thao tác bán hàng.
- Không hiện hộp thoại hay âm báo khi tự xuất thành công.

## 4. Hộp Thanh toán

- Không đổi. Không hỏi người mua, không chờ kết quả HĐĐT (thanh toán xong là xong; HĐĐT chạy nền).
