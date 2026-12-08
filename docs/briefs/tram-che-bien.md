# Brief: Trạm chế biến, thuế theo nhóm, ảnh nhóm

Spec: `docs/specs/tram-che-bien/` (duyệt 08/12/2026), giao agy tách 2 đợt.

## Đợt 1 `tram-che-bien-d1`: ĐÃ PUSH `833d7f1` (issue #89)
- File phụ `DATA_TRAM.FDB` (TR_TRAM, TR_NHOM có THUESUAT), sao lưu/phục hồi tay + tự động.
- Cấu hình ▸ Trạm chế biến (thêm/sửa/xóa/thứ tự/in thử); hộp sửa nhóm có combo trạm + thuế suất riêng (chỉ lưu).
- F10 theo trạm: thay hẳn phân tuyến theo loại đồ; trạm thiếu máy in báo và không ghi TINCHEBIEN; món không trạm không in.
- Cây chọn món có ảnh nhóm (SIMAGEID), chỉ nạp ảnh nhóm đang dùng.
- `KitchenStationCache.ResolveTaxRate(groupId, path)` sẵn cho đợt 2 (kế thừa cha, lỗi trả null).
- 2 vòng agy. Vòng 2 sửa: ImageList dispose ảnh sớm (văng lỗi, cây trống), Draw.Mix đảo tham số, mất TRAMID của trạm ngừng dùng khi lưu nhóm, nạp cả thư viện ảnh.

## Chưa kiểm
- Selftest không chạy (Chiến chốt chỉ build); ca in chế biến cũ agy viết lại theo trạm.
- Chưa in thật: tách phiếu 2 trạm, in bù khi thiếu máy, cờ mỗi món một phiếu, chuyển/gộp bàn, sao lưu/phục hồi file `_TRAM`.
- AppFood: món không gắn nhóm thì không in phiếu chế biến (khác trước, đúng quy tắc).

## Đợt 2 `tram-che-bien-d2`: DỪNG GIỮA CHỪNG 08/12 (bàn giao, chưa push, issue #90)
- Spec bổ sung HĐĐT nhiều thuế suất đã duyệt: `hddt-nhieu-thue-suat.md` (`ef7ff4d`).
- agy r1 xong, code nằm ở worktree `D:\Working\fnb-agy-work\tram-che-bien-d2` (KHÔNG xóa), base `ef7ff4d`.
  Ghi chép từng bước: `D:\Working\fnb-agy-work\_tmp\tram-che-bien-d2\notes.md`.
- Đã làm: thuế theo nhóm trong OrderCalculator (CalcTotals, ValidateInvoice), GroupTaxRateResolver, nối đủ chỗ gọi thật,
  HĐĐT nhánh nhiều thuế suất (EInvoiceCalculator.MultiRate.cs), selftest SelfTest.GroupTax.cs (chưa chạy).
- Claude đã đọc hết diff, build ĐẠT, Test-Rules ĐẠT. Chưa publish.
- Còn 2 câu hỏi tiền chờ Chiến:
  1. Đổi thuế suất nhóm khi đang có bàn mở: Thanh toán/In tạm báo "Dữ liệu hóa đơn lỗi" vì không tính lại tổng.
     Đề xuất: tính lại + lưu tổng bill đang mở trước khi kiểm (agy vòng 2).
  2. HĐĐT: phần lệch làm tròn thuế vào nhóm cộng thuế lớn nhất có thuế suất > 0 (spec ghi "lớn nhất"). Đề xuất chấp nhận.

## Ghi chú quy trình
- Test-AgyScope báo nhầm cảnh báo git "LF will be replaced by CRLF" là file ngoài phạm vi; tạm chữa bằng đổi file về CRLF (tree không đổi). Sửa script cần Chiến "go".
- Publish tự thêm "feat:" vào tiêu đề: không truyền "feat:" trong -Title.
