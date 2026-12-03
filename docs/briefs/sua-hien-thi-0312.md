# Sửa ba lỗi hiển thị (soát màn 03/12)

03/12/2026. Spec `specs/sua-hien-thi-0312.md` (tự duyệt, vắng mặt). Code `77b59bf`. Issue #79 (`ra-soat`).

## Đã làm
- Nhãn lọc báo cáo tự dựng lấy `SCOLUMN.CAPTION`.
- Trang in ngang đúng 297×210 (ghi `Landscape` trước khổ giấy).
- `App.config` khai `DpiAwareness=system`: toàn app giãn theo 125%/150%.
- Cột nút Sử dụng dịch vụ xếp hai cột khi thiếu chiều cao (`ServiceOrderView.ActionColumn.cs`); màn hẹp sơ đồ bàn rộng 300.
- Quản lý bán hàng: bỏ thanh cuộn ngang ở cột nút.

## Đã kiểm
- Build x86, 51 cảnh báo như trước.
- 227 mục chụp ở 96 và 120 DPI: không lỗi, không hộp thông báo, không hộp nào quá vùng làm việc; xem 78 ảnh 120 DPI dạng thu nhỏ.
- Báo cáo `380d3976`: nhãn và khổ in đúng.

## Còn / chưa kiểm
- Selftest chưa chạy (3 ca mới trong `SelfTest.Display0312.cs`).
- Chưa bấm tay, chưa in giấy, chưa thử 150%, chưa thử đổi cỡ cửa sổ khi đang mở màn.
- Cửa sổ hẹp ở 125% lưới món còn hẹp; nhãn lọc có thể tách dòng khỏi ô (`viec-con-lai.md` §3).
