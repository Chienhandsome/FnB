# Brief: Menu Báo cáo B7 (danh mục, đặt hàng, quỹ, món xóa/giảm/trả)

- Spec: [`docs/specs/bao-cao/b7-danh-muc-dat-hang-quy.md`](../specs/bao-cao/b7-danh-muc-dat-hang-quy.md).
- **Đã push `b254b5a` lên main** (agy 1 vòng 1475 s; Claude tự sửa 1 ca selftest).
- Làm: 21 báo cáo tự sinh (quỹ 6, đặt hàng 6, danh mục 8, món xóa/giảm/trả 1) và 2 báo cáo SQL (công thức định lượng; chi tiết phân quyền, cờ Xem/Thêm/Sửa/Xóa/Bị khóa theo code.cs gốc). Máy tự sinh thêm cột tự tính (CUSTOMFIELD, vd "Số tiền còn" thẻ trả trước); D2' (Chiến chốt 02/12) chỉ lấy `STATUS = 30` cho chứng từ và danh mục gốc, không lọc nhật ký `TLUUVET`. D5: "Cấu hình bàn khu vực" (5bdf118a) không làm vì bỏ tính giờ.
- Kiểm: build 0 lỗi; selftest 1675/0 → 1685/0; ca B5, B6 vẫn đạt. agy sửa thêm 4 ca cũ B0–B3 (tìm mục "chưa làm" phải bỏ qua cả AutoReportRegistry).
- Claude sửa ca B7-8: `UNION ALL` của Firebird đệm chuỗi hằng ('BÁO CÁO' theo 'CHỨC NĂNG') nên phải Trim khi so.
- Tổng menu Báo cáo: 107/108 đã làm (còn 5bdf118a cố ý bỏ).
- Còn: chưa đối chiếu số với app gốc bằng giao diện; ca Payroll UI vẫn bật hộp thoại chặn selftest (sẽ hết khi làm hộp thông báo theo theme ở đợt style).