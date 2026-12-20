# Brief: Chuyển màn hiện đủ một lần

- Spec: [`specs/chuyen-man-mot-lan/index.md`](../specs/chuyen-man-mot-lan/index.md), Chiến duyệt 20/12/2026. Chưa code, chưa commit.
- Nguyên nhân: `MainForm` đổi màn, nạp dữ liệu và vẽ ngay trên cửa sổ đang hiện. Số đo ở `index.md`.
- Cách làm: phủ ảnh màn cũ lên vùng nội dung, làm xong hết ở dưới rồi mới gỡ.
- Làm trước: thử kỹ thuật (bước 1 của kế hoạch) với Sử dụng dịch vụ, Quản lý bán hàng, AppFood và ba báo cáo. Không đạt thì dừng, báo Chiến.
- Chưa kiểm: lớp phủ trên màn hình thật, máy yếu, 125%; chụp DC với trình xem FastReport.
- Để sau (Chiến chốt riêng): rút ngắn thời gian nạp khi quay lại tab, nhất là Chi tiết hoạt động ngày và Tổng hợp kết quả kinh doanh.
