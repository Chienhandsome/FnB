# Xóa dữ liệu (Quản trị) — 10/12/2026

Spec: `docs/specs/xoa-du-lieu.md` §6, §7 (đã duyệt). Code: commit `9f74a68` (agy, 3 vòng), issue #108.

## Đã làm
- Hộp 19 ô, ngày, Tất cả, sao lưu bắt buộc, mật khẩu người đang đăng nhập, bảng đếm và xác nhận.
- Chỉ admin; xóa trong một giao dịch; ghi lưu vết sau khi xóa; không xóa danh mục, không xóa hóa đơn chưa thanh toán.
- Bảng lương không có `NGAY` xét theo tháng, năm (Chiến chốt 10/12).
- Thử trên bản sao CSDL: từng ô, cả 19 ô, Tất cả, sai mật khẩu, không phải admin, sao lưu lỗi: đạt.

## Chưa kiểm
- Bấm thử trong app (hộp xác nhận, tiến trình, tệp sao lưu); khôi phục lại từ tệp sao lưu đó.
- Lỗi giữa chừng thì hoàn tác (chỉ đọc code). Nhiều máy cùng bán lúc đang xóa.
- Luật bảng bị xóa là đề xuất đã duyệt, **không đối chiếu được app gốc** (hộp gốc đòi mật khẩu không ai biết).

## Đối chiếu app gốc (11/12, 19 ô, trước 01/06/2026, bản chép)
- Giống: mốc "nhỏ hơn ngày chọn" theo `NGAY`; hóa đơn đã trả, phiếu kho 1–4, thu/chi, lương và các mục còn lại.
- Lệch duy nhất: gốc **xóa cả hóa đơn chưa thanh toán** trước mốc. Đã sửa theo gốc (Chiến chốt 11/12), spec §8, chưa commit.
- `TLUUVET`, `TSOINCHEBIEN`, `TSOHOADON` mất dòng sau mốc là do gốc tự dọn lúc thoát app (cũ hơn 30 ngày / theo cấu hình), không do hộp này. Nên ba ô đó chưa được hộp gốc thử thật. Bản mới chưa thấy có đoạn tự dọn.
- Chưa thử: `LOAI` 97/98/99, `TDONHANGGIO`, tích riêng từng ô.
- Bản sửa thử trên bản sao CSDL (ô hóa đơn): 6 hóa đơn, 12 dòng con, khớp số gốc đã xóa.

## Lưu ý
- Script thử tạm ở thư mục scratchpad của phiên, không nằm trong repo.
- Bản chép app gốc đã chèn dữ liệu thử: `D:\Working\fnb-agy-work\_tmp\pos-tap-xoa` (dùng lại nếu có mật khẩu).