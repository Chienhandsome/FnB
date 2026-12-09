# Spec: Màn hình phụ cho khách và cây hiển thị giá

- Trạng thái: **ĐÃ DUYỆT 09/12/2026** (Chiến: "duyệt"; Q1–Q4 và các mục [mặc định Claude] theo đề xuất). Chưa code — Chiến dặn chờ.
- Base: `origin/main` @ `50f1ae7`
- Loại: **nặng** (luồng mới ở quầy + trang web LAN + cổng COM; chỉ hiển thị, không ghi tiền/kho/công nợ, không đổi `DATA.FDB`).
- Nguồn: đối chiếu KZPOS 09/12/2026 (`D:\DownLoad\doi-chieu-kzpos-flow-09-12.md` §3 mục 2) và app gốc: form `Màn hình phụ` (`POS_TAP_SRC_EXPORT/SFORM/Màn hình phụ__f58cacd3/ts_code.cs`), cây hiển thị giá trong `Hóa đơn nhà hàng__f3f7bb77/code.cs` (`WriteToCustomerDisplay`, `WriteToCustomerDisplaySingle`).
- Chiến chốt 09/12 (hỏi trước khi viết): chạy **cả hai** kiểu (cửa sổ màn hình 2 + trang web LAN); cập nhật **như app gốc** (khi bấm Thanh toán); thêm **VietQR** và **câu chào/cảm ơn**; **làm luôn** cây hiển thị giá.
- Dựa trên: [`../su-dung-dich-vu.md`](../su-dung-dich-vu.md) (quầy, Thanh toán), [`../order-tu-xa/`](../order-tu-xa/) (máy chủ LAN, VietQR), [`../kds/`](../kds/) (ghép thiết bị bằng QR/khóa).

## Bối cảnh

App gốc có hai thứ cho khách nhìn ở quầy:
1. **Màn hình phụ** (chỉ bản cảm ứng): cửa sổ hiện logo, tên/địa chỉ/điện thoại quán, danh sách món, Tiền hàng, Giảm giá (% và tiền), Tổng cộng. Bill chỉ được đẩy sang khi bấm **Thanh toán**; thoát bill thì xóa trắng. Cờ `CoManHinhPhu`, ảnh `LogoManHinhPhu` (nhóm cấu hình "Cảm ứng").
2. **Cây hiển thị giá** (màn LED nối cổng COM): mỗi lần thêm món hiện tên + "SL x giá = tiền"; bấm Thanh toán hiện "THANH TOAN" + tổng; kiểu 1 dòng chỉ hiện tổng tiền. Cờ `CoCayHienThiGia`, `CongSuDung`, `CayHienThiGia1Dong` (nhóm "Thiết bị khác").

FnB chưa có cả hai; spec Sử dụng dịch vụ ghi cây hiển thị giá "Cắt v1". Năm khóa trên **đã có trong `SCONFIG`** và đã hiện ở Quản trị ▸ Cấu hình toàn hệ thống (kiểm trên bản copy `DATA.fdb` 09/12: `CoManHinhPhu` = 30, các khóa còn lại = 0/trống) nhưng chưa có code đọc.

KZPOS chạy màn hình phụ trên thiết bị khác (tablet/TV quét QR). FnB đã có máy chủ HTTP LAN (Order từ xa, KDS) nên làm thêm bản web dùng lại máy chủ đó.

## Mục tiêu

1. Máy quầy có màn hình thứ hai: bật cờ là cửa sổ màn hình phụ tự mở ở màn 2, như app gốc.
2. Tablet/TV trong LAN mở trang web màn hình phụ, nội dung giống cửa sổ.
3. Khi thanh toán chuyển khoản, khách quét VietQR đúng số tiền ngay trên màn hình phụ.
4. Lúc rảnh hiện câu chào; thanh toán xong hiện lời cảm ơn vài giây.
5. Quán có cây hiển thị giá cổng COM thì chạy như app gốc.
6. Không bật gì thì quầy y như hiện nay.

## Phạm vi

- **Làm:** cửa sổ màn hình phụ (màn 2); trang web màn hình phụ + ghép thiết bị; trạng thái hiển thị (chờ / bill / cảm ơn); VietQR trong lúc thanh toán; câu chào, cảm ơn, ẩn/hiện thông tin quán; cây hiển thị giá 1 dòng/2 dòng; nút thử cây giá.
- **Không làm:**
  - Cập nhật theo từng lần thêm/sửa món trên màn hình phụ (Chiến chọn như app gốc). Riêng cây giá vẫn theo app gốc: hiện từng món khi thêm.
  - Slide ảnh/clip quảng cáo, TV quảng cáo, tỷ lệ quảng cáo/bill như KZPOS.
  - Agent Windows riêng, truy cập từ internet.
  - Đẩy bill từ **máy quầy khác** sang trang web (máy chủ LAN chỉ chạy trên một máy — xem [Q1](nghiem-thu.md#4-câu-hỏi-mở)).
  - Hiện bill ở màn hình Order từ xa trên điện thoại, đơn AppFood.
  - Đổi cách tính tiền, mẫu in, luồng thanh toán.

## Các file phần

| File | Nội dung |
|---|---|
| [`nghiep-vu.md`](nghiep-vu.md) | Khóa cấu hình, trạng thái hiển thị và lúc chuyển, dữ liệu bill hiển thị, VietQR, máy chủ web + ghép thiết bị, cây hiển thị giá |
| [`giao-dien.md`](giao-dien.md) | Bố cục màn hình phụ (cửa sổ + web), hộp Màn hình phụ ở máy quầy, các ô cấu hình |
| [`nghiem-thu.md`](nghiem-thu.md) | Acceptance criteria, kế hoạch implement, rủi ro, câu hỏi mở |
