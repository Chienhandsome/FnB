# Brief: bắt buộc phiếu thu/chi + mã vạch không trùng (12/12/2026)

- Nguồn: `docs/bao-cao-ra-soat-11-12.md` §12 (rà ràng buộc lưu danh mục, đối chiếu `SCOLUMN.ALLOWEMPTY/ALLOWDUPLICATE` và thử trên app gốc).
- Đã làm:
  - Phiếu thu/chi nhập tay: bắt buộc Tên đối tượng, Phân loại (lý do), Lý do thu/chi (diễn giải); báo gộp từng dòng `Trường "..." không được trống!` như gốc, kèm "Số tiền" nếu chưa nhập. Mã: `VoucherRules.ValidateRequiredFields` (mới), gọi ở đầu `VoucherService.Save` (chỉ màn Phiếu thu/chi dùng; các luồng tạo phiếu tự động như lương, tạm ứng, công nợ không đi qua đây nên không đổi).
  - Mặt hàng: Mã sẵn có (`MASANCO`) không được trùng (bỏ qua khi để trống): `ProductRepository.IsBarcodeTakenIn`, câu báo `Giá trị "x" ở trường "Mã sẵn có" đã tồn tại!`.
- Kiểm: build MSBuild exit 0; `Test-Rules.ps1` ĐẠT (cảnh báo `ProductRepository.cs` 787 → 800 dòng, file cũ). Bấm thử hộp Phiếu thu trên bản chép: Lưu để trống báo đúng 4 dòng như gốc.
- Chưa kiểm: hộp Mặt hàng với mã vạch trùng (chỉ build); không chạy selftest. Selftest cũ có thể đang tạo phiếu thiếu ba trường này (chưa chạy nên chưa biết).
- Còn lại của §12: Khuyến mại Từ/Đến giờ, Đặt hàng, Báo giá, ràng buộc xóa.

## Selftest 12/12 (Chiến đồng ý chạy), 3 lần trên bản chép `POS TAP/Database/DATA.fdb`
- Lần 1: 2038 đạt, 21 lỗi. Lần 2: 2048 đạt, 11 lỗi. Lần 3: **2059 đạt, 0 lỗi** (khoảng 10 phút; lần 1 chạy hơn 30 phút vì ca cũ bấm nút Thống kê F9 mở hộp modal).
- Lỗi thật của app tìm ra: từ `89c9d08` (bỏ mật khẩu mặc định) Sao lưu CSDL, Khôi phục và sao lưu tự động báo "No user password was specified". Sửa: `KazukoConnection.BuildServiceConnectionString` dùng mật khẩu giữ chỗ cho FbBackup/FbRestore khi chưa đặt mật khẩu (embedded bỏ qua mật khẩu).
- Ca thử sửa cho đúng luật mới: dữ liệu phiếu thu/chi thêm đối tượng, lý do, diễn giải (Voucher, Voucher.Ui, Debt, Debt.Ui); ca nút Thống kê F9 chỉ kiểm kích thước (không bấm); ca voucher ở bill chưa trả nay mong bị chặn.

## Bấm thử app 12/12 (trước bàn giao)
- Lỗi: nút thanh công cụ có tên ngắn (Nợ KH, Nợ NCC, Nhập kho, Kiểm kê, Thân thiết, Nhân viên...) mở nhầm màn "sẽ được bổ sung" vì ScreenFactory chọn màn theo Title. Sửa: nút giữ Title gốc, nhãn ngắn do IconToolbar rút (`MainMenuBuilder.Toolbar.cs`). Selftest không bắt được vì dựng màn trực tiếp. Selftest sau sửa: 2059 đạt, 0 lỗi.
- Chưa rõ: bàn 1 trong DATA.fdb mẫu có dòng 234 nhưng Tổng cộng 0 (có thể dữ liệu mẫu).
