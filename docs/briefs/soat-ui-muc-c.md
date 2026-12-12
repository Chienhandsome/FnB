# Brief: soát và sửa các mục mức C (12/12/2026)

Base `12f3a58`. Chưa commit. Bảng: `docs/work/soat-ui-muc-c.md` (10 giữ nguyên, 17 sửa được, 9 chờ quyết); ảnh `docs/work/soat-ui/c-*-sau.png`.

## Đã sửa (11 + 1 một phần; P4 đã đạt sẵn sau nhóm 3)
- Chữ: "Đóng tất cả" (`DocumentTabs`), "TẠO CSDL/CHỌN CSDL" (`LoginForm`), "Đơn giá/Thành tiền" khi đủ rộng (`CompactSalesColumns`, `SalesManageView.Layout`, `ServiceOrderView`).
- `TableMapView.Legend`: chú thích màu bàn xếp lưới cột đều.
- `PaymentDialog`: bớt khoảng trống trên hàng nút.
- `SalesManageView`: dòng báo trống ngắn, một dòng.
- `InventoryView.Render`: ẩn cột Tồn 2 ĐVT khi không có mặt hàng 2 ĐVT.
- `DebtListView*`: lưới không tràn ngang, bỏ viền đôi lưới trong tab.
- `FundBalanceView`: viền ô số liệu, cảnh báo số dư đầu kỳ màu Warning.
- `QuoteEditDialog`: Xóa về hàng nút duyệt, "Số phiếu *" (sửa nhãn trong `SelfTest.Quote.Layout.cs`).
- Một phần: `ThemedTabControl` nén lề chữ tab khi thiếu chỗ (màn nhiều tab vẫn cuộn).

## Không sửa
E5 (hộp phiếu có lưới cần phóng to), R5 (không phải lỗi), L2 (cần chọn cách), TV1 (Windows bỏ qua màu nhóm ListView; đã thử và gỡ).

## Đã kiểm
Build đạt; Test-Rules ĐẠT (cảnh báo FundBalanceView 514→516); chụp vẽ ngầm 8 màn.

## Chưa kiểm
Bấm tay; chụp trên màn hình thật (lần này cửa sổ khác che); đổi Padding tab làm dựng lại handle: cần bấm thử đổi tab/kéo khung ở màn nhiều tab; selftest chưa chạy.

## Bổ sung L2 (12/12, sau commit `ec63358`)
`LoyaltyView.cs`: Địa chỉ 170→110, Email 150→100 (mẫu đo ngắn lại); cột Điểm tích lũy hiện ngay sau Nhóm khách bằng `DisplayIndex = 2` (thứ tự cột trong lưới giữ nguyên nên đổ dữ liệu theo vị trí và selftest không đổi). Ảnh `n4-loyalty-l2-sau.png`: thấy điểm và tổng ở 1380px. Chưa kiểm: xuất Excel/in theo thứ tự hiển thị hay thứ tự cột.
