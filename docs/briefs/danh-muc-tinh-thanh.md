# Brief: danh mục Tỉnh thành

- 11/12: spec `docs/specs/danh-muc-tinh-thanh/` đã duyệt (Q1-Q3 theo đề xuất, danh sách phẳng). Code xong, base `ee7e2d3`.
- Thêm: `ProvinceRepository`, `ProvinceCatalogView`, `ProvinceEditDialog`, `AuditText.Province`, `CatalogLinks.Provinces`; gắn vào dialog Khách hàng (giá trị mặc định, giữ tỉnh không còn hiện).
- Đã thử trên bản chép app gốc: mặc định lưu ở `STABLEDESC.DEFAULTID`. DB gốc không đổi.
- Build 0 lỗi, Test-Rules ĐẠT. Làm tay, không qua agy.
- Chưa kiểm: chưa bấm thử bản mới, chưa viết và chưa chạy selftest (kể cả ca `ComboFooterB1` vừa sửa theo).
- Cùng thư mục làm việc còn bản sửa popup combo bị lặn xuống (commit riêng) và thẻ `SubType` do Visual Studio tự thêm vào `Kazuko_FnB.UI.csproj`.
