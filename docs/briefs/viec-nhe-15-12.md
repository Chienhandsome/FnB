# Brief: Việc nhẹ 15/12

Spec [viec-nhe-15-12.md](../specs/viec-nhe-15-12.md) (b3c6533), agy 1 vòng, commit 606dcbe.

## Đã làm
- Thêm nhanh bàn: kiểm trùng trong lần sinh theo từng khu vực (`RoomRules.FindBatchDuplicate(List<QuickAddRequest>)`), tầng 1 và tầng 2 cùng "Bàn 1" được.
- Sử dụng dịch vụ: đầu phiếu 3 hàng, "Khách hàng (F12)" ngay dưới "Giờ vào", cột nhãn đo theo chữ thật.
- Quản lý bán hàng / Điều chỉnh hóa đơn: 5 nút dọc icon trên chữ, màu vai trò như SDDV; logic đo/xếp tách ra `SalesActionColumnStyle.cs` dùng chung với SDDV.
- Cam Nắng: Primary #E26A1C (Chiến chọn phương án C).

## Còn / chưa kiểm
- Selftest chưa chạy. Cặp "Chữ trên màu chính" trong `ContrastChecker` nới về 3:1 (Chiến chốt 15/12) để Cam Nắng #E26A1C (3.33:1) đạt; chưa commit.
- Chưa xem thật ở 1366×768 @ 125%, chưa test tay.
