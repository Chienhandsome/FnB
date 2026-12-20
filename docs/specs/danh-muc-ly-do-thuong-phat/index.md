# Spec: Danh mục Lý do thưởng phạt

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 20/12/2026, Q2, Q3, Q5 theo đề xuất; đã đối chiếu app gốc 20/12); đã code, chưa bấm thử
- Yêu cầu: Chiến 20/12 trong chat, "làm danh mục Lý do thưởng phạt", mẫu [`danh-muc-tinh-thanh`](../danh-muc-tinh-thanh/index.md).

## Bối cảnh

Ô **Lý do** ở phiếu Thưởng phạt ([`RewardPenaltyEditDialog`](../../../Kazuko_FnB/Kazuko_FnB.UI/Dialogs/RewardPenaltyEditDialog.cs)) chỉ chọn từ bảng `DLYDOTHUONGPHAT`, không thêm hay sửa được trong bản mới. Spec [`nhan-su-thuong-phat-tam-ung.md`](../nhan-su-thuong-phat-tam-ung.md) và [`danh-muc-hop-thoai`](../danh-muc-hop-thoai/index.md) đều để mục này lại vì chưa có màn danh mục. Đợt gắn thanh chân combo (20/12) cũng bỏ ô này vì lý do đó. Bảng trong bản chép CSDL có 2 dòng: "Doanh số", "Tính sai cho khách".

## Mục tiêu

Thêm, sửa, xóa (thùng rác), khôi phục lý do thưởng phạt trong bản mới; ô Lý do có thanh chân 4 nút Thêm / Sửa / Tải / Danh mục như các combo khác.

## Phạm vi

Làm: hộp danh mục (khuôn `ProvinceCatalogView`), hộp Thêm/Sửa, thùng rác, "Giá trị mặc định", thanh chân cho ô Lý do.
Không làm: cây, thư mục, ảnh biểu tượng, đổi cấu trúc CSDL, mục menu mới (xem Q1), đổi cách phiếu Thưởng phạt lưu lý do.

## Các file

- [`nghiep-vu.md`](nghiep-vu.md): dữ liệu, quy tắc, chỗ chưa xác minh ở app gốc.
- [`giao-dien.md`](giao-dien.md): hộp danh mục, hộp Thêm/Sửa, ô Lý do.
- [`nghiem-thu.md`](nghiem-thu.md): tiêu chí, kế hoạch, câu hỏi mở.
