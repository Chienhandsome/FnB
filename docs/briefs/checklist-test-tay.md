# Brief: checklist test tay (07/12/2026, tiếp 12–13/12)

Base `58d9b49`. Chỉ ghi tài liệu, không sửa code, không chạy selftest, chưa commit. Chi tiết từng ca: `docs/work/checklist-test-tay.md`.

## Đã làm
- Viết checklist 11 nhóm; chạy tay trên app dev (`Kazuko_FnB.exe`, bản copy `Kazuko_FnB/Database/DATA.fdb`, backup `DATA.backup-truoc-test-0712.fdb`), đối chiếu DB bằng SQL chỉ đọc.
- **Đạt:** bán hàng cơ bản, trả thiếu/thu kèm nợ cũ, thu nợ theo đơn, chuyển/gộp bàn (3.1–3.4), hủy bill trong hạn/quá hạn/có tạm ứng (3.9, 3.10, 3.12), Chi trả nợ NCC + chặn vượt quỹ (7.8), nhập kho (công thức), xuất vượt tồn, chặn xóa phiếu gây âm kho, chuyển kho, kiểm kê, tính lại giá vốn chạy 2 lần giống nhau.
- **Đạt một phần:** 1.2, 1.7, 7.1, 7.7, 6.1, 6.6, 6.8, 6.11 (xem ghi chú từng dòng).

## Đối chiếu app gốc (đọc mã `POS_TAP_SRC_EXPORT`, chưa chạy app gốc)
- **Đã sửa (chưa commit, build OK, đã test tay 07/12: bill lùi 3 giờ -> báo quá hạn ngay, không hỏi lý do; bill trong hạn -> vẫn hỏi lý do và hủy được):** hủy bill, `ServiceOrderView.Transfer.cs` `DoCancelBill` kiểm thanh toán/nhóm/quá hạn trước khi hỏi lý do.
- **Lệch (đã sửa ở trên):** hủy bill. Gốc (`Khu vực control` `CoTheHuyHoaDon`, dòng 418–470) kiểm đã thanh toán, quá `ThoiGianChoPhepHuyBill`, bill nhóm TRƯỚC, rồi mới hỏi lý do/xác nhận. Bản mới hỏi lý do rồi mới báo quá hạn.
- **Chưa kết luận được (cần Chiến hoặc chạy app gốc):** thu nợ theo đơn. Gốc: số tiền phiếu thu = Σ cột "Lần này" của các đơn chọn (`Phiếu thu công nợ` code.cs:42–48), nên ca "Số tiền thu > phân bổ" ở gốc không xảy ra; bản mới cho gõ và lưu theo phân bổ im lặng. Cột `LANNAY` và bộ lọc đơn (có lấy bill âm/thu kèm nợ cũ không) không có trong mã/`SCOLUMN`, DB mẫu cũng không có bill để thử.
- **Không phải lỗi nghiệp vụ:** nút Chuyển bàn, Gộp bàn, Hủy bill không nhận chuột giả (cần focus + Space); Chiến bấm thử chuột thật.

## 12–13/12 (base `a840b47`, app dev trên bản copy DB, backup `DATA.backup-truoc-test-1212.fdb`)
- Nhóm 4: đạt 4.2, 4.3, 4.4, 4.7, 4.8; một phần 4.1, 4.5; chưa thử 4.6 và phần phiếu liên quan của 4.5 (DB chưa có bill có cọc). Không thấy lỗi tiền/kho/công nợ.
- Nhóm 6 (13/12): đạt 6.5, 6.9, 6.10, 6.13; một phần 6.6, 6.7, 6.12 (kiểm theo spec mới, chưa chạy thật); chưa làm 6.14. Không lỗi kho. Hỏi Chiến: giá mặc định dòng ĐVT chẵn trên phiếu nhập/chuyển/xuất là giá 1 đơn vị lẻ. Dữ liệu thử nhóm 6 đã xóa hoặc trả lại hết.
- Thẻ thống kê màn chính hiện "Chưa gắn cửa hàng" trên app thật (M4 đạt).
- Ghi chú thao tác: menu chính thả xuống ở lần bấm thứ hai (chuột giả, Chiến bấm thật xác nhận); "bấm + Space" trên nút Xóa mở lại hộp xác nhận vì Space rơi về nút; hộp Có/Không không nhận Esc (đúng kiểu MessageBox), phím Y bị bộ gõ Việt chặn.
- Dữ liệu thêm qua giao diện: bill `122600026` (đã hủy), Ban 2 + Ban 3 thành bill nhóm 13.000 mỗi bill; nhóm "Khach quen" đặt 10% rồi trả 0.

## Chưa test
Khuyến mại/voucher/thẻ trả trước, thẻ/chuyển khoản, 4.6 + phiếu liên quan ở 4.5 (cần đặt bàn có cọc), báo cáo, nhân sự, in ấn, DPI/theme, gộp bị từ chối (3.5, 3.6, 3.11), chuyển món (3.7), kiểm kê 2 ĐVT, 6.14 thủ kho và ẩn giá (cần tài khoản thử), chạy thật xuất lại định lượng; 2.10 (cờ cho nợ đang bật sẵn); so giá vốn với app gốc (C3).

## Dữ liệu test trong bản copy DB (không commit)
Thêm bằng SQL: Ban 2, Ban 3, NCC A, KHO PHU, phiếu thu `PT-TEST-TAMUNG` (đã xóa mềm). Xóa nhầm `PN26/00001` (kho cho âm). `DKHOHANG.CHOPHEPAMKHO` đang đặt 0 (gốc 30). Muốn làm lại sạch: chép lại từ backup.
