# Brief: Ô thống kê màn Truy cập nhanh

- 08/12/2026, base `75d7d7f`. Chưa commit.
- Đã làm: viết spec `docs/specs/o-thong-ke-trang-chu/` (index, nghiep-vu, giao-dien, nghiem-thu). Chiến chốt C1–C7: doanh thu chỉ bill đã TT, theo cửa hàng đăng nhập, bỏ ô Món bán chạy, công nợ chỉ khách nợ > 0, tồn ≤ tối thiểu đã đặt, bàn dạng "7 / 20", cập nhật khi mở màn + 60 giây.
- Spec đã duyệt 08/12; Q1 (không lọc bàn theo cửa hàng), Q2 (kho không gắn cửa hàng không tính) theo mặc định.
- Chưa kiểm: cột liên kết khu vực/bàn với cửa hàng trên DB; tốc độ tính tồn trên DB demo.

## Code (08/12/2026, Chiến duyệt spec, Q1/Q2 theo mặc định)

- Patch `o-thong-ke-trang-chu.patch` apply trên `75d7d7f36abb5d740021039374b427fa05a8edb8`. Chưa commit.
- Thêm `HomeStatsModels.cs` (Domain), `HomeStatsRepository.cs` (Data), `HomeStatsService.cs` (Services), `QuickAccessStatsLoader.cs` (UI). Sửa `QuickAccessView.cs` (bỏ Món bán chạy, 5 ô, gán số), `StatTile.cs` (co chữ giá trị).
- Đã kiểm: build MSBuild ĐẠT, Test-Rules ĐẠT, `git apply --check` trên main sạch.
- Chưa kiểm: chạy app với dữ liệu (AC2–AC13 test tay). Không chạy selftest.

## Kiểm lại 08/12 (Chiến báo ô vẫn hiện "—")

- Chạy exe thật (tự đăng nhập Admin, `Database/DATA.fdb`): Bàn 8 / 33 và Công nợ 0 có số; Doanh thu, Số đơn, Tồn sắp hết "—".
- Nguyên nhân: Admin không có dòng `TNGUOIDUNGTHEOCUAHANG` nên `CurrentStore = null` (LoginService); spec §1 cho ra "—". Code đúng spec, không sửa.
- Chiến chốt C8: giữ "—". Muốn có số: gắn Admin vào cửa hàng. Tồn sắp hết sẽ ra 0 trên DB dev vì chưa mặt hàng nào đặt tồn tối thiểu.


## Đơn vị trên ô (16/12/2026, base `bc8114c`)

- Chiến yêu cầu: doanh thu, công nợ thêm "VND"; số đơn thêm "đơn"; bàn thêm "bàn". Build + Test-Rules ĐẠT, chưa xem trên app; commit cùng mục này.
