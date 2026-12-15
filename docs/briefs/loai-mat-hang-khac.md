# loai-mat-hang-khac — ô "Khác" + danh mục Loại mặt hàng

Spec: `docs/specs/loai-mat-hang-khac.md` (duyệt 15/12; đảo quyết định 21/11 bỏ radio Khác). Việc 51 `temp/fix.md`. Issue #134.

## Đã làm (commit 615ee8e, agy gemini-4-neon-high, 1 vòng + 1 lượt chạy lại)
- Hộp mặt hàng: radio thứ 5 "Khác" (hàng 3 dưới 4 radio), ô chọn loại bên phải chỉ hiện khi tick; danh sách = dòng trống + DLOAIMATHANG ngoài 0..3, có icon; chân Thêm / Tải / Danh mục. Khác + trống lưu `''` như gốc. Bỏ nhãn chỉ-xem loại cũ.
- Danh mục Loại mặt hàng (`ProductTypeCatalogView`, `ProductTypeEditDialog`, `ProductTypeRepository`): theo khung ĐVT, 8 loại có sẵn + loại tự thêm (ID GUID), Tên/Ảnh/3 cờ, thùng rác dùng chung, Giá trị mặc định ở STABLEDESC.DEFAULTID; quyền theo Danh mục mặt hàng.
- Cập nhật nhanh: bỏ chặn đổi sang Combo/Combo mở/Dịch vụ; luật định lượng, combo không chứa NVL giữ nguyên.
- Dùng chung: `LookupCombo.ItemIconResolver` (tùy chọn, vẽ icon trong popup), `CatalogHostDialog` thêm tham số subtitle.

## Bằng chứng app gốc
- Claude mở bản chép 15/12: ô Khác + chân Thêm/Tải/Danh mục, hộp "Loại mặt hàng", hộp sửa Tên/Ảnh/3 cờ. Chưa bấm thử Xóa (bị chặn) → xóa lấy theo khung ĐVT.

## Chưa kiểm
- Selftest 7 ca (`SelfTest.LoaiMatHangKhac*.cs`) chưa chạy; ca mốc 5.7 trong SelfTest.cs đổi điều kiện, tên ca cũ chưa đổi.
- Ảnh dựng chỉ có hộp mặt hàng (chưa tick Khác); chưa xem hộp danh mục và ô chọn khi mở.
- Loại có sẵn 0..7 vào thùng rác được như gốc (vd xóa "Mặt hàng kiêm vật tư"): chưa có chặn.
