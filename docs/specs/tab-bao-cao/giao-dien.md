# Giao diện: tab Báo cáo

Quy tắc nghiệp vụ ở [nghiep-vu.md](nghiep-vu.md); file này chỉ nói bố cục.

## 1. Thanh nút

`[nút người dùng chọn] | Ghi chú · Báo cáo · Thoát · Tùy chỉnh` (sát mép phải, như cụm cố định hiện có).
Biểu tượng báo cáo có sẵn trong `IconCatalog`/`Assets` (dùng cái nút Báo cáo đã dùng trước 03/12).

## 2. Bố cục tab

```
┌ Tất cả | Thường dùng | Tìm kiếm ┐┌ Tham số báo cáo ──────────┐┌ Các bước xem báo cáo ┐
│ (cây thư mục)                   ││ TÊN BÁO CÁO               ││ 1. Chọn báo cáo...    │
│─────────────────────────────────││ [Từ ngày][Đến ngày][▼]    ││ 2. Nhập tham số...    │
│ (báo cáo trực tiếp)             ││ [lọc 1] [lọc 2] ...       ││ 3. Bấm Hiển thị...    │
│                                 ││ [Mẫu ▼]                   ││ 4. Xem/In/Excel...    │
│                                 ││ [   Hiển thị   ]          ││                       │
└─────────────────────────────────┘└───────────────────────────┘└───────────────────────┘
```

- Cột trái ~30% bề ngang, khung tham số ~45%, khung hướng dẫn phần còn lại; dưới 1280 px bề ngang thì
  ẩn khung hướng dẫn.
- Tab con "Tất cả": hai ô xếp dọc, có thanh kéo đổi tỉ lệ (mặc định 50/50).
- Khung tham số: các ô xếp theo hàng, tự xuống dòng như dải lọc hiện có; chỉ khung tham số cuộn dọc
  khi quá nhiều ô, cả tab không cuộn.
- Khung hướng dẫn: 4 bước tĩnh (chữ viết lại theo bản mới, không chép nguyên câu gốc), không có câu
  "liên hệ với chúng tôi".
- Thanh trên khung tham số của gốc (Thiết kế mẫu, Tùy chọn tham số, Xem dữ liệu thô): không có.

## 3. Theme, cảm ứng, DPI

- Màu, chữ lấy từ `ThemeManager`/`ThemeTokens`; đổi bảng màu lúc chạy thì tab đổi theo.
  Tab con dùng điều khiển tab con đã có trong app (cùng kiểu với các màn khác), không tự vẽ kiểu mới.
- Dòng cây/danh sách/lưới cao tối thiểu 32 px ở 100% (cảm ứng); nút Hiển thị kiểu nút chính (cam 3D).
- Kích thước nhân theo `DeviceDpi / 96`; vừa 1366×768 ở 100% và 125%.
- Ô ngày, combo, nút chân combo: dùng đúng điều khiển của dải lọc hiện có.
