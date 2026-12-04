# Brief: spec in phiếu thu/chi, phiếu kho (03/12/2026)

- Spec `specs/in-phieu/` (đã duyệt). **Đã code và push `4eaf262` (04/12)**, agy 2 vòng; báo cáo: issue #81.
- Đã đối chiếu app gốc (bản chép `pos-tap-goc`): thu, nhập, chuyển, kiểm kê; in thử thu và nhập.
- Gồm: in phiếu thu, chi, nhập, xuất, chuyển, kiểm kê (hộp sửa và danh sách); nút "In", "In danh sách" ở danh sách thu chi và phiếu kho.
- Vòng 2 sửa lỗi phiếu thu đặt cọc có thể bị tạo trùng sau "Lưu & In".
- Đã kiểm: build; dựng 18 mẫu bằng dữ liệu giả, xem ảnh vài mẫu.
- Chưa kiểm: selftest (dồn cuối đợt); đặt cạnh bản in app gốc; bấm tay; máy in thật.
- Dữ liệu thử còn trong bản chép: PT26/00001, PN26/00001.
- 04/12 selftest cuối: 2 ca đỏ đều do ca thử so chuỗi, sửa `b44e0d9`; chạy lại trên `bcb1b50` đã đạt.
