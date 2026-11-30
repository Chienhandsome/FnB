# Brief: Menu Báo cáo B0 (nền)

- Spec: [`docs/specs/bao-cao/`](../specs/bao-cao/index.md) (đợt B0 trong dot-giao.md). Base 29957a4 (30/11).
- **Đã push `a50c2b5` lên main** (agy vòng 1, không có vòng sửa; Claude không sửa code).
- Làm: cây menu Báo cáo đọc từ SREPORT (STATUS 30, 8 nhóm gốc cố định, nhóm con và lá theo SORTORDER, tên giữ chữ hoa); quyền SREPORTROLE MODE 30 (admin xem hết); KQKD và Chi tiết hoạt động ngày mở màn có sẵn; mục lá khác mở "Báo cáo này chưa làm".
- Kiểm: build 0 lỗi, không cảnh báo mới; selftest mốc 1608 → 1614 đạt, 0 lỗi (6 ca T1–T6). Claude đọc hết diff 1709 dòng, đối chiếu từng tiêu chí với code ca test.
- Dùng chung đã sửa (có lý do trong AGY-NOTES): ScreenFactory.cs, SelfTest.cs.
- Còn: khung lọc/xem/in báo cáo (đợt B1 trở đi); bấm thử trên bản sao CSDL (Chiến); chưa kiểm 125% DPI.
- Điều chưa kiểm: cách map nhóm người dùng qua SGROUPUSERID với dữ liệu thật (ca T3 dùng nhóm test); thứ tự 8 nhóm gốc chỉ kiểm trên bản chép.
