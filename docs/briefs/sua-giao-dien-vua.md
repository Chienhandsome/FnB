# Sửa lỗi giao diện mức vừa (10/12/2026)

Patch `sua-giao-dien-vua.patch`, apply trên `1337bca`. Đã áp và commit trên `main`. Nguồn lỗi: `soat-giao-dien.md`, mức Vừa.

- Nhóm mặt hàng, Khách hàng, Nhóm khách hàng, Nhóm người dùng: nới cột nhãn.
- Thu nợ theo đơn: nhãn "không còn hóa đơn nợ" đặt lại dưới tiêu đề cột.
- Đặt hàng: ô màu bỏ chữ "Màu"; các ô trong khung "Tiền" dời xuống 14. Theo dõi đặt phòng: nới cột trái cho đủ ngày.
- Bảng màu có Primary cùng tông Info (Xanh Biển): bàn "Tạm tính" dùng màu Warning (`TableMapView.StatusTone`).
- Đầu thẻ trang chủ theo bảng màu (`Primary` 20%). Cam Nắng đổi từ vàng kem sang cam nhạt.

Đã kiểm: build đạt, `Test-Rules.ps1` đạt, `git apply --check` đạt; chụp lại ở 125% DPI. Không chạy selftest.
Chưa làm: banner trang chủ (ảnh), thanh công cụ và nền đen của FastReport (thư viện), "(/1 0.5 c..." ở Mặt hàng
(cố ý cắt bằng dấu ba chấm khi tên đơn vị dài), toàn bộ mức Nhẹ.
Chưa kiểm: DPI 100%/150%, thao tác thật.
