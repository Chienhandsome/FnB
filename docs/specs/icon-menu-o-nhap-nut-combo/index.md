# Icon menu chuột phải, ô nhập kiểu textfield, nút Sửa trên combobox danh mục

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 16/12/2026)
- Loại: **nặng** (nút Sửa đụng quyền và mở hộp sửa của 24 danh mục).
- Base khảo sát: `origin/main` `03299a5`.
- Nguồn: Chiến giao 16/12 trong chat (3 việc) và chốt 4 điểm, thêm yêu cầu làm cả các lưới nhập khác.

## Bối cảnh
- Menu chuột phải (`ThemedContextMenu`) đang tắt lề icon.
- Ô nhập trên lưới chỉ khác ô thường ở màu nền, hộp Thêm nhanh bàn vẫn khó thấy chỗ gõ.
- Thanh chân combobox danh mục có Thêm / Tải / Danh mục, chưa có Sửa, không màu, không icon.

## Mục tiêu
Nhìn là biết mục menu làm gì và chỗ nào gõ được; sửa được mục đang chọn ngay từ combobox.

## Phạm vi
Làm:
- Icon cho mọi mục của mọi `ThemedContextMenu`, kể cả menu con, "Phím tắt ▾", khoảng ngày, khay hệ thống, tab tràn.
- Hộp Thêm nhanh bàn dùng textfield thật; mọi ô nhập chữ/số/chọn trên lưới vẽ dạng textfield.
- Thanh chân combobox: thêm Sửa, màu theo chức năng, icon.

Không làm:
- Menu Cắt/Sao chép/Dán mặc định của Windows trong ô nhập chữ.
- Menu chính (đã có icon), màn cảm ứng `Touch/*`, web/KDS.
- Đổi nghiệp vụ lưu, luật kiểm, quyền, cấu trúc CSDL.

## Các file phần
| File | Nội dung |
|---|---|
| [`giao-dien.md`](giao-dien.md) | Icon menu, textfield trên lưới và hộp Thêm nhanh bàn, hình thức thanh chân |
| [`nghiep-vu.md`](nghiep-vu.md) | Hành vi và quyền của nút Sửa, danh mục phải nối |
| [`nghiem-thu.md`](nghiem-thu.md) | Tiêu chí nghiệm thu, kế hoạch chia đợt, rủi ro |

Spec này thêm vào [`combo-chan-them-tai-danh-muc`](../combo-chan-them-tai-danh-muc/index.md): thanh chân từ 3 nút thành 4 nút (app gốc chỉ có 3, Chiến yêu cầu thêm).
