# Bộ lọc ở màn danh mục / danh sách (nút bánh răng)

- Trạng thái: **ĐÃ DUYỆT** (Chiến 16/12/2026: làm đợt 1; Q1–Q3 ở [`nghiem-thu.md`](nghiem-thu.md) theo đề xuất)

## Bối cảnh

App gốc có nút bánh răng ở tiêu đề panel cây bên trái (vd "Nhóm mặt hàng"). Bấm vào mở hộp **Thiết lập bộ lọc**: chọn cột nào thành ô lọc nằm phía trên cây. Bản mới đã bỏ nút này (Chiến, 21/11, [`danh-muc-mat-hang.md`](../danh-muc-mat-hang.md)); spec này **đảo lại quyết định đó** theo yêu cầu 16/12.

Nguồn: bấm thử bản chép app gốc 16/12 và đọc `STABLEDESC`/`SFORM` trên bản chép CSDL.

## Mục tiêu

Người dùng tự chọn ô lọc cho từng màn, lọc danh sách theo nhiều trường cùng lúc, cấu hình dùng chung với app gốc.

## Phạm vi

Màn có cấu hình sẵn trong CSDL gốc (app gốc còn hiện bánh răng ở màn chưa cấu hình, vd Nhà cung cấp):

| Đợt | Màn | Cấu hình ở |
|---|---|---|
| 1 | Mặt hàng, Khách hàng, Nhà cung cấp (kèm khung và hộp dùng chung) | `STABLEDESC` |
| 2 | Các danh mục còn lại có cây nhóm (voucher, thẻ trả trước, wifi, khuyến mại…) | `STABLEDESC` |
| 3 | Màn danh sách chứng từ: phiếu thu/chi, báo giá, đặt hàng, bán hàng, nhập/xuất/chuyển kho, kiểm kê, công nợ | `STABLEDESC`, `SFORM` |

**Không làm:** màn Báo cáo (spec B0 đã chốt không làm); bản cảm ứng; đổi cấu trúc CSDL.

Đợt 3 đụng dải lọc cố định đang có ở từng màn, nên viết thêm phần riêng và duyệt lại trước khi làm.

## Các phần

- [`nghiep-vu.md`](nghiep-vu.md): quy tắc lọc, lưu cấu hình.
- [`giao-dien.md`](giao-dien.md): khung ô lọc và hộp thiết lập.
- [`nghiem-thu.md`](nghiem-thu.md): tiêu chí, kế hoạch, câu hỏi mở.
- [`dot-3.md`](dot-3.md): màn danh sách chứng từ (3a đã duyệt).
