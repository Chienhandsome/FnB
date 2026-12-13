# Spec: Style V8 phần 2 (tab chi tiết, thanh cuộn, lưới trống, khối tổng)

- Trạng thái: **ĐÃ DUYỆT 13/12/2026** (Chiến: làm cả P4; P3 chỉ sửa Thống kê doanh thu, màn khác liệt kê trước).
- Base: `origin/main` @ `079c6cb` (đã xong style-v8 V1–V5).
- Loại: nhẹ về nghiệp vụ (không đụng tiền/kho/công nợ, không đổi DB). Ảnh hưởng rộng: 24 chỗ dùng `ThemedTabControl`, mọi lưới đi qua `ThemeApplier.ApplyGrid`.
- Người viết code: agy (Chiến dặn 13/12 "Giao agy làm"), Claude kiểm theo [`workflow-agy.md`](../../workflow-agy.md).
- Nguồn: ảnh trước/sau gửi Chiến 13/12, ảnh mẫu V8 (danh mục khách hàng); đọc `Controls/ThemedTabControl.cs`, `ThemeApplier.cs`, `RevenueReportView.cs`, `Controls/CardPanel.cs`.

## Bối cảnh

Spec [`style-v8`](../style-v8/index.md) đã làm xong. So ảnh trước/sau còn 4 chỗ trông cũ: dải tab chi tiết dưới danh mục (tab mặc định Windows, tràn ra mũi tên ◂▸), thanh cuộn xám mặc định, lưới trống để vùng trắng lớn, khối tổng ở màn thống kê là ô phẳng. Thanh cuộn tự vẽ đã ghi "để sau" ở style-v8 V8-7.

## Mục tiêu

Bốn chỗ trên cùng kiểu với phần đã làm ở style-v8 (màu từ token, bo góc, đổi bảng màu lúc chạy), không đổi nghiệp vụ, phím tắt hay dữ liệu.

## Đợt

| Đợt | Nội dung | Chi tiết |
|---|---|---|
| P1 | Dải tab chi tiết (`ThemedTabControl`) vẽ lại kiểu tab bo góc | [giao-dien.md §1](giao-dien.md) |
| P2 | Lưới trống: icon mờ + "Chưa có dữ liệu" | [giao-dien.md §2](giao-dien.md) |
| P3 | Khối tổng màn thống kê thành thẻ, số tiền to đậm | [giao-dien.md §3](giao-dien.md) |
| P4 | Thanh cuộn mảnh theo theme cho lưới | [giao-dien.md §4](giao-dien.md) |

P4 rủi ro nhất (thay thanh cuộn gốc của Windows), làm sau cùng; Chiến có thể bỏ riêng P4.

## Phạm vi

Làm: 4 đợt trên. Không làm: màn bán hàng / cảm ứng (`Touch/`, cần spec riêng); thanh cuộn của cây, hộp, ô nhập nhiều dòng; đổi icon; đổi nghiệp vụ, DB.

## Câu hỏi cho Chiến (đã trả lời)

1. P4 (thanh cuộn) có làm không, hay chỉ làm P1–P3? → **Làm cả P4** (Chiến 13/12).
2. P3 áp cho màn Thống kê doanh thu; các màn báo cáo khác có khối tổng tương tự thì agy liệt kê trước, Claude trình Chiến rồi mới sửa. Đồng ý không? → **Ok** (Chiến 13/12).

## Các file

| File | Nội dung |
|---|---|
| [giao-dien.md](giao-dien.md) | Chi tiết P1–P4 |
| [nghiem-thu.md](nghiem-thu.md) | Tiêu chí nghiệm thu, file chạm tới, rủi ro |
