# Spec: Danh mục Tỉnh thành

- Trạng thái: ĐÃ DUYỆT 11/12/2026 (Q1–Q3 theo đề xuất); đã code, chưa bấm thử

## Bối cảnh

Ô **Tỉnh thành** ở dialog Khách hàng của bản mới chỉ là danh sách chọn, không thêm được dữ liệu (bảng `DTINHTHANH` trống). App gốc cho thêm, tải lại và mở danh mục ngay tại ô đó. Đợt combo trước để lại vì bản mới chưa có màn danh mục này (`../combo-chan-them-tai-danh-muc/`, câu Q2).

## Mục tiêu

Thêm, sửa, xóa tỉnh thành trong bản mới; ô Tỉnh thành có 3 nút **Thêm / Tải / Danh mục** như các combo khác.

## Phạm vi

Làm: màn danh mục (danh sách phẳng), dialog thêm/sửa, thanh chân cho ô Tỉnh thành.
Không làm: cây phân cấp, thư mục (Chiến chốt 11/12: các tỉnh ngang nhau), đổi cấu trúc CSDL, nạp sẵn danh sách 34 tỉnh, mục menu mới, màn Chỉ tiêu doanh thu.

## Các file

- [`nghiep-vu.md`](nghiep-vu.md): dữ liệu, quy tắc, điều đã thấy ở app gốc, chỗ làm khác gốc.
- [`giao-dien.md`](giao-dien.md): màn danh mục, dialog, ô chọn.
- [`nghiem-thu.md`](nghiem-thu.md): tiêu chí, kế hoạch, câu hỏi mở.
