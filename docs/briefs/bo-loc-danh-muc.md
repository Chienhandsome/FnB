# Bộ lọc danh mục (nút bánh răng)

- 16/12: spec [`specs/bo-loc-danh-muc/`](../specs/bo-loc-danh-muc/index.md) Chiến duyệt, làm đợt 1 (Mặt hàng, Khách hàng, Nhà cung cấp).
- Code đợt 1: commit `08c1e01` (Claude viết; agy hết hạn mức model Claude, không ghi file nào). `Publish-AgyFeature.ps1 -ClaudeDirect`.
- File chính: `CatalogView.Filters.cs`, `CatalogFilterPanel.cs`, `Dialogs/CatalogFilterDialog.cs`, `CatalogFilterService.cs`, `CatalogFilterRepository.cs`, `CatalogFilterXml.cs`.
- Đã kiểm: build, Test-Rules; ảnh 3 màn và hộp thiết lập; script tạm trên bản chép `DATA.fdb`:
  lọc chữ/ô chọn/ô tích, giữ giá trị sau Làm mới, ghi lại XML gốc y hệt (Mặt hàng, Khách hàng), lưu rồi mở lại điền ngày đúng.
- Chưa kiểm: cột định lượng (bản chép không có dữ liệu khớp để thử), chọn nhóm cha, tài khoản không phải Admin,
  app gốc đọc cấu hình do bản mới lưu, lưu vết sau khi lưu, ghép ô lọc với F3 và nút cây, bấm tay.
- Selftest: một lần chạy ngoài ý muốn (quên `-SkipSelfTest`): 2530 đạt, 1 lỗi "Trạm mặc định [Nghiệm thu 2]" (nguyên nhân và cách sửa: `tram-mac-dinh.md`).
- Đợt 2 (16/12, Claude viết vì ít code): Bàn/Phòng, Đợt khuyến mại, Voucher, Thẻ trả trước, Mật khẩu wifi.
  Màn nào có khung cây thì có bánh răng. Sửa kèm: cột giờ (`SCOLUMN.FORMAT=TIME`) không vào bộ lọc; ô Từ/Đến đủ rộng.
  Đã kiểm trên bản chép có thêm dòng mẫu: 5 màn lọc chữ đúng, voucher lọc ngày đúng biên. Chưa bấm tay, chưa chạy selftest.
- Đợt 3a (16/12, base `e421186`): Báo giá, Đặt bàn, Phiếu thu/chi đọc ô lọc theo cấu hình, có bánh răng. `agy` viết Data/Service/khung lọc
  (1 vòng, hết hạn mức), Claude viết phần nối 3 màn (`DocumentListFilter.cs`). Bỏ ô Ngày thì nạp mọi phiếu; 3 màn này giờ để trống được ô ngày.
  Đã kiểm: build, Test-Rules, script trên bản chép (cấu hình gốc đúng ô và khoảng ngày, bỏ/thêm ô, lọc chữ, tổng theo dòng hiện, ảnh dựng).
  Chưa kiểm: bấm tay, hộp thiết lập mở từ 3 màn này, tài khoản không phải Admin, thùng rác, app gốc đọc lại. Không viết ca selftest, không chạy.
  Cột `TUGIO`/`DENGIO` (FORMAT trống) hiện thành ô ngày nếu người dùng tự thêm.
- Đợt 3b (16/12, base `5bbefab`, Claude viết vì agy hết hạn mức): Nhập, Xuất, Chuyển kho, Kiểm kê, Công nợ NCC/KH.
  Cấu hình đọc, ghi ở `SFORM` ("Quản lý ...", "Công nợ ..."); cột lấy từ `TDONHANG`, `DNHACUNGCAP`, `DKHACHHANG`.
  4 màn kho thêm tiêu đề "Điều kiện lọc" + bánh răng, ô "Tìm kiếm" luôn hiện (`DocumentListFilter.Host.cs`); bỏ ô Ngày thì nạp mọi phiếu.
  Nhãn theo cấu hình gốc ("Kho kiểm kê" thành "Kho nhập"). Công nợ KH gốc để trống nên chưa hiện ô nào.
  Đã kiểm: build, Test-Rules, script trên bản chép (ô đúng cấu hình gốc, lọc ngày, lọc chữ, bỏ/thêm ô, ảnh dựng).
  Chưa kiểm: bấm tay, hộp thiết lập mở từ 6 màn, lọc theo nhóm NCC (bản chép không có nhóm), tài khoản không phải Admin, in, app gốc đọc lại. Không chạy selftest.
- 16/12, Tồn kho và Tồn nhiều kho (gốc không có, Chiến chốt thêm và lưu riêng): `InventoryView.ConfiguredFilter.cs`,
  6 tiêu chí có sẵn và cột mặt hàng đều thiết lập được, lưu `SFORM` "Tồn kho". `LoadDataByIds` đọc thêm được cột định lượng; sửa thanh cuộn ngang thừa khi ô lọc dài (`FitHeight`).
  Đã kiểm trên bản chép: thêm, gỡ ô; lọc chữ, ô chọn, định lượng (chèn 1 dòng); cấu hình Mặt hàng không đổi; ảnh dựng. Chưa bấm tay, chưa chạy selftest.
  Thấy thêm: Tồn nhiều kho bản mới khác gốc (gốc mỗi kho một cột), theo spec `quan-tri-nho.md` §4, chưa đổi.
- Còn lại: Thưởng phạt, Thông báo sửa chữa không có cây nên chưa có bánh răng.
  Thấy trên ảnh, chưa tra: tab dưới lưới phiếu kho lặp "Phiếu thu / Phiếu chi / Phiếu thu công nợ" hai lần (không thuộc phần sửa).

- 16/12 (sau `9d11464`): Chiến xem hộp thiết lập, bảo làm đẹp hai bảng: dòng cao hơn, tiêu đề cột thay nhãn rời, tên bảng chữ mờ,
  dòng chọn tô nhạt, hộp 900×600. Build, Test-Rules đạt, xem ảnh dựng; chưa bấm thử.

## Ghi chú app gốc

- Thử trên bản chép (scratchpad phiên). Chấp nhận/Hủy ở hộp của gốc: chọn nút rồi nhấn Space.
- Gốc ghi `STABLEDESC.FILTERCONFIG`; đóng màn mở lại mới thấy.
