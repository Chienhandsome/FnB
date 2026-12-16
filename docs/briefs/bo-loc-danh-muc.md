# Bộ lọc danh mục (nút bánh răng)

- 16/12: spec [`specs/bo-loc-danh-muc/`](../specs/bo-loc-danh-muc/index.md) Chiến duyệt, làm đợt 1 (Mặt hàng, Khách hàng, Nhà cung cấp).
- Code đợt 1: commit `08c1e01` (Claude viết; agy hết hạn mức model Claude, không ghi file nào). `Publish-AgyFeature.ps1 -ClaudeDirect`.
- File chính: `CatalogView.Filters.cs`, `CatalogFilterPanel.cs`, `Dialogs/CatalogFilterDialog.cs`, `CatalogFilterService.cs`, `CatalogFilterRepository.cs`, `CatalogFilterXml.cs`.
- Đã kiểm: build, Test-Rules; ảnh 3 màn và hộp thiết lập; script tạm trên bản chép `DATA.fdb`:
  lọc chữ/ô chọn/ô tích, giữ giá trị sau Làm mới, ghi lại XML gốc y hệt (Mặt hàng, Khách hàng), lưu rồi mở lại điền ngày đúng.
- Chưa kiểm: cột định lượng (bản chép không có dữ liệu khớp để thử), chọn nhóm cha, tài khoản không phải Admin,
  app gốc đọc cấu hình do bản mới lưu, lưu vết sau khi lưu, ghép ô lọc với F3 và nút cây, bấm tay.
- Selftest: một lần chạy ngoài ý muốn (quên `-SkipSelfTest`): 2530 đạt, 1 lỗi "Trạm mặc định [Nghiệm thu 2]" (nguyên nhân và cách sửa: `tram-mac-dinh.md`).
- Còn lại: đợt 2 (danh mục cây khác), đợt 3 (màn danh sách, cần duyệt riêng).

## Ghi chú app gốc

- Thử trên bản chép (scratchpad phiên). Chấp nhận/Hủy ở hộp của gốc: chọn nút rồi nhấn Space.
- Gốc ghi `STABLEDESC.FILTERCONFIG`; đóng màn mở lại mới thấy.
