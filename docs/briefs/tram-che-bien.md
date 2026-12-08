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

## Đợt 2 `tram-che-bien-d2`: CHƯA LÀM
- Thuế theo nhóm trong OrderCalculator (CalcTotals, ValidateInvoice) qua `KitchenStationCache.ResolveTaxRate`; dòng thiếu ProductGroupId tra theo mặt hàng.
- HĐĐT thuế suất từng dòng (EInvoiceCalculator). Logic tiền: lệch spec thì dừng hỏi Chiến.

## Ghi chú quy trình
- Test-AgyScope báo nhầm cảnh báo git "LF will be replaced by CRLF" là file ngoài phạm vi; tạm chữa bằng đổi file về CRLF (tree không đổi). Sửa script cần Chiến "go".
- Publish tự thêm "feat:" vào tiêu đề: không truyền "feat:" trong -Title.
