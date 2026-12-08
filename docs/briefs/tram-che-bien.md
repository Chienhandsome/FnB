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

## Đợt 2 `tram-che-bien-d2`: ĐÃ PUSH `a07cca0` (issue #90)
- Spec bổ sung HĐĐT nhiều thuế suất `hddt-nhieu-thue-suat.md` (`ef7ff4d`), 2 quyết định Chiến chốt 08/12 ghi vào spec.
- r1: thuế theo nhóm trong OrderCalculator (CalcTotals, ValidateInvoice), GroupTaxRateResolver, nối đủ chỗ gọi thật,
  HĐĐT nhiều thuế suất (EInvoiceCalculator.MultiRate.cs), selftest SelfTest.GroupTax.cs (8 ca).
- r2: bill đang mở tự tính lại thuế khi Thanh toán/In tạm nếu chỉ lệch tiền thuế (TableService.TaxRefresh.cs),
  thêm 1 ca selftest DB.
- Build ĐẠT, Test-Rules ĐẠT, Claude đọc hết diff.

## Chưa kiểm (đợt 2)
- Selftest không chạy: 8 ca thuần + 1 ca DB viết sẵn (nghiệm thu 10–15d Chưa kiểm).
- Chưa thử tay: bill 2 thuế suất, đổi thuế suất khi bàn đang mở, Điều chỉnh hóa đơn, trả hàng.
- HĐĐT nhiều thuế suất chưa xuất thử trên môi trường test của nhà cung cấp.

## Ghi chú quy trình
- Test-AgyScope báo nhầm cảnh báo git "LF will be replaced by CRLF" là file ngoài phạm vi; tạm chữa bằng đổi file về CRLF (tree không đổi). Sửa script cần Chiến "go".
- Publish tự thêm "feat:" vào tiêu đề: không truyền "feat:" trong -Title.
