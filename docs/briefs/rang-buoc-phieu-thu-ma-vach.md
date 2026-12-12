# Brief: bắt buộc phiếu thu/chi + mã vạch không trùng (12/12/2026)

- Nguồn: `docs/bao-cao-ra-soat-11-12.md` §12 (rà ràng buộc lưu danh mục, đối chiếu `SCOLUMN.ALLOWEMPTY/ALLOWDUPLICATE` và thử trên app gốc).
- Đã làm:
  - Phiếu thu/chi nhập tay: bắt buộc Tên đối tượng, Phân loại (lý do), Lý do thu/chi (diễn giải); báo gộp từng dòng `Trường "..." không được trống!` như gốc, kèm "Số tiền" nếu chưa nhập. Mã: `VoucherRules.ValidateRequiredFields` (mới), gọi ở đầu `VoucherService.Save` (chỉ màn Phiếu thu/chi dùng; các luồng tạo phiếu tự động như lương, tạm ứng, công nợ không đi qua đây nên không đổi).
  - Mặt hàng: Mã sẵn có (`MASANCO`) không được trùng (bỏ qua khi để trống): `ProductRepository.IsBarcodeTakenIn`, câu báo `Giá trị "x" ở trường "Mã sẵn có" đã tồn tại!`.
- Kiểm: build MSBuild exit 0; `Test-Rules.ps1` ĐẠT (cảnh báo `ProductRepository.cs` 787 → 800 dòng, file cũ). Bấm thử hộp Phiếu thu trên bản chép: Lưu để trống báo đúng 4 dòng như gốc.
- Chưa kiểm: hộp Mặt hàng với mã vạch trùng (chỉ build); không chạy selftest. Selftest cũ có thể đang tạo phiếu thiếu ba trường này (chưa chạy nên chưa biết).
- Còn lại của §12: Khuyến mại Từ/Đến giờ, Đặt hàng, Báo giá, ràng buộc xóa.
