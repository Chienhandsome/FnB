# Brief: đọc công thức nghiệp vụ app gốc và đối chiếu bản viết lại (06/12/2026)

Base `e0965c5`. Chỉ ghi tài liệu, không sửa code, không chạy selftest, chưa commit.

## Đã làm
- Đọc `Hóa đơn nhà hàng`, `Xác nhận thanh toán`, `Phiếu nhập kho`, `Tồn kho`, `Tính lại giá vốn`, `Quản lý bán hàng` (HuyBill), mã `SharedCode` (`DuLieuHoaDonOk`, xuất bằng `BLOBDUMP` từ bản chép DB trong thư mục tạm), báo cáo XNT, lãi gộp (4), công nợ KH/NCC (4).
- Viết 4 file trong `docs/reference/`: `cong-thuc-nghiep-vu.md` (tiền bill, thanh toán, trạng thái), `cong-thuc-kho-gia-von.md`, `cong-thuc-cong-no.md`, `doi-chieu-cong-thuc.md` (lệch, câu hỏi C1–C7). Mỗi công thức có đường dẫn và số dòng nguồn.
- Kết luận: phần tính tiền bill, kiểm hợp lệ, một bill thanh toán, phiếu nhập khớp bản mới. Lệch/chưa rõ: cờ `CONNO`, bill nhóm (ghi cột, cọc), tồn/công nợ lọc `STATUS`, làm tròn và xóa `giaTri` khi tính giá vốn, điểm lạ của lãi gộp, dấu phiếu chi ở báo cáo NCC.

## Còn lại / chưa kiểm
- Chưa chạy app gốc, DB mẫu không có hóa đơn: C1–C4 cần dữ liệu thử trên bản chép ngoài repo.
- Chiến trả lời C1–C7 rồi mới sửa code (nếu có chỗ phải đổi).
- Không đọc lại `Shared.TinhGia` (tiền giờ), phiếu xuất/chuyển/kiểm kê, tồn quỹ (đã có tài liệu cũ).
- File mới chưa commit (đợi Chiến bảo).
