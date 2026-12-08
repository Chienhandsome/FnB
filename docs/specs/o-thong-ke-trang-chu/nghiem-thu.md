# Nghiệm thu, kế hoạch, câu hỏi mở: Ô thống kê màn Truy cập nhanh

## Acceptance criteria

Dữ liệu thử dựng trên **bản copy** CSDL (`Kazuko_FnB/Database/`), không đụng `DATA.FDB` gốc.

- [ ] AC1. Màn Truy cập nhanh còn đúng 5 ô theo thứ tự ở [giao-dien.md](giao-dien.md); không còn "Món bán chạy".
- [ ] AC2. Doanh thu: bill đã TT 165.000 + bàn mở 80.000 + bill hủy 50.000 + bill đã TT hôm qua 70.000 + bill đã TT cửa hàng khác 90.000 → ô hiện `165.000`.
- [ ] AC3. Doanh thu bằng đúng tổng Doanh thu của "Thống kê doanh thu" lọc Từ = Đến = hôm nay, cùng cửa hàng, trên cùng dữ liệu.
- [ ] AC4. Số đơn với dữ liệu AC2 → `1`.
- [ ] AC5. Ngày lấy theo giờ máy chủ CSDL: bill có `NGAY` 23:59 hôm qua không tính, 00:00 hôm nay tính.
- [ ] AC6. User thường không thuộc cửa hàng đang đăng nhập: doanh thu `0`, số đơn `0` (không lỗi).
- [ ] AC7. Bàn: 20 bàn đang dùng, 7 bàn có bill chưa TT (2 đã in tạm tính), 1 bàn đặt trước, 1 bàn cần dọn → `7 / 20`. Bàn ở khu vực `STATUS = 0` không vào tổng.
- [ ] AC8. Tồn: ví dụ 4 mặt hàng ở [nghiep-vu.md §5](nghiep-vu.md) → `2 mặt hàng`; tồn ở kho của cửa hàng khác không được cộng.
- [ ] AC9. Công nợ: X 500.000, Y −100.000, Z 0 → `500.000`; khớp tổng cột Còn nợ > 0 ở màn Công nợ khách hàng.
- [ ] AC10. Bán thêm một bill rồi quay về màn Truy cập nhanh: số mới hiện ngay. Để màn mở, bán bill từ máy khác: trong ≤ 60 giây số đổi.
- [ ] AC11. Khi đang tải, kéo/đổi cỡ cửa sổ và bấm thẻ chức năng vẫn mượt (không đơ). Mở màn khác thì hẹn giờ dừng (không truy vấn nền khi màn bị che).
- [ ] AC12. Làm hỏng truy vấn một ô (thử bằng cách đổi đường dẫn CSDL sai trong phiên thử): các ô hiện "—", không bật hộp lỗi, app không treo.
- [ ] AC13. Đổi theme lúc chạy: ô đổi màu đúng theme, số vẫn giữ. 125% và 150% DPI: số không bị cắt; màn hẹp xếp 3 + 2.
- [ ] AC14. Build MSBuild cấu hình mặc định ĐẠT; `tools/check/Test-Rules.ps1` ĐẠT; file `.cs` mới ≤ 500 dòng; không SQL trong UI.

Kiểm mặc định là build và test tay theo các mục trên. Selftest chỉ chạy khi Chiến đồng ý.

## Kế hoạch implement

1. **Domain:** `HomeStatsModels.cs`: `HomeStats` (Revenue `decimal?`, OrderCount `int?`, ServingTables `int?`, TotalTables `int?`, LowStockCount `int?`, CustomerDebt `decimal?`; `null` = lỗi/không có dữ liệu).
2. **Data:** `HomeStatsRepository.cs`: mỗi số một hàm đọc riêng, bắt lỗi riêng từng hàm. Doanh thu và số đơn dùng `BillReportScopeSql.AppendWhere` (một câu `SUM` + `COUNT`). Tồn dùng `LoadStockBalancesByWarehouseIn`. Công nợ dùng lại map nợ của `DebtRepository` (hoặc câu gộp ra đúng số).
3. **Services:** `HomeStatsService.cs`: dựng `BillReportScope` từ `AppSession.Current` (cửa hàng đang đăng nhập, user, admin), gọi repository, trả `HomeStats`.
4. **UI:** `QuickAccessView`: bỏ "Món bán chạy", bố cục 5 ô (3 + 2 khi hẹp), hàm `ShowStats(HomeStats)` định dạng và gán `StatTile.Value`. Tách phần tải và hẹn giờ ra `QuickAccessStatsLoader.cs` (chạy nền, chống chạy chồng, dừng khi màn ẩn). `MainForm` gọi tải khi quay về Home.
5. `StatTile`: co chữ giá trị khi không vừa (nếu chưa có).
6. Ghi `docs/briefs/o-thong-ke-trang-chu.md`, chạy `Test-Rules.ps1`, build.

Không có migration.

## Rủi ro / câu hỏi mở

| # | Câu hỏi | Mặc định tạm trong spec |
|---|---|---|
| Q1 | Bàn có cần lọc theo cửa hàng không? Màn Chọn bàn hiện **không** lọc bàn theo cửa hàng, và chưa xác minh `DKHUVUC` có cột gắn cửa hàng. Ví dụ hệ thống 2 cửa hàng, mỗi nơi 10 bàn: không lọc thì ô hiện "x / 20". | Không lọc, giống màn Chọn bàn. Nếu Chiến muốn lọc thì cần kiểm cột liên kết trên DB trước. |
| Q2 | Tồn kho: kho của cửa hàng lấy theo `DKHOHANG.DCUAHANGID`. Kho không gắn cửa hàng (`DCUAHANGID` rỗng) có tính không? | Không tính. |
| R1 | Tồn kho tính trên mọi mặt hàng có tồn tối thiểu, có thể chậm khi kho lớn (dữ liệu demo 581 mặt hàng). | Chạy nền; nếu > 2 giây trên DB demo thì báo Chiến trước khi tối ưu. |
| R2 | Truy vấn mỗi 60 giây trên nhiều máy trạm cùng lúc làm tăng tải Firebird Embedded. | Chỉ chạy khi màn Home đang hiện. |
