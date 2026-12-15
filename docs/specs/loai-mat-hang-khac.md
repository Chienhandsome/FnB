# Spec: Ô "Khác" trong hộp mặt hàng + danh mục Loại mặt hàng

- Trạng thái: **ĐÃ DUYỆT** (Chiến 15/12 "Duyệt, giao agy"). Việc 51 trong `temp/fix.md`. Chiến chốt 15/12/2026: ô Khác **cũng là danh mục** (như gốc); Khác để trống **như gốc**; Cập nhật nhanh **như gốc**.
- Đảo quyết định 21/11 "bỏ radio Khác" (`danh-muc-mat-hang.md` §5 #3, #7 và dòng chú thích đầu `ProductEditDialog.cs`).
- Loại: vừa. Không đổi cấu trúc DB. Mẫu làm theo: danh mục ĐVT (`danh-muc-don-vi-tinh.md`, commit `b6b4823`).

## 1. Bằng chứng app gốc (Claude xem bản chép, Admin, 15/12)
- Hộp "MẶT HÀNG - THÊM MỚI", Loại mặt hàng: 5 radio, radio thứ 5 **"Khác"** + ô chọn bên phải (chỉ hiện khi tick Khác). Danh sách: một **dòng trống** + Combo, Combo mở, Dịch vụ, Dịch vụ theo giờ (có icon), chân **Thêm / Tải / Danh mục**. Mã gốc: `lueDLOAIMATHANGID.LoadData(DLOAIMATHANG)`, lọc `ID <> '0','1','2','3'`.
- "Danh mục" mở hộp **"Loại mặt hàng"** ("Cho phép bạn quản lý và chỉnh sửa danh mục loại mặt hàng"): Thêm mới ▾ (Thêm loại mặt hàng, Thêm thư mục, Thêm thư mục con, Thêm phân cách), Xóa, Chỉnh sửa, Làm mới, Thùng rác; ô **Giá trị mặc định**; danh sách đủ **8 loại** (cả 0–3), có icon; nút Thoát.
- Hộp sửa "LOẠI MẶT HÀNG - SỬA" / "- THÊM MỚI": **Tên loại mặt hàng**, **Ảnh** (combo icon), 3 ô tick **Có bán hàng**, **Có tồn kho**, **Có định lượng**; thanh Phím tắt / Trước (F10) / Sau (F11) / Tạo mới; Lưu, Lưu & Mới, Lưu & thoát, Thoát. Thêm mới: 3 ô tick đều trống, Ảnh trống. Loại có sẵn (vd Combo) **sửa được** cả tên và 3 cờ.
- Chưa thử: xóa (không bấm, tránh đụng dữ liệu) → lấy theo framework chung đã xem ở ĐVT: Xóa = đưa vào thùng rác, hộp Thùng rác có Khôi phục.
- DB (bản chép): `DLOAIMATHANG` cột `ID, NAME, NOTE, STATUS, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE, AUTOID, SIMAGEID, COBANHANG, COTONKHO, CODINHLUONG` + audit; 8 dòng `0`–`7` (cờ như `danh-muc-mat-hang.md` §3.2). `STABLEDESC` `5e8762f9-…` "Loại mặt hàng", `DEFAULTID` rỗng. Không có mục menu riêng. Tham chiếu duy nhất: `DMATHANG.DLOAIMATHANGID`.

## 2. Làm gì
1. **Hộp mặt hàng** (`ProductEditDialog`): thêm radio thứ 5 "Khác" dưới "Mặt hàng mở", ô chọn bên phải chỉ hiện khi tick Khác. Danh sách = `DLOAIMATHANG` `STATUS = 30`, bỏ `0`–`3`, có dòng trống đầu; có icon. Bỏ nhãn chỉ-xem "loại cũ… giữ nguyên khi lưu" (loại 4–7 và loại tự thêm nay hiện bằng Khác + ô chọn).
   - Khác + ô trống: **cho lưu**, ghi `DLOAIMATHANGID = ''` (như gốc; mọi truy vấn đã `COALESCE(…,'0')`).
   - Luật lưu 2.1 (#3 Combo mở cảnh báo, #4/#5 định lượng, #8 combo không chứa NVL) giữ nguyên trong `ProductRules`; luật tự chuyển sang pha chế theo `CODINHLUONG` giữ nguyên (đọc cờ của loại đang chọn, kể cả loại tự thêm).
2. **Chân Thêm / Tải / Danh mục** cho ô Khác (`CatalogLinks.ProductTypes`, như `CatalogLinks.Unit.cs`). Thêm → hộp sửa loại; lưu xong tự chọn loại mới. Tải → nạp lại. Danh mục → hộp "Loại mặt hàng".
3. **Danh mục Loại mặt hàng** (`ProductTypeCatalogView` + `ProductTypeEditDialog` + `ProductTypeRepository`), theo khung ĐVT: danh sách phẳng có icon (đủ 8 loại có sẵn + loại tự thêm), Thêm mới, Chỉnh sửa, Xóa (vào thùng rác, `RecycleBinDialog` dùng chung), Làm mới, Thùng rác, Giá trị mặc định (`STABLEDESC.DEFAULTID`).
   - Hộp sửa: Tên loại mặt hàng * (không trùng, câu báo kiểu ĐVT "Loại mặt hàng '<tên>' đã tồn tại trong hệ thống!"), Ảnh (thư viện icon như ĐVT), Có bán hàng, Có tồn kho, Có định lượng. Thêm mới: 3 cờ trống. ID loại mới: GUID như framework gốc.
   - Xóa vĩnh viễn trong Thùng rác: chặn khi còn mặt hàng dùng (`DMATHANG.DLOAIMATHANGID`), câu báo dùng chung như ĐVT.
   - Giá trị mặc định: lưu như ĐVT; hộp mặt hàng **không** dùng nó (gốc mặc định radio Kiêm vật tư) — chỉ lưu cho giống gốc.
   - Quyền: dùng quyền của Danh mục mặt hàng (như ĐVT).
4. **Cập nhật nhanh mặt hàng:** bỏ chặn "loại hộp mặt hàng không cho chọn" (`ProductQuickUpdateService` ~dòng 212, `ProductQuickUpdateDialog` ~dòng 241): hộp mặt hàng nay chọn được mọi loại đang dùng, nên ở đây cũng vậy (spec `cap-nhat-nhanh-va-dinh-luong.md`: ràng buộc dùng đúng phép kiểm của hộp mặt hàng). `ProductRules.CanCreateType` = mọi loại `STATUS = 30` (hoặc bỏ hàm).
5. Không làm thư mục / phân cách (danh sách phẳng, như ĐVT) → ghi `docs/khac-app-goc.md`. Không làm tiền giờ cho "Dịch vụ theo giờ" (chỉ là một loại trong danh sách).

## 3. Rủi ro đã biết (giữ như gốc)
- Sửa cờ của loại có sẵn (vd bỏ "Có tồn kho" của Kiêm vật tư) đổi hành vi tồn kho ở bán hàng (`ServiceOrderRepository` đọc `COTONKHO`). Gốc cho sửa; bản mới cũng cho, không cảnh báo thêm.
- Luật 2.1 #4/#5/#8 và in chế biến theo **ID** (0–7), không theo cờ: loại tự thêm có "Có định lượng" vẫn không bị bắt định lượng như combo (giống gốc).

## 4. Nghiệm thu
- [ ] Hộp mặt hàng: 5 radio; tick Khác hiện ô chọn (trống + Combo, Combo mở, Dịch vụ, Dịch vụ theo giờ + loại tự thêm); bỏ tick ẩn ô.
- [ ] Tạo Combo qua hộp: bắt định lượng, chặn NVL; Combo mở hiện cảnh báo nhưng vẫn lưu; mở lại hộp: Khác + Combo được chọn đúng.
- [ ] Khác + trống lưu được, DB ghi `''`, lưới cột Loại trống.
- [ ] Thêm từ chân ô Khác: lưu loại mới → ô tự chọn loại đó. Tải nạp lại. Danh mục mở hộp Loại mặt hàng 8 loại + icon.
- [ ] Trùng tên bị chặn; xóa vào thùng rác, khôi phục; xóa vĩnh viễn loại đang dùng bị chặn.
- [ ] Cập nhật nhanh: đổi một mặt hàng sang Combo (có định lượng) qua được; sang Combo mà không có định lượng thì lỗi dòng như hộp.
- [ ] Bố cục hộp mặt hàng không vỡ ở 100%/125% DPI, 5 bảng màu.
