# POS cảm ứng — nghiệp vụ

## N1. Nguyên tắc
Dùng chung luật với màn desktop ([su-dung-dich-vu.md](../su-dung-dich-vu.md)) qua lớp `Services` (`TableService`,
`OrderCalculator`, `PromotionApplier`, `PaymentAllocationRules`, `KitchenPrintRules`, `OrderModePolicy`).
Không viết lại công thức tiền/kho trong View. Luật nào còn nằm trong `ServiceOrderView` thì chuyển xuống
`Services` rồi cả hai màn cùng gọi.

## N2. Quy tắc riêng của thao tác cảm ứng (theo `ts_code.cs`)
- Bàn đang bị tài khoản khác giữ thì báo tên người giữ, không mở.
- Món tạm khóa: báo, không thêm. Món mở: nhập tên và giá. Món theo thời giá: nhập đơn giá.
- Cấu hình "nhập số lượng khi chọn món" bật thì mở bàn phím số; tắt thì thêm 1.
- Cộng dồn dòng khi trùng món, đơn giá, ghi chú, % giảm (trừ khi cho nhập một món nhiều dòng).
- `-` không giảm dưới 1; muốn bỏ thì `Xóa`.
- Giảm/xóa: kiểm theo thứ tự mật khẩu giảm đồ, đã in tạm tính, quyền "xóa giảm món", số đã in bếp.
- Xóa món: hỏi lý do nếu cấu hình bật lưu vết và nhập lý do, không thì hỏi Có/Không.
- Thanh toán hóa đơn mở từ ngày cũ: cảnh báo và chuyển hóa đơn sang ngày hiện tại (thấy trên app gốc 11/12).
- Ghi lưu vết giống màn desktop.

## N3. Chỗ bản gốc cảm ứng lệch desktop (Chiến chốt 11/12 theo đề xuất)
| # | Bản cảm ứng gốc | Bản mới làm |
|---|---|---|
| T1 | Số dư thẻ trả trước chỉ `SUM(THU)`, không trừ `CHI` | Dùng công thức desktop (trừ `CHI`) |
| T2 | Kiểm `MaxValue` dùng `>`, desktop dùng `>=` | Dùng luật hiện có của bản mới |
| T3 | Chỗ lệch tiền khác phát hiện khi làm | Hỏi, không tự chép |

## N4. Kiểm khi làm (chưa đối chiếu)
- Bản mới đã có luật chuyển ngày cho hóa đơn cũ chưa.
- Cách "Nợ cũ" âm trừ vào tổng cộng (app gốc: -30.000.000 + 40.001.000 = 10.001.000).
- Phần thanh toán chuyển khoản, voucher, công nợ hiện theo cấu hình nào trên màn cảm ứng.
