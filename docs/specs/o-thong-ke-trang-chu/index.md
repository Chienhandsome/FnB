# Spec: Ô thống kê ở màn Truy cập nhanh

- Trạng thái: **Đã duyệt** 08/12/2026 (Q1, Q2 theo mặc định), base `75d7d7f`
- Loại: **nặng** (doanh thu, kho, công nợ)

## Bối cảnh

Cuối màn "Truy cập nhanh chức năng" (`QuickAccessView`) đang có 6 ô `StatTile` chỉ có tiêu đề và icon, giá trị luôn là "—". App gốc POS TAP **không có** khối này; đây là phần thêm của bản viết lại. Vì vậy số liệu phải lấy theo đúng các định nghĩa đã chốt ở báo cáo và công nợ, không đặt công thức mới.

## Mục tiêu

Năm ô hiện số thật của **cửa hàng đang đăng nhập**, tự cập nhật, không làm đơ màn hình chính.

## Phạm vi

Làm:
- Bỏ ô "Món bán chạy" (Chiến chốt 08/12). Còn 5 ô: Doanh thu hôm nay, Số đơn hôm nay, Bàn đang phục vụ, Tồn kho sắp hết, Công nợ phải thu.
- Tầng Data: một repository đọc 5 số. Tầng Services: gom phạm vi (cửa hàng, ngày, quyền). UI: gán giá trị, hẹn giờ 60 giây.
- Bố cục lại hàng ô cho 5 ô.

Không làm:
- Không bấm ô để mở báo cáo (để sau nếu Chiến muốn).
- Không thêm cấu hình ẩn/hiện từng ô, không biểu đồ.
- Không ghi CSDL, không đổi schema.

## Các file

| File | Nội dung |
|---|---|
| [nghiep-vu.md](nghiep-vu.md) | Công thức từng ô, phạm vi cửa hàng/ngày/quyền, lúc cập nhật, xử lý lỗi |
| [giao-dien.md](giao-dien.md) | Bố cục 5 ô, định dạng số, trạng thái đang tải/lỗi |
| [nghiem-thu.md](nghiem-thu.md) | Tiêu chí nghiệm thu, kế hoạch implement, rủi ro và câu hỏi mở |

## Quyết định Chiến đã chốt (08/12/2026)

| # | Câu hỏi | Chốt |
|---|---|---|
| C1 | Doanh thu hôm nay | Chỉ bill **đã thanh toán**, cộng tổng cộng sau giảm; bill đang mở không tính |
| C2 | Phạm vi cửa hàng | Cửa hàng đang đăng nhập (công nợ khách vẫn tính toàn hệ thống) |
| C3 | Món bán chạy | **Bỏ ô** |
| C4 | Công nợ phải thu | Chỉ cộng khách có số nợ > 0 |
| C5 | Tồn kho sắp hết | Đếm mặt hàng có tồn tối thiểu > 0 và tồn ≤ tồn tối thiểu |
| C6 | Bàn đang phục vụ | Dạng "7 / 20" |
| C7 | Cập nhật | Khi mở/quay lại màn và mỗi 60 giây khi đang hiện |
| C8 | Tài khoản không gắn cửa hàng (vd Admin) | Giữ "—" ở Doanh thu, Số đơn, Tồn kho sắp hết; không tự cộng mọi cửa hàng |
