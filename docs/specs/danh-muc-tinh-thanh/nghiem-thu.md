# Nghiệm thu, kế hoạch, câu hỏi

## Acceptance criteria

- [ ] Ô Tỉnh thành có 3 nút Thêm / Tải / Danh mục, kể cả khi danh sách trống; dialog chỉ đọc thì không có.
- [ ] Thêm → lưu → tỉnh mới được chọn; lưu khách rồi mở lại vẫn đúng.
- [ ] Thêm tên trùng (khác hoa thường, khác dấu) bị chặn đúng câu ở `nghiep-vu.md`; tên trống bị chặn.
- [ ] Không có chỗ nào tạo thư mục hay cấp con; combo và lưới là danh sách phẳng.
- [ ] Dòng mới có `STATUS = 30`, `ITEMTYPE = 0`, `SORTORDER`, `AUTOID` đúng, `PARENTID` trống; app gốc mở cùng DB thấy đủ các tỉnh.
- [ ] Xóa tỉnh chưa dùng: mất hẳn. Xóa tỉnh đang có khách, có chỉ tiêu, hoặc đang là cha của dòng khác: bị chặn.
- [ ] Sửa khách giữ tỉnh đã `STATUS = 0`: lưu không mất giá trị.
- [ ] Giá trị mặc định: chọn rồi thêm khách mới thì ô tự điền; sửa khách cũ không bị đổi (Q3).
- [ ] Bấm ra ngoài danh sách xổ, app không bị lặn xuống.
- [ ] Build 0 lỗi, `tools/check/Test-Rules.ps1` ĐẠT, không đổi schema.

## Kế hoạch implement

1. `Domain`: model dòng tỉnh thành.
2. `Data`: `ProvinceRepository` (đọc danh sách, lưu, xóa có kiểm tham chiếu), theo mẫu `BookingMethodRepository`.
3. `UI`: `ProvinceCatalogView`, `ProvinceEditDialog`, `CatalogLinks.Provinces`, `CustomerEditDialog` (gắn link, giữ giá trị không còn hiện).
4. Cập nhật `anh-xa-combo.md`; selftest `HeadlessCustEdit` đang đòi ô này không có link (`SelfTest.ComboFooterB1.cs`) phải sửa theo.
5. Viết selftest repository; **chỉ chạy khi Chiến đồng ý**.

## Chưa xác minh ở app gốc

Không còn mục nào. Đã thử 11/12: "Giá trị mặc định" ghi `STABLEDESC.DEFAULTID`; khách mới tự điền tỉnh đó.

## Câu hỏi mở (kèm mặc định đề xuất)

- **Q1.** Bỏ Thùng rác, xóa hẳn như các danh mục khác? *Đề xuất: đúng.*
- **Q2.** Bỏ chọn Ảnh? *Đề xuất: bỏ.*
- **Q3.** Làm ô "Giá trị mặc định"? Nó ghi một giá trị vào `STABLEDESC`, app gốc dùng chung. *Đề xuất: làm.*
