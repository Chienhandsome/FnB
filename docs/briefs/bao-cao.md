# Brief: Menu Báo cáo y hệt app gốc

- Spec: [`docs/specs/bao-cao/`](../specs/bao-cao/index.md) (index, doi-chieu, nghiep-vu, dot-giao, cau-hoi). **ĐÃ DUYỆT 30/11.** Chưa code, chưa chạy agy, chưa commit. Base `origin/main` @ `72517a9` (30/11).
- Làm gì: đọc `SREPORT` trên bản chép `DATA.fdb` (chỉ `isql` đọc, thư mục tạm), đối chiếu menu `MainMenuBuilder.cs:350-383`, đọc SQL/mã gốc của tồn quỹ, công nợ, lãi gộp, XNT (file:dòng trong `nghiep-vu.md`).
- Phát hiện: menu thật là **cây `SREPORT`** (8 nhóm gốc, 11 nhóm con, **108 báo cáo bật** = 35 SQL + 73 tự sinh; 1 báo cáo tắt). Code có 49 mục (đều có thật); thiếu 59 (toàn nhóm Kho 35, 5 nhóm con Bán hàng 23, Thẻ trả trước 1). Trên `main` đã có 2 (Chi tiết hoạt động ngày, KQKD) nhưng mục menu chưa nối.
- Nền in đã đủ (`LoadReportTemplate`, `EmbeddedReportPreviewController`, `*ReportDataBuilder`); quyền có sẵn ở `SREPORTROLE`.
- Đề xuất 8 đợt: B0 nền, B1 công nợ+tồn quỹ (7), B2 lãi gộp và quản trị (7), B3 bán hàng SQL+biểu đồ (9), B4 kho SQL (7), B5 máy tự sinh+bán hàng tự sinh (24), B6 kho tự sinh (28), B7 danh mục/đặt hàng/quỹ/món xóa (24). Tổng mới 106.
- Bug cần Chiến quyết (ví dụ số ở `cau-hoi.md`): Tổng hợp công nợ NCC sai dấu (14 triệu thay vì 6 triệu), 2 bug biểu đồ, Total sai ở 2 báo cáo tháng, tồn quỹ dấu `LOAI=2`, giảm giá tổng bill chi tiết ≠ tổng hợp, chia `QUYDOI`. KQKD `TangGiam` đã sửa sẵn trên `main`.
- Mới phát hiện: lọc nhóm cháu của lãi gộp tổng hợp nối sai bảng; `GiaTriTon` XNT luôn bằng `Ton × GIAVON` (tài liệu cũ nói "tồn 0 vẫn in giá trị" là không đúng theo mã).
- Còn thiếu / CHỜ (không mở app gốc vì phiên khác đang selftest): WHERE gốc của 73 báo cáo tự sinh (CHỜ-1, chặn B5–B7), thứ tự/chữ hoa thường menu, `@TODATE` công nợ, tồn quỹ `LOAI=2`, đơn vị chẵn, `LOAI 5/6`; danh sách đủ ở `cau-hoi.md`.
- Chưa kiểm: chưa đọc lại 12 SQL/mã (ghi THEO DOCS), chưa biết FastReport 1.2.47 dựng biểu đồ không, DB mẫu 0 hóa đơn nên chưa đối chiếu số.
