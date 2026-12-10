# Soát giao diện sau ST1–ST4 (10/12/2026, base `ebd7bfa`, chưa sửa code)

Đã chụp (Cam Nắng + Xanh Biển, máy 125% DPI, bản sao CSDL): 156 màn menu (229 ảnh gồm tab con), 109 hộp thoại, màn đăng nhập.
Chưa chụp được: PayrollCreateDialog, PayrollPayoutDialog, NumberTemplateDialog, TvPairDialog (công cụ chụp không dựng được dữ liệu/thiết bị). CustomerDisplayForm chỉ ra khung đen (chưa có hóa đơn). CatalogHostDialog báo lỗi định nghĩa do công cụ chụp.
Menu 055 (nhập dữ liệu cũ), 079 (báo cáo cấu hình bàn) chưa có màn.

| Màn | Lỗi | Mức |
|---|---|---|
| Nhóm khách hàng (CustomerGroupEditDialog) | Mất cả cột ô tỉ lệ giảm giá, chồng ở góc trên trái. Nguyên nhân: `Layout.cs:133` xét `Box.Visible` khi form chưa hiện | Nặng |
| Mặt hàng (ProductEditDialog) | Thanh tab bị hàng nút che (cả 3 tab); tab Khác cụt nhãn; lưới định lượng cụt tiêu đề | Nặng |
| Nhập Excel báo giá, kiểm kê | Ô tệp tràn, nút "Chọn tệp..." nằm ngoài hộp | Nặng |
| TvSchedule, TvDeviceEdit | Cụt hàng ô thứ T2–CN; cụt các dòng dưới "Âm lượng" | Nặng |
| Quantity, QuoteQuantity, RecordProperties, QrPaperSize, RemoteExitConfirm | Nội dung bị cắt ngang đáy | Nặng |
| Nhóm mặt hàng | Nhãn cụt "Tên nhóm m...", "Đánh mã sản...", "Thuế suất riê..." | Vừa |
| Thu nợ theo đơn | Nhãn "Khách..." đè tiêu đề lưới | Vừa |
| Đặt hàng; Theo dõi đặt phòng (011) | Nút "Màu" chỉ còn "M"; tiêu đề khung "Tiền" bị đè; nút ngày/zoom chật | Vừa |
| Nhóm người dùng; Khách hàng; Mặt hàng | "Ảnh:" còn "Ản"; "Ngày thành lập/sinh n..."; "(/1 0.5 c..." | Vừa/Nhẹ |
| Bàn khu vực, Sử dụng dịch vụ (Xanh Biển) | Màu "Đang dùng" và "Tạm tính" gần như trùng | Vừa |
| Trang chủ (Xanh Biển) | Đầu thẻ vẫn vàng kem (`QuickAccessView.cs:120`), banner ảnh vàng | Vừa |
| Đăng nhập, mọi bảng màu | Ô tích vẫn xanh Windows | Nhẹ |
| Báo cáo (FastReport) | Thanh công cụ, nền chuyển đen kiểu cũ | Vừa (thư viện) |
| Chọn mẫu in | Nút "OK"/"Cancel" tiếng Anh; radio, danh sách kiểu Windows | Nhẹ |
| TV, lưới, cây, ô nhiều dòng | Thanh trượt, ô tích lưới, vùng chọn, thanh cuộn xanh/kiểu Windows | Nhẹ |
| Phiếu thu/chi; tab chi tiết ở Nhập/Xuất/Chuyển/Kiểm kê, Bàn khu vực | Combo khác kiểu; tên tab bị lặp | Nhẹ |
| Cấu hình (In HĐ, Bán hàng, Quản trị) | Phải cuộn dọc | Nhẹ |

Không thấy: nút Xóa sai màu/không đậm, spinner, hộp thông báo hệ thống. Viền đen quanh hộp trong ảnh chưa kiểm là của app hay do công cụ chụp.
Chưa kiểm: DPI 100%/150%, 1366×768, hộp ở chế độ Sửa/Xem có dữ liệu. Công cụ chụp: scratchpad `Shoot.cs` (không đưa vào repo).
