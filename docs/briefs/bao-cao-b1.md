# Brief: Menu Báo cáo B1 (công nợ và tồn quỹ)

- Spec: [`docs/specs/bao-cao/b1-cong-no-quy.md`](../specs/bao-cao/b1-cong-no-quy.md). Base 9b06ee4 (30/11).
- **Đã push `5f6f656` lên main** (agy 2 vòng: vòng 1 viết, vòng 2 sửa ca B1-5; Claude không sửa code).
- Làm: khung màn báo cáo SQL chung (`ReportSqlView`: dải lọc từ SREPORT.PARAMS, tải F5, xem trước nhúng, In, Xuất Excel, kiểm tham số bắt buộc); 7 báo cáo: công nợ KH và NCC theo kỳ, đối chiếu KH và NCC, tổng hợp KH và NCC, Báo cáo tồn quỹ. SQL chép nguyên văn từ app gốc, trừ **Tổng hợp công nợ NCC sửa** (phiếu chi trừ nợ, thêm lọc KHONGTHAYDOICONGNO): nợ 170.000 thay vì 230.000 trên dữ liệu thử.
- Kiểm: build 0 lỗi; selftest mốc 1612 đạt, 2 lỗi → 1626 đạt, 0 lỗi (14 ca B1 mới). Claude đọc SQL, service, repository, hậu xử lý Đối chiếu (so `code.cs` gốc), view; đối chiếu số CN-KH-KY (Mua 180.000, TT 120.000, nợ cuối 60.000) khớp số đo trên app gốc.
- Dùng chung đã sửa: ScreenFactory.cs, SelfTest.cs, SelfTest.ReportMenuB0.Ui.cs (ca T5 B0 tránh chọn mục đã làm).
- Còn: bấm thử màn trên bản sao CSDL (Chiến); chưa kiểm 125% DPI; Tồn quỹ và TH-NCC chưa đo lại số trên app mới bằng giao diện (chỉ bằng selftest và SQL).
- Điều chưa kiểm: số TH-NCC trên app gốc (230.000) mới tính từ công thức gốc, chưa đo bằng màn.
