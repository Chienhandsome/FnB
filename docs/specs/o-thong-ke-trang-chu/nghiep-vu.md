# Nghiệp vụ: Ô thống kê màn Truy cập nhanh

Xem [index.md](index.md) cho phạm vi và các quyết định C1–C7.

## 1. Phạm vi chung

- **Hôm nay** = ngày của `CURRENT_TIMESTAMP` trên máy chủ CSDL (không dùng giờ máy trạm), khoảng `[00:00 hôm nay, 00:00 ngày mai)` trên cột `TDONHANG.NGAY`. Đây là ngày giao dịch đã chốt khi thanh toán (theo cấu hình "Cách chọn ngày giao dịch"), giống mọi báo cáo bán hàng.
- **Cửa hàng** = cửa hàng đang đăng nhập (`UserSession.CurrentStore`). Không có cửa hàng đang đăng nhập: các ô theo cửa hàng hiện "—". Áp dụng cả cho Admin: tài khoản không có dòng nào trong `TNGUOIDUNGTHEOCUAHANG` thì không có cửa hàng đang đăng nhập, nên Doanh thu, Số đơn, Tồn kho sắp hết hiện "—"; muốn có số thì gắn tài khoản vào cửa hàng (Chiến chốt 08/12, C8).
- **Quyền:** dùng `BillReportScope` với `StoreId` = cửa hàng đang đăng nhập, `UserId`, `IsAdmin` của phiên. User thường không thuộc cửa hàng đó (`TNGUOIDUNGTHEOCUAHANG`) thì doanh thu và số đơn ra 0, giống báo cáo.
- Chỉ đọc, mọi giá trị qua tham số SQL. Tính tiền bằng `decimal`.

## 2. Doanh thu hôm nay (C1)

`Σ COALESCE(TONGCONG, 0)` của `TDONHANG` thỏa điều kiện chung `BillReportScopeSql.AppendWhere` (`LOAI = 0`, `DATHANHTOAN = 30`, `STATUS = 30`, `NGAY` hôm nay, `DCUAHANGID` = cửa hàng đang đăng nhập, lọc quyền).

- Phải bằng đúng **tổng cột Doanh thu** của báo cáo "Thống kê doanh thu" (`RevenueSummaryCalculator.TotalRevenue`) khi lọc Từ = Đến = hôm nay và cùng cửa hàng.
- Ví dụ: bill A đã thanh toán, tiền hàng 190.000, giảm 25.000, `TONGCONG` 165.000; bàn B đang mở tạm tính 80.000; bill C đã hủy (`STATUS = 0`) 50.000 → **165.000**.

## 3. Số đơn hôm nay

`COUNT(*)` các bill **cùng điều kiện mục 2**. Ví dụ trên → **1**. Bill đang mở và bill hủy không tính.

## 4. Bàn đang phục vụ (C6)

Hiện `"<đang phục vụ> / <tổng>"`.

- **Tổng** = số `DBAN` có `STATUS = 30` và khu vực `DKHUVUC.STATUS = 30`, đúng tập bàn màn Chọn bàn đang hiện (`ServiceOrderRepository.LoadTables(null, …)`).
- **Đang phục vụ** = số bàn trong tập trên có `DBAN.TDONHANGID` trỏ tới bill `COALESCE(DATHANHTOAN, 0) = 0`, tức trạng thái `InUse` hoặc `TempPrinted` của `OrderCalculator.ResolveTableStatus`. Bàn đặt trước, cần dọn, đang dọn, đang sửa: không tính.
- Lọc cửa hàng cho bàn: **xem câu hỏi mở Q1** ở [nghiem-thu.md](nghiem-thu.md). Mặc định tạm: không lọc, giống màn Chọn bàn hiện tại.
- Ví dụ: 20 bàn, 7 bàn có bill chưa thanh toán (2 bàn đã in tạm tính), 1 bàn đặt trước → **7 / 20**.

## 5. Tồn kho sắp hết (C5)

Hiện `"<n> mặt hàng"`.

- **Kho xét** = các `DKHOHANG` có `DCUAHANGID` = cửa hàng đang đăng nhập (và `STATUS = 30`).
- **Tồn** của mặt hàng = tổng tồn trên các kho xét, tính bằng hàm tồn dùng chung `InventoryRepository.LoadStockBalancesByWarehouseIn` (không có mốc ngày = tồn hiện tại). Không viết công thức tồn mới.
- **Đếm** mặt hàng `DMATHANG.STATUS = 30`, `COALESCE(TONTOITHIEU, 0) > 0` và tồn ≤ `TONTOITHIEU`. Mặt hàng chưa đặt tồn tối thiểu (= 0) **không** tính, kể cả khi tồn âm.
- Ví dụ: Sữa tươi tồn 3, tối thiểu 5 → tính; Đường tồn 2, tối thiểu 0 → không; Trân châu tồn −1, tối thiểu 0 → không; Ly nhựa tồn 5, tối thiểu 5 → tính (bằng ngưỡng) → **2 mặt hàng**.
- Cửa hàng không có kho nào: hiện "0 mặt hàng".

## 6. Công nợ phải thu (C4)

- Nợ từng khách = `DebtPartnerRow.RemainingDebt` của `DebtRepository.LoadCustomerDebts()` (công thức nguồn ở [`cong-no.md`](../cong-no.md); không chép lại).
- Giá trị ô = `Σ RemainingDebt` của các khách có `RemainingDebt > 0`. Khách trả dư (số âm) không trừ vào.
- **Không lọc cửa hàng** (nợ gắn với khách, C2).
- Ví dụ: X nợ 500.000, Y −100.000, Z 0 → **500.000**.
- Được viết truy vấn gộp (một câu `SUM`) thay cho tải danh sách khách, **miễn ra đúng số** như cách cộng trên; nghiệm thu so hai cách.

## 7. Cập nhật (C7)

- Tải lần đầu khi màn Truy cập nhanh hiện ra; tải lại mỗi khi quay về màn (từ màn khác, đổi cửa hàng đăng nhập).
- Khi màn đang hiện: hẹn giờ **60 giây** tải lại. Màn bị che (đang mở màn khác) hoặc cửa sổ thu nhỏ thì dừng hẹn giờ.
- Truy vấn chạy **nền** (không chặn luồng giao diện). Lần tải trước chưa xong thì bỏ lượt hẹn giờ, không chạy chồng.
- Lỗi đọc CSDL ở một ô: ô đó hiện "—", ghi log lỗi; các ô khác vẫn hiện số. Không hiện hộp thông báo lỗi (tránh bật hộp mỗi 60 giây).
