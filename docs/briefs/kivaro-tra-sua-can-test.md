# Kivaro Trà Sữa: cần test

Bộ cài: `installer/Output/KivaroTraSua-Setup-1.1.3.exe`. Cài bằng tệp này, đừng F5: F5 ra bản Kivaro FnB. Bản cài mới chưa có mã key trên máy chủ (Q4) nên dùng thời gian dùng thử.

## Test tay, theo thứ tự
1. **Cài chung máy:** cài Trà Sữa cạnh FnB, mở cùng lúc; mỗi bản một dữ liệu. Gỡ một bản, bản kia vẫn chạy (A1, A2).
2. **Đăng nhập:** ảnh nền ở 1366×768 và 1920×1080 không che chữ "TRÀ SỮA" (A5).
3. **Dữ liệu mới:** tạo dữ liệu, có menu mẫu và bán được ngay (A6).
4. **Giá ly:** ly L cộng topping ra 48,000; 3 ly 144,000; giảm 10% còn 129,600; hai màn cùng số (B1).
5. **Gộp, tách dòng:** hai ly giống hết thì gộp, khác đường hoặc topping thì tách (B2, B3).
6. **Chuyển, tách, gộp bàn, trả ly:** topping đi cùng ly, tổng tiền hai bên khớp (B4).
7. **Quyền xóa:** ly chưa gửi xóa được, ly đã gửi thì không nếu thiếu quyền (B7).
8. **Kho:** trân châu còn 3 phần, gọi 2 ly × 2 phần bị chặn và nêu tên topping (C2).
9. **Bán tại quầy:** vào rồi thoát không sinh hóa đơn (D5); bán một ly không quá 5 chạm (D7).
10. **In tạm tính ở đơn quầy rồi thanh toán:** lỗi đã sửa ở vòng 7, thử lại trên desktop.
11. **Chuyển đơn quầy sang bàn thường** rồi thanh toán ở cả hai màn.
12. **Báo cáo topping:** có ly trả lại và có combo thường, số phần vẫn đúng.
13. **Sao lưu, phục hồi:** món, size, topping còn đủ (F1).
14. **Hóa đơn in và tạm tính:** đường, đá, topping nằm dưới tên ly, không tràn khổ giấy; combo thường vẫn in món con; đầu phiếu ghi "Đơn #027".
15. **Phiếu bếp và màn hình bếp:** không có dòng topping lẻ; gọi thêm một ly chỉ ra ly mới (D2).
16. **Mở bản cảm ứng:** vào thẳng màn quầy; hủy đơn quầy thì về "Đơn mới"; IN LẠI TEM chỉ hiện ở dòng ly.
17. **Máy chủ, máy con:** bật máy chủ bản Trà Sữa cạnh bản FnB trên cùng máy, ghép máy con đúng bản.
18. **Bản FnB:** không hiện gì của trà sữa, không sinh tệp `_TRASUA` (E1).

## Cần máy thật
- Tem khổ 50×30 và 40×30 trên máy in tem của quán (D1, D3, D4).
- Hai máy cùng bấm Đơn mới (D6). Ca tự động mới giả lập hai phiên trên một máy.

## Selftest
Đã chạy lại 27/12 trên mã của bản 1.1.3 (trước khi đổi số phiên bản), kết quả ở [kivaro-tra-sua.md](kivaro-tra-sua.md).
